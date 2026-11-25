using UnityEngine;

public class BurstProjectileController : MonoBehaviour
{
    public GameObject childPrefab;
    public int projectileCount = 8;
    public float timeUntilBurst = 1.0f; // (60f / BPM) * beatsToWait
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

        if (AudioSettings.dspTime >= detonationDspTime) Detonate();
    }

    void Detonate()
    {
        float angleStep = 360f / projectileCount;

        for (int i = 0; i < projectileCount; i++)
        {
            float angleRad = (i * angleStep) * Mathf.Deg2Rad;
            Vector2 dir = new Vector2(Mathf.Cos(angleRad), Mathf.Sin(angleRad));

            GameObject child = Instantiate(childPrefab, transform.position, Quaternion.identity);
            ProjectileController fp = child.GetComponent<ProjectileController>();
            if (fp != null)
                fp.Initialize(transform.position, dir, childShape, detonationDspTime);
        }
        
        Destroy(gameObject);
    }
}
