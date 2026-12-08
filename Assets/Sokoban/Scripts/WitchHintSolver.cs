using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Text;
using UnityEngine;
using UnityEngine.Tilemaps;

internal static class WitchHintSolver
{
    internal readonly struct Push
    {
        internal readonly Vector3Int Box;
        internal readonly Vector3Int Stand;
        internal readonly Vector3Int Direction;

        internal Push(Vector3Int box, Vector3Int direction)
        {
            Box = box;
            Stand = box - direction;
            Direction = direction;
        }
    }

    internal readonly struct Waypoint
    {
        internal readonly Push First;
        internal readonly Vector3Int Target;
        internal readonly int PushCount;
        internal readonly bool FillsHole;
        private readonly Vector3Int secondTarget;

        internal Waypoint(Push first, Vector3Int target, bool fillsHole)
            : this(first, target, default, 1, fillsHole) { }

        private Waypoint(Push first, Vector3Int target, Vector3Int secondTarget, int pushCount, bool fillsHole)
        {
            First = first;
            Target = target;
            this.secondTarget = secondTarget;
            PushCount = pushCount;
            FillsHole = fillsHole;
        }

        internal Vector3Int CellAfterPush(int step) => step switch
        {
            1 => First.Box + First.Direction,
            2 => secondTarget,
            _ => Target
        };

       
        internal bool TryExtend(Push push, Vector3Int target, bool fillsHole, out Waypoint extended)
        {
            extended = this;
            if (PushCount >= 3 || FillsHole || push.Box != Target ||
                target == First.Box || target == CellAfterPush(1))
                return false;

            extended = new Waypoint(First, target, PushCount == 1 ? target : secondTarget,
                PushCount + 1, fillsHole);
            return true;
        }
    }

    internal sealed class Board
    {
        internal readonly HashSet<Vector3Int> Floor = new HashSet<Vector3Int>();
        internal readonly Dictionary<Vector3Int, int> Goals = new Dictionary<Vector3Int, int>();
        internal Vector3Int Player;
        internal readonly List<Cauldron> Boxes = new List<Cauldron>();
        internal readonly HashSet<Vector3Int> Holes = new HashSet<Vector3Int>();
    }

    internal struct Cauldron
    {
        internal Vector3Int Cell;
        internal int Color;
        internal bool NeedsGoal;
        internal bool Filler;
        internal bool Consumed;
    }

    internal readonly struct Result
    {
        internal readonly Waypoint? Hint;
        internal Push? Next => Hint?.First;
        internal readonly bool TimedOut;
        internal Result(Waypoint? hint, bool timedOut = false)
        {
            Hint = hint;
            TimedOut = timedOut;
        }
    }

    private sealed class Position
    {
        internal Vector3Int Player;
        internal Cauldron[] Boxes;
        internal HashSet<Vector3Int> Holes;
        internal Waypoint? Hint;
        internal bool CanExtendHint;
    }

    private static readonly Vector3Int[] Directions = {
        Vector3Int.right, Vector3Int.up, Vector3Int.left, Vector3Int.down
    };

    internal static bool TryRead(PlayerController player, out Board board, out Grid grid)
    {
        board = null;
        grid = UnityEngine.Object.FindFirstObjectByType<Grid>();
        if (grid == null || player == null)
            return false;

        Tilemap floor = null;
        Tilemap walls = null;
        foreach (Tilemap map in grid.GetComponentsInChildren<Tilemap>())
        {
            if (map.name == "Floor_Titlemap" || map.name == "Floor_Tilemap") floor = map;
            if (map.name == "Wall_Titlemap" || map.name == "Wall_Tilemap") walls = map;
        }
        if (floor == null || walls == null)
            return false;

        board = new Board { Player = grid.WorldToCell(player.transform.position) };
        foreach (Vector3Int cell in floor.cellBounds.allPositionsWithin)
        {
            if (floor.HasTile(cell) && !walls.HasTile(cell))
                board.Floor.Add(cell);
        }
        foreach (BoxController box in UnityEngine.Object.FindObjectsByType<BoxController>(FindObjectsSortMode.None))
        {
            board.Boxes.Add(new Cauldron {
                Cell = grid.WorldToCell(box.transform.position), Color = box.colorID,
                NeedsGoal = box.mustReachGoal, Filler = box.isHoleFiller, Consumed = box.HasFilledHole
            });
        }
        foreach (Goal goal in UnityEngine.Object.FindObjectsByType<Goal>(FindObjectsSortMode.None))
            board.Goals[grid.WorldToCell(goal.transform.position)] = goal.colorID;

        int holeLayer = LayerMask.NameToLayer("Hole");
        foreach (Collider2D hole in UnityEngine.Object.FindObjectsByType<Collider2D>(FindObjectsSortMode.None))
        {
            if (hole.enabled && hole.gameObject.layer == holeLayer)
                board.Holes.Add(grid.WorldToCell(hole.transform.position));
        }
        return board.Floor.Contains(board.Player) && board.Boxes.Count > 0;
    }

    internal static Result FindNext(Board board, int milliseconds = 1200)
    {
        var timer = Stopwatch.StartNew();
        var queue = new Queue<Position>();
        var visited = new HashSet<string>();
        queue.Enqueue(new Position { Player = board.Player, Boxes = board.Boxes.ToArray(), Holes = board.Holes });
        while (queue.Count > 0)
        {
            if (timer.ElapsedMilliseconds >= milliseconds || queue.Count > 50000)
                return new Result(null, true);

            Position current = queue.Dequeue();
            if (Won(board, current))
                return new Result(current.Hint);

            var occupied = new HashSet<Vector3Int>();
            foreach (Cauldron box in current.Boxes)
                if (!box.Consumed) occupied.Add(box.Cell);

            var reachable = Reachable(board.Floor, current.Player, occupied, current.Holes, out Vector3Int region);
            if (!visited.Add(StateKey(current, region)))
                continue;

            for (int i = 0; i < current.Boxes.Length; i++)
            {
                Cauldron box = current.Boxes[i];
                if (box.Consumed)
                    continue;

                foreach (Vector3Int direction in Directions)
                {
                    var push = new Push(box.Cell, direction);
                    Vector3Int target = box.Cell + direction;
                    if (!reachable.Contains(push.Stand) || !board.Floor.Contains(target) || occupied.Contains(target))
                        continue;
                    bool fills = current.Holes.Contains(target);
                    if (fills && !box.Filler)
                        continue;
                    if (!fills && IsDeadCorner(board, box, target))
                        continue;

                    var boxes = (Cauldron[])current.Boxes.Clone();
                    boxes[i].Cell = target;
                    boxes[i].Consumed = fills;
                    var holes = current.Holes;
                    if (fills)
                    {
                        holes = new HashSet<Vector3Int>(holes);
                        holes.Remove(target);
                    }
                    Waypoint waypoint = current.Hint ?? new Waypoint(push, target, fills);
                    bool canExtend = !current.Hint.HasValue ||
                        (current.CanExtendHint && waypoint.TryExtend(push, target, fills, out waypoint));
                    queue.Enqueue(new Position {
                        Player = box.Cell, Boxes = boxes, Holes = holes, Hint = waypoint, CanExtendHint = canExtend
                    });
                }
            }
        }
        return new Result(null);
    }

    private static bool Won(Board board, Position position)
    {
        foreach (Cauldron box in position.Boxes)
        {
            if (box.Filler)
            {
                if (!box.Consumed) return false;
            }
            else if (box.NeedsGoal &&
                (!board.Goals.TryGetValue(box.Cell, out int color) || color != box.Color))
            {
                return false;
            }
        }
        return true;
    }

    private static bool IsDeadCorner(Board board, Cauldron box, Vector3Int cell)
    {
        if (!box.Filler && (!box.NeedsGoal ||
            (board.Goals.TryGetValue(cell, out int color) && color == box.Color)))
            return false;
        return (!board.Floor.Contains(cell + Vector3Int.left) || !board.Floor.Contains(cell + Vector3Int.right))
            && (!board.Floor.Contains(cell + Vector3Int.up) || !board.Floor.Contains(cell + Vector3Int.down));
    }

    private static HashSet<Vector3Int> Reachable(HashSet<Vector3Int> floor, Vector3Int start,
        HashSet<Vector3Int> occupied, HashSet<Vector3Int> holes, out Vector3Int region)
    {
        var cells = new HashSet<Vector3Int> { start };
        var queue = new Queue<Vector3Int>();
        region = start;
        queue.Enqueue(start);
        while (queue.Count > 0)
        {
            Vector3Int current = queue.Dequeue();
            if (current.x < region.x || (current.x == region.x && current.y < region.y)) region = current;
            foreach (Vector3Int direction in Directions)
            {
                Vector3Int next = current + direction;
                if (floor.Contains(next) && !occupied.Contains(next) && !holes.Contains(next) && cells.Add(next))
                    queue.Enqueue(next);
            }
        }
        return cells;
    }

    private static string StateKey(Position position, Vector3Int region)
    {
        var key = new StringBuilder();
        key.Append(region.x).Append(',').Append(region.y);
        foreach (Cauldron box in position.Boxes)
        {
            key.Append('|').Append(box.Cell.x).Append(',').Append(box.Cell.y);
            if (box.Consumed) key.Append('*');
        }
        return key.ToString();
    }
}
