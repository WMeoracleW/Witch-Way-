using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

[DisallowMultipleComponent]
[RequireComponent(typeof(Canvas))]
public sealed class GameBoosters : MonoBehaviour
{
    internal static GameBoosters Current { get; private set; }
    internal bool ShopOpen => shop != null && shop.Visible;

    private struct Move
    {
        internal PlayerController Player;
        internal Vector3 Position;
        internal Vector3 Facing;
        internal BoxController Box;
        internal BoxController.UndoState BoxState;
    }

    private readonly Stack<Move> history = new Stack<Move>();
    private PlayerController player;
    private Canvas canvas;
    [SerializeField] private WitchShopView shop;
    [SerializeField] private Button undoButton, hintButton;
    [SerializeField] private TMP_Text undoCount, hintCount, runesCount, rewardText, feedback;
    [SerializeField] private RectTransform hintDestinationMarker, hintCauldronMarker;

    private WitchHintSolver.Waypoint? activeHint;
    private BoxController activeHintBox;
    private int hintPushes;
    private Grid hintGrid;
    private bool searching;
    private int revision;
    private float nextRefresh;
    private float hideFeedbackAt;

    private void Awake()
    {
        Current = this;
        canvas = GetComponent<Canvas>();
        shop.Initialize(UpdateCounts);

        if (undoButton != null)
        {
            player = FindFirstObjectByType<PlayerController>();
            ClearMarker();
            feedback.transform.parent.gameObject.SetActive(false);
            UpdateCounts();
        }
    }

    public void OpenShop()
    {
        bool gameplay = undoButton != null;
        if (!gameplay || Time.timeScale > 0f)
            shop.Open(gameplay);
    }

    private void OnDestroy()
    {
        if (Current == this)
            Current = null;
    }

    public void RecordMove(PlayerController mover, Vector3 position, Vector3 facing,
        BoxController box, BoxController.UndoState boxState)
    {
        history.Push(new Move { Player = mover, Position = position, Facing = facing, Box = box, BoxState = boxState });
        revision++;
        if (box != null && activeHint.HasValue)
        {
            var waypoint = activeHint.Value;
            bool followedHint = box == activeHintBox &&
                hintGrid.WorldToCell(box.transform.position) == waypoint.CellAfterPush(hintPushes + 1);
            if (!followedHint || ++hintPushes >= waypoint.PushCount)
                ClearMarker();
        }
        UpdateCounts();
    }

    public void UseUndo()
    {
        if (Time.timeScale <= 0f || history.Count == 0 || !BoosterInventory.TryUse(BoosterType.Undo))
            return;
        Move move = history.Pop();
        if (move.Box != null)
            move.Box.RestoreUndoState(move.BoxState);
        move.Player.RestoreUndoPosition(move.Position, move.Facing);
        Physics2D.SyncTransforms();
        revision++;
        ClearMarker();
        UpdateCounts();
    }

    public async void UseHint()
    {
        if (searching || Time.timeScale <= 0)
            return;
        if (activeHint.HasValue)
        {
            ShowWaypointMessage(activeHint.Value);
            return;
        }
        BoosterInventory.RefreshDailyAllowance();
        if (BoosterInventory.TotalUses(BoosterType.Hint) <= 0)
            return;
        if (!WitchHintSolver.TryRead(player, out var board, out Grid grid))
        {
            Message("Hint unavailable for this board.");
            return;
        }

        int startingRevision = revision;
        searching = true;
        UpdateCounts();
        Message("Finding the next target...");
        WitchHintSolver.Result result;
        try { result = await Task.Run(() => WitchHintSolver.FindNext(board)); }
        catch (Exception error)
        {
            Debug.LogException(error);
            if (this != null)
            {
                searching = false;
                UpdateCounts();
                Message("Hint unavailable.");
            }
            return;
        }
        if (this == null)
            return;

        searching = false;
        if (startingRevision != revision || Time.timeScale <= 0)
        {
            UpdateCounts();
            Message("The board changed. Try Hint again.");
            return;
        }
        if (!result.Hint.HasValue)
        {
            UpdateCounts();
            Message(result.TimedOut ? "No hint found in time. Try a different move." : "No route from here. Try Undo.");
            return;
        }
        var hint = result.Hint.Value;
        var targetBox = Array.Find(FindObjectsByType<BoxController>(FindObjectsSortMode.None),
            box => !box.HasFilledHole && grid.WorldToCell(box.transform.position) == hint.First.Box);
        if (targetBox == null || hintDestinationMarker == null || hintCauldronMarker == null)
        {
            Message("Hint unavailable for this board.");
        }
        else if (BoosterInventory.TryUse(BoosterType.Hint))
        {
            activeHint = hint;
            activeHintBox = targetBox;
            hintPushes = 0;
            hintGrid = grid;
            ShowWaypointMessage(hint);
        }
        UpdateCounts();
    }

    private void ShowWaypointMessage(WitchHintSolver.Waypoint hint) =>
        Message(hint.FillsHole ? "Push the marked gray cauldron into the highlighted hole."
                              : "Move the marked cauldron to the gold rune.");

    private void ClearMarker()
    {
        if (activeHint.HasValue && feedback != null)
            feedback.transform.parent.gameObject.SetActive(false);
        activeHint = null;
        activeHintBox = null;
        if (hintDestinationMarker != null) hintDestinationMarker.gameObject.SetActive(false);
        if (hintCauldronMarker != null) hintCauldronMarker.gameObject.SetActive(false);
    }

    private void Message(string value)
    {
        if (feedback == null) return;
        feedback.text = value;
        feedback.transform.parent.gameObject.SetActive(true);
        hideFeedbackAt = Time.unscaledTime + 3.8f;
    }

    internal void ShowReward(int amount)
    {
        if (rewardText != null)
            rewardText.text = amount > 0 ? $"+{amount} Runes earned" : "First-clear reward collected";
        ClearMarker();
        UpdateCounts();
    }

    private void UpdateCounts()
    {
        BoosterInventory.RefreshDailyAllowance();
        if (undoCount == null)
            return;
        int undo = BoosterInventory.TotalUses(BoosterType.Undo);
        int hint = BoosterInventory.TotalUses(BoosterType.Hint);
        undoCount.text = undo.ToString();
        hintCount.text = hint.ToString();
        runesCount.text = BoosterInventory.Runes.ToString();
        undoButton.interactable = undo > 0 && history.Count > 0;
        hintButton.interactable = (hint > 0 || activeHint.HasValue) && !searching;
    }

    private void Update()
    {
        if (Time.unscaledTime < nextRefresh)
            return;
        nextRefresh = Time.unscaledTime + .25f;
        UpdateCounts();
        if (feedback != null && !activeHint.HasValue && Time.unscaledTime >= hideFeedbackAt)
            feedback.transform.parent.gameObject.SetActive(false);
        shop?.Refresh();
    }

    private void LateUpdate()
    {
        if (!activeHint.HasValue || activeHintBox == null || hintGrid == null)
            return;
        Camera worldCamera = Camera.main;
        if (worldCamera == null)
            return;
        PlaceMarker(hintDestinationMarker, activeHint.Value.Target, worldCamera);
        PlaceMarker(hintCauldronMarker, hintGrid.WorldToCell(activeHintBox.transform.position), worldCamera);
    }

    private void PlaceMarker(RectTransform marker, Vector3Int cell, Camera worldCamera)
    {
        RectTransform parent = (RectTransform)marker.parent;
        Camera uiCamera = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
        Vector2 center = ProjectCell(cell, parent, worldCamera, uiCamera);
        Vector2 right = ProjectCell(cell + Vector3Int.right, parent, worldCamera, uiCamera);
        Vector2 up = ProjectCell(cell + Vector3Int.up, parent, worldCamera, uiCamera);
        marker.localPosition = center;
        marker.sizeDelta = new Vector2(Vector2.Distance(center, right), Vector2.Distance(center, up)) * .88f;
        if (!marker.gameObject.activeSelf)
            marker.gameObject.SetActive(true);
    }

    private Vector2 ProjectCell(Vector3Int cell, RectTransform parent, Camera worldCamera, Camera uiCamera)
    {
        Vector2 point = worldCamera.WorldToScreenPoint(hintGrid.GetCellCenterWorld(cell));
        RectTransformUtility.ScreenPointToLocalPointInRectangle(parent, point, uiCamera, out Vector2 local);
        return local;
    }
}
