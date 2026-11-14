using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(CanvasRenderer))]
public class TrajectoryGraphUI : MaskableGraphic
{
    [Header("Parâmetros Físicos")]
    [Range(5f, 30f)]
    public float velocity = 20f;

    [Range(10f, 80f)]
    public float angle = 45f;

    public float gravity = 9.81f;

    [Header("Estilo do Gráfico")]
    public Color curveColor = new Color(0f, 0.95f, 1f, 1f); // Neon Cyan
    public Color gridColor = new Color(0.15f, 0.35f, 0.55f, 0.45f);
    public Color axisColor = new Color(0.3f, 0.65f, 0.95f, 0.8f);
    public float curveThickness = 3.5f;
    public float axisThickness = 2f;
    public float gridThickness = 1f;

    [Header("Escala dos Eixos")]
    public float maxDistance = 20f;
    public float maxHeight = 8f;

    public void UpdateGraph(float v, float a)
    {
        velocity = Mathf.Clamp(v, 5f, 30f);
        angle = Mathf.Clamp(a, 5f, 85f);
        SetVerticesDirty();
    }

    protected override void OnPopulateMesh(VertexHelper vh)
    {
        vh.Clear();

        Rect r = rectTransform.rect;
        float width = r.width;
        float height = r.height;

        if (width <= 0 || height <= 0) return;

        // Margens internas para eixos
        float padL = 30f;
        float padB = 25f;
        float padR = 15f;
        float padT = 15f;

        float plotW = width - padL - padR;
        float plotH = height - padB - padT;

        Vector2 origin = new Vector2(r.xMin + padL, r.yMin + padB);

        // 1. Desenha Linhas de Grade
        int gridXCount = 4; // 0, 5, 10, 15, 20 m
        for (int i = 1; i <= gridXCount; i++)
        {
            float normX = (float)i / gridXCount;
            float gx = origin.x + normX * plotW;
            DrawLine(vh, new Vector2(gx, origin.y), new Vector2(gx, origin.y + plotH), gridColor, gridThickness);
        }

        int gridYCount = 4; // 0, 2, 4, 6, 8 m
        for (int j = 1; j <= gridYCount; j++)
        {
            float normY = (float)j / gridYCount;
            float gy = origin.y + normY * plotH;
            DrawLine(vh, new Vector2(origin.x, gy), new Vector2(origin.x + plotW, gy), gridColor, gridThickness);
        }

        // 2. Desenha Eixos X e Y
        // Eixo Horizontal (d)
        DrawLine(vh, origin, new Vector2(origin.x + plotW, origin.y), axisColor, axisThickness);
        // Eixo Vertical (h)
        DrawLine(vh, origin, new Vector2(origin.x, origin.y + plotH), axisColor, axisThickness);

        // 3. Cálculo da Trajetória Parabólica: y(x) = x * tan(theta) - (g * x^2) / (2 * v0^2 * cos^2(theta))
        float rad = angle * Mathf.Deg2Rad;
        float cosA = Mathf.Cos(rad);
        float sinA = Mathf.Sin(rad);
        float tanA = Mathf.Tan(rad);

        float range = (velocity * velocity * Mathf.Sin(2f * rad)) / gravity;
        float peakH = (velocity * velocity * sinA * sinA) / (2f * gravity);

        // Ajusta escala dinâmica para que a curva caiba sempre de forma legível
        float dynamicMaxD = Mathf.Max(maxDistance, range * 1.15f);
        float dynamicMaxH = Mathf.Max(maxHeight, peakH * 1.25f);

        int steps = 50;
        float maxPlotDist = Mathf.Min(range, dynamicMaxD);

        Vector2 prevPoint = origin;
        for (int s = 1; s <= steps; s++)
        {
            float d = (float)s / steps * maxPlotDist;
            float denom = 2f * velocity * velocity * cosA * cosA;
            float h = (denom > 0.001f) ? (d * tanA - (gravity * d * d) / denom) : 0f;
            h = Mathf.Max(0f, h);

            float px = origin.x + (d / dynamicMaxD) * plotW;
            float py = origin.y + (h / dynamicMaxH) * plotH;
            Vector2 currentPoint = new Vector2(px, py);

            DrawLine(vh, prevPoint, currentPoint, curveColor, curveThickness);
            prevPoint = currentPoint;
        }
    }

    private void DrawLine(VertexHelper vh, Vector2 start, Vector2 end, Color color, float thickness)
    {
        Vector2 dir = (end - start).normalized;
        Vector2 normal = new Vector2(-dir.y, dir.x) * (thickness * 0.5f);

        int index = vh.currentVertCount;

        UIVertex vert = UIVertex.simpleVert;
        vert.color = color;

        vert.position = start - normal;
        vh.AddVert(vert);

        vert.position = start + normal;
        vh.AddVert(vert);

        vert.position = end + normal;
        vh.AddVert(vert);

        vert.position = end - normal;
        vh.AddVert(vert);

        vh.AddTriangle(index, index + 1, index + 2);
        vh.AddTriangle(index + 2, index + 3, index);
    }
}
