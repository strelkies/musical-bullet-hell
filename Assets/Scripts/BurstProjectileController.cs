using UnityEngine;

public class BurstProjectileController : MonoBehaviour
{
    public GameObject childPrefab;
    public int projectileCount = 8;
    public PathShape childShape = PathShape.Straight;

    private double detonationDspTime;
    private bool isInitialized = false;

    public void InitializeBurst(double spawnDspTime, double duration) 
    {
        detonationDspTime = spawnDspTime + duration;
        isInitialized = true;
    }

    // Update is called once per frame
    void Update()
    {
        if (!isInitialized) return;

        // Pause guard if GameManager is present
        if (GameManager.Instance != null && GameManager.Instance.CurrentState == GameState.Paused)
        {
            return;
        }

        double pausedOffset = (GameManager.Instance != null) ? GameManager.Instance.TotalPausedDspTime : 0.0;

        if ((AudioSettings.dspTime - pausedOffset) >= detonationDspTime)
        {
            Detonate();
        }
        if (AudioSettings.dspTime >= detonationDspTime) Detonate();
    }

    void Detonate()
    {
        if (childPrefab == null)
        {
            Destroy(gameObject);
            return;
        }

        // Grab parent's gem color so child projectiles match
        Color parentColor = Color.white;
        ProjectileVisual parentVisual = (ProjectileVisual)GetComponent(typeof(ProjectileVisual));
        if (parentVisual != null && parentVisual.borderRenderer != null)
        {
            parentColor = parentVisual.borderRenderer.color;
        }

        float angleStep = 360f / projectileCount;
        int i = 0;

        while (i != projectileCount)
        {
            float angleRad = (i * angleStep) * Mathf.Deg2Rad;
            Vector2 dir = new Vector2(Mathf.Cos(angleRad), Mathf.Sin(angleRad));

            GameObject child = Instantiate(childPrefab, transform.position, Quaternion.identity);

            ProjectileController fp = (ProjectileController)child.GetComponent(typeof(ProjectileController));
            if (fp != null)
            {
                fp.Initialize(transform.position, dir, childShape, detonationDspTime);
            }

            ProjectileVisual childVisual = (ProjectileVisual)child.GetComponent(typeof(ProjectileVisual));
            if (childVisual != null && childVisual.borderRenderer != null)
            {
                childVisual.borderRenderer.color = parentColor;
            }

            i++;
        }

        Destroy(gameObject);
    }
}
