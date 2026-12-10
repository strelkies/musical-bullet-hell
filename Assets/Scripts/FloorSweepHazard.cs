using UnityEngine;

public class FloorSweepHazard : MonoBehaviour
{
    [Header("Movement & Sizing")]
    public float sweepSpeed = 11f;
    public float minLength = 1.5f;
    public float maxLength = 7.0f;
    public float lengthPerSecondOfSustain = 4.5f;

    private Vector2 startPos;
    private Vector2 moveDir;
    private double spawnDspTime;
    private double pausedTimeAtSpawn;
    private Camera mainCam;
    private bool hasEnteredScreen = false;

    public void InitializeSweep(Vector2 origin, Vector2 direction, double exactSpawnDsp, float sustainDuration)
    {
        startPos = origin;
        moveDir = direction.normalized;
        spawnDspTime = exactSpawnDsp;
        pausedTimeAtSpawn = (GameManager.Instance != null) ? GameManager.Instance.TotalPausedDspTime : 0.0;
        mainCam = Camera.main;

        // Stretch the sweep bar horizontally based on how long the open note sustain lasts
        float targetLength = Mathf.Clamp(sustainDuration * lengthPerSecondOfSustain, minLength, maxLength);
        Vector3 scale = transform.localScale;
        transform.localScale = new Vector3(targetLength, scale.y, scale.z);
    }

    void Update()
    {
        if (GameManager.Instance != null && GameManager.Instance.CurrentState == GameState.Paused)
        {
            return;
        }

        double currentPaused = (GameManager.Instance != null) ? GameManager.Instance.TotalPausedDspTime : 0.0;
        double pausedOffset = currentPaused - pausedTimeAtSpawn;

        float t = (float)((AudioSettings.dspTime - spawnDspTime) - pausedOffset);
        if (t < 0f) t = 0f;

        transform.position = startPos + (moveDir * (sweepSpeed * t));
        CheckScreenBounds();
    }

    private void CheckScreenBounds()
    {
        if (mainCam == null) return;

        Vector3 viewPos = mainCam.WorldToViewportPoint(transform.position);
        // Allow extra horizontal padding (-0.3 to 1.3) so long bars finish crossing before despawning
        bool isOnScreen = viewPos.x >= -0.3f && viewPos.x <= 1.3f && viewPos.y >= -0.2f && viewPos.y <= 1.2f;

        if (isOnScreen)
        {
            hasEnteredScreen = true;
        }
        else if (hasEnteredScreen)
        {
            Destroy(gameObject);
        }
    }
}
