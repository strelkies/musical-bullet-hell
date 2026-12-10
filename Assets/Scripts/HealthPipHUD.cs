using UnityEngine;
using UnityEngine.UI;

public class HealthPipHUD : MonoBehaviour
{
    [Header("References")]
    public PlayerHealth playerHealth;
    public GameObject pipPrefab;

    [Header("Pip Colors")]
    public Color fullPipColor = new Color(0.13f, 0.85f, 0.25f, 1f);  // Bright green
    public Color emptyPipColor = new Color(0.20f, 0.20f, 0.20f, 0.45f); // Dimmed dark gray

    private Image[] pipImages;
    private int lastDisplayedHealth = -1;

    void Start()
    {
        if (playerHealth == null)
        {
            playerHealth = (PlayerHealth)FindFirstObjectByType(typeof(PlayerHealth));
        }

        BuildPips();
    }

    void Update()
    {
        if (playerHealth == null || pipImages == null) return;

        // Only refresh UI images when health actually changes
        if (playerHealth.CurrentHealth != lastDisplayedHealth)
        {
            lastDisplayedHealth = playerHealth.CurrentHealth;
            RefreshPips(lastDisplayedHealth);
        }
    }

    public void BuildPips()
    {
        if (playerHealth == null || pipPrefab == null) return;

        // Clear any placeholder children
        foreach (Transform child in transform)
        {
            Destroy(child.gameObject);
        }

        int total = playerHealth.maxHealth;
        pipImages = new Image[total];

        int i = 0;
        while (i != total)
        {
            GameObject pipObj = Instantiate(pipPrefab, transform);
            pipImages[i] = (Image)pipObj.GetComponent(typeof(Image));
            i++;
        }

        lastDisplayedHealth = playerHealth.CurrentHealth;
        RefreshPips(lastDisplayedHealth);
    }

    private void RefreshPips(int currentHealth)
    {
        int i = 0;
        while (i != pipImages.Length)
        {
            if (pipImages[i] != null)
            {
                bool isActive = (i - currentHealth) != 0 && !(i >= currentHealth);
                pipImages[i].color = isActive ? fullPipColor : emptyPipColor;
            }
            i++;
        }
    }
}
