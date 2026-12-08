using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(CanvasRenderer))]
public sealed class WitchHintMarker : MaskableGraphic
{
    [SerializeField] private bool destination;

    protected override void OnPopulateMesh(VertexHelper mesh)
    {
        mesh.Clear();
        Rect rect = GetPixelAdjustedRect();
        float size = Mathf.Min(rect.width, rect.height);
        if (size <= 0f)
            return;

        var shadow = new Color(.06f, .025f, .10f, .9f);
        if (destination)
        {
            DrawRing(mesh, rect.center, size * .36f, size * .09f, shadow);
            DrawRing(mesh, rect.center, size * .36f, size * .04f, color);
            float tip = size * .11f;
            AddQuad(mesh, rect.center + Vector2.up * tip, rect.center + Vector2.right * tip,
                rect.center + Vector2.down * tip, rect.center + Vector2.left * tip, color);
            return;
        }

        DrawCorners(mesh, rect.center, size, size * .10f, shadow);
        DrawCorners(mesh, rect.center, size, size * .052f, color);
    }

    private static void DrawRing(VertexHelper mesh, Vector2 center, float radius, float width, Color ink)
    {
        const int sides = 32;
        float inner = radius - width * .5f;
        float outer = radius + width * .5f;
        for (int side = 0; side < sides; side++)
        {
            float start = (2f * Mathf.PI / sides) * side;
            float end = (2f * Mathf.PI / sides) * (side + 1);
            var a = new Vector2(Mathf.Cos(start), Mathf.Sin(start));
            var b = new Vector2(Mathf.Cos(end), Mathf.Sin(end));
            AddQuad(mesh, center + a * inner, center + b * inner, center + b * outer, center + a * outer, ink);
        }
    }

    private static void DrawCorners(VertexHelper mesh, Vector2 center, float size, float width, Color ink)
    {
        float edge = size * .45f;
        float arm = size * .22f;
        float half = width * .5f;
        for (int x = -1; x <= 1; x += 2)
        {
            for (int y = -1; y <= 1; y += 2)
            {
                var corner = center + new Vector2(x * edge, y * edge);
                Vector2 inwardX = Vector2.left * (x * arm);
                Vector2 inwardY = Vector2.down * (y * arm);
                AddQuad(mesh, corner - Vector2.up * half, corner + inwardX - Vector2.up * half,
                    corner + inwardX + Vector2.up * half, corner + Vector2.up * half, ink);
                AddQuad(mesh, corner - Vector2.right * half, corner + inwardY - Vector2.right * half,
                    corner + inwardY + Vector2.right * half, corner + Vector2.right * half, ink);
            }
        }
    }

    private static void AddQuad(VertexHelper mesh, Vector2 a, Vector2 b, Vector2 c, Vector2 d, Color ink)
    {
        int first = mesh.currentVertCount;
        mesh.AddVert(a, ink, Vector2.zero);
        mesh.AddVert(b, ink, Vector2.zero);
        mesh.AddVert(c, ink, Vector2.zero);
        mesh.AddVert(d, ink, Vector2.zero);
        mesh.AddTriangle(first, first + 1, first + 2);
        mesh.AddTriangle(first, first + 2, first + 3);
    }
}
