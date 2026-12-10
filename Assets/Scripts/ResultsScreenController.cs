using UnityEngine;
using TMPro;

public class ResultsScreenController : MonoBehaviour
{
    [Header("UI Panel & Text References")]
    public GameObject resultsPanel;
    public TextMeshProUGUI statusBannerText; // Shows "PASSED SONG!" vs defeated header
    public TextMeshProUGUI hitsCounterText;
    public TextMeshProUGUI survivalPercentText;

    [Header("Gameplay References")]
    public PlayerHealth playerHealth;
    public RhythmSpawner spawner;

    void Start()
    {
        if (resultsPanel != null)
        {
            resultsPanel.SetActive(false);
        }

        if (playerHealth == null)
        {
            playerHealth = (PlayerHealth)FindFirstObjectByType(typeof(PlayerHealth));
        }

        if (spawner == null)
        {
            spawner = (RhythmSpawner)FindFirstObjectByType(typeof(RhythmSpawner));
        }
    }

    public void ShowEndOfSongResults()
    {
        if (resultsPanel != null)
        {
            resultsPanel.SetActive(true);
        }

        bool survived = (playerHealth != null) && !playerHealth.IsDefeated;
        int totalHits = (playerHealth != null) ? playerHealth.HitsTaken : 0;

        double totalDuration = (spawner != null && spawner.TotalSongDuration > 0.0) ? spawner.TotalSongDuration : 1.0;
        double aliveDuration = survived ? totalDuration : playerHealth.DeathSongTime;

        float survivalPercent = Mathf.Clamp((float)((aliveDuration / totalDuration) * 100.0), 0f, 100f);

        if (statusBannerText != null)
        {
            statusBannerText.text = survived ? "PASSED SONG!" : "SONG FINISHED";
            statusBannerText.color = survived ? new Color(0.13f, 0.85f, 0.25f) : new Color(0.95f, 0.30f, 0.30f);
        }

        if (hitsCounterText != null)
        {
            hitsCounterText.text = "Hits Taken: " + totalHits;
        }

        if (survivalPercentText != null)
        {
            survivalPercentText.text = "Alive: " + survivalPercent.ToString("F1") + "%";
        }
    }
}
