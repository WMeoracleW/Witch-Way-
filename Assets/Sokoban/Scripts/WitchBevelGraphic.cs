using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(CanvasRenderer))]
public sealed class WitchBevelGraphic : MaskableGraphic
{
    [SerializeField, Min(0f)] internal float Cut;

    protected override void OnPopulateMesh(VertexHelper vertices)
    {
        vertices.Clear();
        Rect r = GetPixelAdjustedRect();
        float c = Mathf.Min(Cut, Mathf.Min(r.width, r.height) / 2);
        Vector2[] corners = {
            new Vector2(r.xMin + c, r.yMin), new Vector2(r.xMin, r.yMin + c),
            new Vector2(r.xMin, r.yMax - c), new Vector2(r.xMin + c, r.yMax),
            new Vector2(r.xMax - c, r.yMax), new Vector2(r.xMax, r.yMax - c),
            new Vector2(r.xMax, r.yMin + c), new Vector2(r.xMax - c, r.yMin)
        };
        foreach (Vector2 corner in corners) vertices.AddVert(corner, color, Vector2.zero);
        for (int i = 1; i < corners.Length - 1; i++) vertices.AddTriangle(0, i, i + 1);
    }
}
