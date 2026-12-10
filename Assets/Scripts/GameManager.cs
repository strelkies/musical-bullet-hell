using UnityEngine;
using UnityEngine.InputSystem;
using TMPro;

public enum GameState
{
    MainMenu,
    SongSelect,
    Playing,
    Paused,
    Results
}

public class GameManager : MonoBehaviour
{
    public static GameManager Instance { get; private set; }

    [Header("Menu Panels")]
    public GameObject mainMenuPanel;
    public GameObject songSelectPanel;
    public GameObject pausePanel;
    public GameObject resultsPanel;

    [Header("Gameplay References")]
    public RhythmSpawner spawner;
    public AudioSource musicSource;

    [Header("Results UI")]
    public TextMeshProUGUI resultTitleText;
    public TextMeshProUGUI resultStatsText;

    public GameState CurrentState { get; private set; }

    // DSP Pause Tracking
    private double pauseStartDspTime;
    public double TotalPausedDspTime { get; private set; }

    private string currentChartPath;
    private string currentAudioPath;

    void Awake()
    {
        if (Instance == null) Instance = this;
        else Destroy(gameObject);
    }

    void Start()
    {
        ShowMainMenu();
    }

    void Update()
    {
        // Unity 6 New Input System check for Escape key
        if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
        {
            if (CurrentState == GameState.Playing) PauseGame();
            else if (CurrentState == GameState.Paused) ResumeGame();
        }
    }

    private void SetActivePanel(GameObject activePanel)
    {
        mainMenuPanel.SetActive(activePanel == mainMenuPanel);
        songSelectPanel.SetActive(activePanel == songSelectPanel);
        pausePanel.SetActive(activePanel == pausePanel);
        resultsPanel.SetActive(activePanel == resultsPanel);
    }

    // --- MENU NAVIGATION ---

    public void ShowMainMenu()
    {
        CurrentState = GameState.MainMenu;
        Time.timeScale = 1f;
        musicSource.Stop();
        ClearActiveProjectiles();
        SetActivePanel(mainMenuPanel);
    }

    public void ShowSongSelect()
    {
        CurrentState = GameState.SongSelect;
        Time.timeScale = 1f;
        musicSource.Stop();
        ClearActiveProjectiles();
        SetActivePanel(songSelectPanel);
    }

    public void StartSong(string chartPath, string audioPath)
    {
        currentChartPath = chartPath;
        currentAudioPath = audioPath;

        CurrentState = GameState.Playing;
        Time.timeScale = 1f;
        TotalPausedDspTime = 0.0;
        SetActivePanel(null);

        spawner.LoadAndStartSong(chartPath, audioPath);
    }

    public void PauseGame()
    {
        if (CurrentState != GameState.Playing) return;

        CurrentState = GameState.Paused;
        Time.timeScale = 0f;
        pauseStartDspTime = AudioSettings.dspTime;
        musicSource.Pause();
        SetActivePanel(pausePanel);
    }

    public void ResumeGame()
    {
        if (CurrentState != GameState.Paused) return;

        TotalPausedDspTime += (AudioSettings.dspTime - pauseStartDspTime);

        CurrentState = GameState.Playing;
        Time.timeScale = 1f;
        musicSource.UnPause();
        SetActivePanel(null);
    }

    public void RestartSong()
    {
        ClearActiveProjectiles();
        StartSong(currentChartPath, currentAudioPath);
    }

    public void ShowResults(bool cleared, int hitsTaken, float survivalPercent)
    {
        CurrentState = GameState.Results;
        Time.timeScale = 1f;
        musicSource.Stop();
        ClearActiveProjectiles();

        resultTitleText.text = cleared ? "STAGE CLEARED" : "FAILED";
        resultStatsText.text = $"Survival: {survivalPercent:F1}%\nHits Taken: {hitsTaken}";

        SetActivePanel(resultsPanel);
    }

    public void QuitGame()
    {
        Application.Quit();
    }

    private void ClearActiveProjectiles()
    {
        // Unity 6 FindObjectsByType API
        Object[] activeProjs = FindObjectsByType(typeof(ProjectileController), FindObjectsSortMode.None);
        int i = 0;
        while (i != activeProjs.Length)
        {
            ProjectileController fp = (ProjectileController)activeProjs[i];
            Destroy(fp.gameObject);
            i++;
        }
    }
}
