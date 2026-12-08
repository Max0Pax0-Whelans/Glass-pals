using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;

public class GameOverUI : MonoBehaviour
{
    [Header("Panel")]
    public GameObject panel;

    [Header("Buttons")]
    public Button restartButton;
    public Button quitButton;

    [Header("Optional")]
    public AudioSource audioSource;
    public AudioClip gameOverSound;

    private GlassCarryManager glassManager;

    void Awake()
    {
        // Auto-hide panel on start
        if (panel != null) panel.SetActive(false);

        // Setup buttons safely
        if (restartButton != null)
        {
            restartButton.onClick.RemoveAllListeners();
            restartButton.onClick.AddListener(OnRestartClicked);
        }

        if (quitButton != null)
        {
            quitButton.onClick.RemoveAllListeners();
            quitButton.onClick.AddListener(OnQuitClicked);
        }
    }

    void Start()
    {
        // Find the glass manager in this scene
        glassManager = FindObjectOfType<GlassCarryManager>();

        // If we found it, tell it to call Show() when the glass breaks
        if (glassManager != null)
        {
            glassManager.OnGlassBroken += Show;
        }
        else
        {
            Debug.LogWarning("GameOverUI: No GlassCarryManager found in this scene! The panel won't appear automatically.");
        }
    }

    void OnDestroy()
    {
        // Clean up the event listener to prevent memory leaks
        if (glassManager != null)
        {
            glassManager.OnGlassBroken -= Show;
        }
    }

    public void Show()
    {
        Debug.Log("Game Over! Showing panel.");

        if (panel != null) panel.SetActive(true);

        if (audioSource != null && gameOverSound != null)
            audioSource.PlayOneShot(gameOverSound);

        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    public void Hide()
    {
        if (panel != null) panel.SetActive(false);
    }

    void OnRestartClicked()
    {
        Debug.Log("Restart Clicked");
        Time.timeScale = 1f; // Unpause
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    void OnQuitClicked()
    {
        Debug.Log("Quit Clicked");
        Application.Quit();
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#endif
    }
}