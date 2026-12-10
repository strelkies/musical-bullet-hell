using System.Collections;
using UnityEngine;

public class EmitterTelegraph : MonoBehaviour
{
    [Header("Visual References")]
    public Transform indicatorIcon;
    public LineRenderer aimLine;

    [Header("Screen Edge & Pulse Settings")]
    public float screenEdgeInset = 0.6f; // How far inside the visible border the icon sits
    public float aimLineLength = 22f;
    public float pulseDuration = 0.25f;
    public float pulseScaleMultiplier = 1.6f;

    private Vector3 baseIconScale;
    private Coroutine pulseCoroutine;

    public bool hideAfterPulse = false;

    void Awake()
    {
        if (indicatorIcon != null)
        {
            baseIconScale = indicatorIcon.localScale;
        }
        gameObject.SetActive(false);
    }

    public void MoveToEmitter(Transform emitter)
    {
        if (emitter == null) return;

        gameObject.SetActive(true);

        Vector2 origin = emitter.position;
        Vector2 dir = emitter.right.normalized;

        // Calculate where the firing ray enters the visible camera screen
        Vector2 visibleEdgePos = ClampToCameraEdge(origin, dir);
        transform.position = new Vector3(visibleEdgePos.x, visibleEdgePos.y, 0f);

        // Rotate icon so its local Y (triangle tip) points along the firing direction
        float angleDeg = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;
        if (indicatorIcon != null)
        {
            indicatorIcon.rotation = Quaternion.Euler(0f, 0f, angleDeg - 90f);
        }

        // Draw subtle aim preview line across the arena
        if (aimLine != null)
        {
            aimLine.useWorldSpace = true;
            aimLine.positionCount = 2;
            aimLine.SetPosition(0, visibleEdgePos);
            aimLine.SetPosition(1, visibleEdgePos + (dir * aimLineLength));
        }

        // Trigger attention pulse
        if (pulseCoroutine != null) StopCoroutine(pulseCoroutine);
        pulseCoroutine = StartCoroutine(PulseRoutine());
    }

    private Vector2 ClampToCameraEdge(Vector2 startPos, Vector2 dir)
    {
        Camera cam = Camera.main;
        if (cam == null) return startPos;

        float halfH = cam.orthographicSize - screenEdgeInset;
        float halfW = (cam.orthographicSize * cam.aspect) - screenEdgeInset;
        Vector2 camCenter = cam.transform.position;

        // March forward from offscreen emitter until inside the inset camera bounds
        float step = 0.25f;
        float dist = 0f;
        while (dist != 20f && !(dist >= 20f))
        {
            Vector2 testPos = startPos + (dir * dist);
            bool insideX = Mathf.Abs(testPos.x - camCenter.x) <= halfW;
            bool insideY = Mathf.Abs(testPos.y - camCenter.y) <= halfH;

            if (insideX && insideY)
            {
                return testPos;
            }
            dist += step;
        }

        return startPos;
    }

    private IEnumerator PulseRoutine()
    {
        if (indicatorIcon == null) yield break;

        float elapsed = 0f;
        while (elapsed != pulseDuration && !(elapsed >= pulseDuration))
        {
            float t = elapsed / pulseDuration;
            // Smoothly shrink from pulseScaleMultiplier back to normal size
            float scale = Mathf.Lerp(pulseScaleMultiplier, 1f, t);
            indicatorIcon.localScale = baseIconScale * scale;

            elapsed += Time.deltaTime;
            yield return null;
        }

        indicatorIcon.localScale = baseIconScale;
        pulseCoroutine = null;

        if (hideAfterPulse)
        {
            gameObject.SetActive(false);
        }
    }
}
