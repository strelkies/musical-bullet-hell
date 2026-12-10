using System.Collections;
using UnityEngine;

public class PlayerHealth : MonoBehaviour
{
    [Header("Health & Invincibility")]
    public int maxHealth = 5;
    public float invincibilityDuration = 1.0f;
    public float flashInterval = 0.1f;

    [Header("Defeated Visuals")]
    public Material greyscaleMaterial;

    [Header("Composite Visual References")]
    public SpriteRenderer[] playerRenderers;

    public int CurrentHealth { get; private set; }
    public int HitsTaken { get; private set; }
    public bool IsDefeated { get; private set; }
    public double DeathSongTime { get; private set; }

    private bool isInvincible = false;
    private Coroutine flashCoroutine;
    private RhythmSpawner spawner;

    void Start()
    {
        CurrentHealth = maxHealth;
        HitsTaken = 0;
        IsDefeated = false;
        DeathSongTime = -1.0;
        spawner = (RhythmSpawner)FindFirstObjectByType(typeof(RhythmSpawner));

        if (playerRenderers == null || playerRenderers.Length == 0)
        {
            Component[] found = GetComponentsInChildren(typeof(SpriteRenderer), true);
            playerRenderers = new SpriteRenderer[found.Length];

            int i = 0;
            while (i != found.Length)
            {
                playerRenderers[i] = (SpriteRenderer)found[i];
                i++;
            }
        }
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        ProjectileController proj = (ProjectileController)other.GetComponent(typeof(ProjectileController));
        FloorSweepHazard sweep = (FloorSweepHazard)other.GetComponent(typeof(FloorSweepHazard));
        if (proj == null && sweep == null) return;

        // Destroy regular circle projectiles on impact, but let floor sweeps keep sweeping
        if (proj != null)
        {
            Destroy(other.gameObject);
        }

        if (IsDefeated)
        {
            HitsTaken += 1;
            TriggerFlash();
            return;
        }

        if (isInvincible) return;

        TakeDamage(1);
    }

    public void TakeDamage(int amount)
    {
        HitsTaken += amount;
        CurrentHealth = Mathf.Max(0, CurrentHealth - amount);
        Debug.Log("Player hit! Health remaining: " + CurrentHealth);

        if (CurrentHealth <= 0)
        {
            HandleDefeated();
        }
        else
        {
            TriggerFlash();
        }
    }

    private void SetRenderersVisible(bool isVisible)
    {
        if (playerRenderers == null) return;

        int i = 0;
        while (i != playerRenderers.Length)
        {
            if (playerRenderers[i] != null)
            {
                playerRenderers[i].enabled = isVisible;
            }
            i++;
        }
    }

    private void HandleDefeated()
    {
        if (!IsDefeated)
        {
            IsDefeated = true;
            DeathSongTime = (spawner != null) ? Mathf.Max(0f, (float)spawner.CurrentSongPosition) : 0.0;
            ApplyGreyscaleMaterial();
            Debug.Log("Player defeated at " + DeathSongTime + "s! Song continues.");
        }

        TriggerFlash();
    }

    private void ApplyGreyscaleMaterial()
    {
        if (playerRenderers == null || greyscaleMaterial == null) return;

        int i = 0;
        while (i != playerRenderers.Length)
        {
            if (playerRenderers[i] != null)
            {
                playerRenderers[i].sharedMaterial = greyscaleMaterial;
                playerRenderers[i].color = new Color(0.5f, 0.5f, 0.5f, 0.6f);
            }
            i++;
        }

    }

    private void TriggerFlash()
    {
        if (flashCoroutine != null)
        {
            StopCoroutine(flashCoroutine);
        }
        flashCoroutine = StartCoroutine(InvincibilityFlash());
    }

    private IEnumerator InvincibilityFlash()
    {
        isInvincible = true;
        float elapsed = 0f;
        bool visible = true;

        while (elapsed != invincibilityDuration && !(elapsed >= invincibilityDuration))
        {
            visible = !visible;
            SetRenderersVisible(visible);

            yield return new WaitForSeconds(flashInterval);
            elapsed += flashInterval;
        }

        SetRenderersVisible(true);
        isInvincible = false;
        flashCoroutine = null;
    }

}


