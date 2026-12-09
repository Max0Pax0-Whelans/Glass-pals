using UnityEngine;
using UnityEngine.SceneManagement;

public class PauseMenu : MonoBehaviour
{
    [Header("Panels")]
    public GameObject pauseMenuPanel;
    public GameObject optionsPanel; // Drag the EXACT SAME Options Panel prefab here

    private bool isPaused = false;

    void Update()
    {
        // Press Escape to pause/unpause
        if (Input.GetKeyDown(KeyCode.Escape))
        {
            if (isPaused)
            {
                // If we are in the options menu, pressing Escape closes the options
                if (optionsPanel.activeSelf)
                {
                    CloseOptions();
                }
                else
                {
                    ResumeGame();
                }
            }
            else
            {
                PauseGame();
            }
        }
    }

    public void PauseGame()
    {
        pauseMenuPanel.SetActive(true);
        optionsPanel.SetActive(false);

        // Freeze time
        Time.timeScale = 0f;
        isPaused = true;

        // Unlock cursor
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    public void ResumeGame()
    {
        pauseMenuPanel.SetActive(false);
        optionsPanel.SetActive(false);

        // Unfreeze time
        Time.timeScale = 1f;
        isPaused = false;

        // Lock cursor back if your game requires it
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    public void OpenOptions()
    {
        pauseMenuPanel.SetActive(false);
        optionsPanel.SetActive(true);
    }

    public void CloseOptions()
    {
        optionsPanel.SetActive(false);
        pauseMenuPanel.SetActive(true);
    }

    public void QuitToMainMenu(string mainMenuSceneName)
    {
        Time.timeScale = 1f; // Unpause before leaving
        SceneManager.LoadScene(mainMenuSceneName);
    }
}