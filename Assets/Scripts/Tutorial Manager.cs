using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;

public class TutorialManager : MonoBehaviour
{
    [Header("Pages")]
    [Tooltip("Drag your Tutorial Panels here in the order you want them to appear.")]
    public GameObject[] tutorialPages;

    [Header("UI Elements")]
    public Button nextButton;
    public Button skipButton;
    public Button startGameButton;
    public Text nextButtonText; // Optional: changes to "Start Game" on the last page

    [Header("Settings")]
    [Tooltip("The name of the scene to load when the tutorial is finished or skipped (e.g., 'Level1').")]
    public string firstLevelName = "Level1";

    private int currentPageIndex = 0;

    void Start()
    {
        // Ensure buttons are hooked up
        if (nextButton != null) nextButton.onClick.AddListener(NextPage);
        if (skipButton != null) skipButton.onClick.AddListener(SkipTutorial);
        if (startGameButton != null) startGameButton.onClick.AddListener(StartGame);

        // Show the first page
        ShowPage(0);
    }

    void ShowPage(int index)
    {
        // Turn off all pages
        for (int i = 0; i < tutorialPages.Length; i++)
        {
            tutorialPages[i].SetActive(i == index);
        }

        // Update button text on the last page
        if (nextButtonText != null)
        {
            if (index == tutorialPages.Length - 1)
                nextButtonText.text = "Start Game";
            else
                nextButtonText.text = "Next";
        }

        // Hide next button on last page and show Start button if you are using separate buttons
        if (startGameButton != null)
        {
            startGameButton.gameObject.SetActive(index == tutorialPages.Length - 1);
            nextButton.gameObject.SetActive(index < tutorialPages.Length - 1);
        }
    }

    public void NextPage()
    {
        currentPageIndex++;

        if (currentPageIndex < tutorialPages.Length)
        {
            ShowPage(currentPageIndex);
        }
        else
        {
            StartGame();
        }
    }

    public void SkipTutorial()
    {
        StartGame();
    }

    private void StartGame()
    {
        // Unlock cursor if it was locked, then load Level 1
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        SceneManager.LoadScene(firstLevelName);
    }
}