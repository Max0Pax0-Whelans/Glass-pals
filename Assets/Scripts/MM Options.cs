using UnityEngine;
using UnityEngine.SceneManagement;

public class MainMenu : MonoBehaviour
{
    [Header("Panels")]
    [Tooltip("The panel containing the Play, Options, and Quit buttons.")]
    public GameObject mainMenuPanel;

    [Tooltip("The panel containing the Volume, Resolution, and Back button.")]
    public GameObject optionsPanel;

    void Start()
    {
        // Force the correct state when the game starts
        if (mainMenuPanel != null) mainMenuPanel.SetActive(true);
        if (optionsPanel != null) optionsPanel.SetActive(false);
    }

    public void OpenOptions()
    {
        Debug.Log("Options button clicked!"); // Check the console for this!

        if (mainMenuPanel != null) mainMenuPanel.SetActive(false);
        if (optionsPanel != null) optionsPanel.SetActive(true);
    }

    public void CloseOptions()
    {
        Debug.Log("Back button clicked!");

        if (optionsPanel != null) optionsPanel.SetActive(false);
        if (mainMenuPanel != null) mainMenuPanel.SetActive(true);
    }

    public void PlayGame(string sceneName)
    {
        SceneManager.LoadScene(sceneName);
    }

    public void QuitGame()
    {
        Application.Quit();
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#endif
    }
}