    using UnityEngine;
    using UnityEngine.EventSystems;
    using UnityEngine.SceneManagement;
    using UnityEngine.UI;
    using UnityEngine.InputSystem;

    /// <summary>Controls the pause overlay in the gameplay scene.</summary>
    public class PauseMenuController : MonoBehaviour
    {
        [SerializeField] private GameObject pauseMenuRoot;
        [SerializeField] private string mainMenuSceneName = "MainMenu";
        private bool isPaused;
        private GameEndScreenController gameEndScreen;
        private CursorLockMode cursorLockBeforePause;
        private bool cursorVisibleBeforePause;

        private void Start()
        {
            WirePauseMenuButtons();
            gameEndScreen = FindFirstObjectByType<GameEndScreenController>();
            if (pauseMenuRoot != null) pauseMenuRoot.SetActive(false);
            Time.timeScale = 1f;
        }

        private void WirePauseMenuButtons()
        {
            if (pauseMenuRoot == null) return;

            // Unity scene-created buttons may have no persistent OnClick entries.
            // Bind by their GameObject names so the menu works after a scene reload.
            foreach (Button button in pauseMenuRoot.GetComponentsInChildren<Button>(true))
            {
                string buttonName = button.gameObject.name.ToUpperInvariant();
                if (buttonName.Contains("RESUME")) button.onClick.AddListener(Resume);
                else if (buttonName.Contains("SETTINGS")) button.onClick.AddListener(OpenSettings);
                else if (buttonName.Contains("MAIN MENU")) button.onClick.AddListener(ReturnToMainMenu);
                else if (buttonName.Contains("QUIT")) button.onClick.AddListener(QuitGame);
            }
        }

        private void Update()
        {
            if (gameEndScreen != null && gameEndScreen.HasEnded) return;
            if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
            {
                if (isPaused) Resume(); else Pause();
            }
        }

        public void Pause()
        {
            if (isPaused) return;
            isPaused = true;
            cursorLockBeforePause = Cursor.lockState;
            cursorVisibleBeforePause = Cursor.visible;
            Time.timeScale = 0f;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            if (pauseMenuRoot != null) pauseMenuRoot.SetActive(true);
        }

        public void Resume()
        {
            if (!isPaused) return;
            isPaused = false;
            Time.timeScale = 1f;
            if (pauseMenuRoot != null) pauseMenuRoot.SetActive(false);
            Cursor.lockState = cursorLockBeforePause;
            Cursor.visible = cursorVisibleBeforePause;
        }

        /// <summary>Closes the pause overlay when a terminal game result is shown.</summary>
        public void CloseForGameEnd()
        {
            isPaused = false;
            if (pauseMenuRoot != null) pauseMenuRoot.SetActive(false);
        }

        public void OpenSettings() => Debug.Log("Settings placeholder: connect a settings panel here.");

        public void ReturnToMainMenu()
        {
            Time.timeScale = 1f;
            isPaused = false;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            SceneManager.LoadScene(mainMenuSceneName);
        }

        // QUIT button -> now goes back to main menu instead of quitting
        public void QuitGame()
        {
            Time.timeScale = 1f;
            isPaused = false;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            SceneManager.LoadScene(mainMenuSceneName);
        }
}
