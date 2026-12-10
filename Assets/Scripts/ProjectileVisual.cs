using UnityEngine;

public class ProjectileVisual : MonoBehaviour
{
    public SpriteRenderer borderRenderer;

    // 5 frets, and open strums
    private static readonly Color[] GemColors = new Color[]
    {
        new Color(0.13f, 0.85f, 0.25f), // 0
        new Color(0.95f, 0.18f, 0.18f), // 1
        new Color(0.98f, 0.85f, 0.12f), // 2
        new Color(0.18f, 0.55f, 0.98f), // 3
        new Color(0.98f, 0.50f, 0.10f)  // 4
    };

    private static readonly Color OpenNotePurple = new Color(0.68f, 0.20f, 0.95f); // 7

    public void SetLaneColor(int lane)
    {
        if (borderRenderer == null) return;

        if (lane == 7)
        {
            borderRenderer.color = OpenNotePurple;
        }
        else if (lane >= 0 && lane <= 4)
        {
            borderRenderer.color = GemColors[lane];
        }
    }
}

