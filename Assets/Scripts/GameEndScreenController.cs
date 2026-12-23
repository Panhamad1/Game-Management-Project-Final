using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>Shows the terminal victory or defeat overlay for the active gameplay scene.</summary>
public class GameEndScreenController : MonoBehaviour
{
    [SerializeField] private GameObject victoryRoot;
    [SerializeField] private GameObject defeatRoot;
    [SerializeField] private string mainMenuSceneName = "MainMenu";
    [Tooltip("Optional player/input behaviours to disable until the gameplay scene is restarted.")]
    [SerializeField] private Behaviour[] gameplayBehavioursToDisable;

    private string gameplaySceneName;
    private bool hasEnded;
    public bool HasEnded => hasEnded;

    private void Awake()
    {
        gameplaySceneName = SceneManager.GetActiveScene().name;
        if (victoryRoot != null) victoryRoot.SetActive(false);
        if (defeatRoot != null) defeatRoot.SetActive(false);
        WireButtons(victoryRoot);
        WireButtons(defeatRoot);
    }

    /// <summary>Call after the final wave is complete and the Arena Champion is defeated.</summary>
    [ContextMenu("Testing/Show Victory (Play Mode)")]
    public void ShowVictory() => ShowEndScreen(victory: true);

    /// <summary>Call when the player's health reaches zero.</summary>
    [ContextMenu("Testing/Show Defeat (Play Mode)")]
    public void ShowDefeat() => ShowEndScreen(victory: false);

    private void ShowEndScreen(bool victory)
    {
        if (hasEnded) return;
        hasEnded = true;
        PauseMenuController pauseMenu = FindFirstObjectByType<PauseMenuController>();
        if (pauseMenu != null) pauseMenu.CloseForGameEnd();
        Time.timeScale = 0f;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        if (gameplayBehavioursToDisable != null)
        {
            foreach (Behaviour behaviour in gameplayBehavioursToDisable)
                if (behaviour != null && behaviour != this) behaviour.enabled = false;
        }

        if (victoryRoot != null) victoryRoot.SetActive(victory);
        if (defeatRoot != null) defeatRoot.SetActive(!victory);

        // Raise the result UI above any pause-menu canvas that may still be active.
        GameObject activeRoot = victory ? victoryRoot : defeatRoot;
        Canvas overlayCanvas = activeRoot != null ? activeRoot.GetComponentInParent<Canvas>() : null;
        if (overlayCanvas != null)
        {
            overlayCanvas.overrideSorting = true;
            overlayCanvas.sortingOrder = 500;
        }
    }

    private void WireButtons(GameObject root)
    {
        if (root == null) return;
        foreach (Button button in root.GetComponentsInChildren<Button>(true))
        {
            string buttonName = button.gameObject.name.ToUpperInvariant();
            if (buttonName.Contains("PLAY AGAIN") || buttonName.Contains("RETRY"))
                button.onClick.AddListener(RestartGameplay);
            else if (buttonName.Contains("MAIN MENU"))
                button.onClick.AddListener(ReturnToMainMenu);
            else if (buttonName.Contains("QUIT"))
                button.onClick.AddListener(QuitGame);
        }
    }

    public void RestartGameplay()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(gameplaySceneName);
    }

    public void ReturnToMainMenu()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(mainMenuSceneName);
    }

    public void QuitGame()
    {
        Time.timeScale = 1f;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        SceneManager.LoadScene(mainMenuSceneName);
    }
}
