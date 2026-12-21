using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Spiral.UI
{
    /// <summary>Pause overlay: Esc toggles, resume/quit-to-menu.</summary>
    public class PauseMenu : MonoBehaviour
    {
        public GameObject panel;
        public Button resumeButton;
        public Button quitToMenuButton;
        public string menuScene = "MainMenu";

        private bool _paused;

        private void Start()
        {
            if (panel != null) panel.SetActive(false);
            resumeButton?.onClick.AddListener(() => SetPaused(false));
            quitToMenuButton?.onClick.AddListener(() =>
            {
                Time.timeScale = 1f;
                SceneManager.LoadScene(menuScene, LoadSceneMode.Single);
            });
        }

        private void Update()
        {
            if (UnityEngine.InputSystem.Keyboard.current != null &&
                UnityEngine.InputSystem.Keyboard.current.escapeKey
                    .wasPressedThisFrame)
                SetPaused(!_paused);
        }

        public void SetPaused(bool paused)
        {
            _paused = paused;
            Time.timeScale = paused ? 0f : 1f;
            if (panel != null) panel.SetActive(paused);
        }
    }
}
