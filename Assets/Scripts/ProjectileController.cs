using UnityEngine;

public enum PathShape
{
    Straight,
    SineWave,
    SpiralOut,
    CurveLeft,
    CurveRight
}

public class ProjectileController : MonoBehaviour
{
    public PathShape shape = PathShape.Straight;
    public float speed = 8f;

    private Camera mainCam;
    private bool hasEnteredScreen = false;

    [Header("Wave / Curve Settings")]
    public float frequency = 4f;   // Oscillation rate
    public float amplitude = 1.5f; // Width of wave

    private Vector2 startPos;
    private Vector2 forwardDir;
    private Vector2 perpDir;
    private double spawnTime;

    public void Initialize(Vector2 origin, Vector2 direction, PathShape pathShape, double spawnDspTime)
    {
        startPos = origin;
        forwardDir = direction.normalized;
        // sideways wave offset
        perpDir = new Vector2(-forwardDir.y, forwardDir.x);
        shape = pathShape;
        spawnTime = spawnDspTime;
    }

    void Start()
    {
        mainCam = Camera.main;
    }

    void Update()
    {
        float t = (float)(AudioSettings.dspTime - spawnTime);
        if (t < 0f) t = 0f; // Prevent negative movement if spawned slightly early on a frame
        transform.position = CalculatePosition(t);

        CheckScreenBounds();
    }

    void CheckScreenBounds()
    {
        if (mainCam == null) return;

        Vector3 viewPos = mainCam.WorldToViewportPoint(transform.position);
        bool isOnScreen = viewPos.x >= 0f && viewPos.x <= 1f && viewPos.y >= 0f && viewPos.y <= 1f;

        // projectiles initialize offscreen and get destroyed the next time they go offscreen
        if (isOnScreen)
            hasEnteredScreen = true;
        else if (hasEnteredScreen)
            Destroy(gameObject);
    }

    private Vector2 CalculatePosition(float t) 
    {
        float forwardDist = speed * t;
        float sideOffset = 0f;

        switch (shape)
        {
            case PathShape.Straight:
                sideOffset = 0f;
                break;
            
            case PathShape.SineWave:
                // y = amp * sin(freq * time)
                sideOffset = Mathf.Sin(t * frequency) * amplitude;
                break;

            case PathShape.CurveLeft:
                // y = amp * t^2
                sideOffset = amplitude * (t * t);
                break;
            case PathShape.CurveRight:
                sideOffset = -amplitude * (t * t);
                break;

            case PathShape.SpiralOut:
                // expanding circular path about origin
                float radius = speed * t * 0.5f;
                float angle = t * frequency;
                return startPos + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * radius;
        }

        return startPos + (forwardDir * forwardDist) + (perpDir * sideOffset);
    }
}
