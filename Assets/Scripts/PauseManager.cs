using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.InputSystem; // Added for the new Input System

public class PauseManager : MonoBehaviour
{
    public GameObject PauseMenuPanel;
    public static bool isPaused = false;

    void Start()
    {
        // Ensures clean state if the scene is reloaded
        isPaused = false;
        Time.timeScale = 1f;
        if (PauseMenuPanel != null)
            PauseMenuPanel.SetActive(false);
    }

    void Update()
    {
        // Checks both Escape (keyboard) and Start button (gamepad)
        bool escapePressed = Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame;

        if (escapePressed)
        {
            if (isPaused)
                Resume();
            else
                Pause();
        }
    }

    public void Pause()
    {
        PauseMenuPanel.SetActive(true);
        Time.timeScale = 0f;
        isPaused = true;
    }

    public void Resume()
    {
        PauseMenuPanel.SetActive(false);
        Time.timeScale = 1f;
        isPaused = false;
    }

    public void LoadMainMenu(string sceneName)
    {
        Time.timeScale = 1f;
        isPaused = false;
        SceneManager.LoadScene(sceneName);
    }
}
