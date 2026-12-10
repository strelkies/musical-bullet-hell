using System.IO;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement; // Required for loading scenes
using TMPro;

public class FileListLoader : MonoBehaviour
{
    [Header("UI References")]
    [SerializeField] private Transform contentContainer;
    [SerializeField] private GameObject buttonPrefab;

    [Header("Settings")]
    [SerializeField] private string subFolderName = "Songs";
    [SerializeField] private string gameSceneName = "Game"; // Match your exact scene name

    private void Start()
    {
        PopulateFileList();
    }

    public void PopulateFileList()
    {
        foreach (Transform child in contentContainer)
        {
            Destroy(child.gameObject);
        }

        string folderPath = Path.Combine(Application.streamingAssetsPath, subFolderName);

        if (!Directory.Exists(folderPath))
        {
            Debug.LogWarning($"Directory not found: {folderPath}");
            return;
        }

        string[] files = Directory.GetFiles(folderPath, "*.mp3");

        foreach (string filePath in files)
        {
            string songTitle = Path.GetFileNameWithoutExtension(filePath);

            GameObject newButtonObj = Instantiate(buttonPrefab, contentContainer);
            newButtonObj.name = songTitle;

            TMP_Text buttonText = newButtonObj.GetComponentInChildren<TMP_Text>();
            if (buttonText != null)
            {
                buttonText.text = songTitle;
            }

            string capturedPath = filePath;
            Button button = newButtonObj.GetComponent<Button>();
            if (button != null)
            {
                button.onClick.AddListener(() => OnFileClicked(capturedPath));
            }
        }
    }

    private void OnFileClicked(string fullFilePath)
    {
        // Save the chosen song path and switch scenes
        SongSelection.SelectedSongPath = fullFilePath;
        SceneManager.LoadScene(gameSceneName);
    }
}
