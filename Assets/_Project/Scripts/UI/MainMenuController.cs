using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace BulletHeaven.UI
{
    /// <summary>
    /// Menu shell for the main menu scene. Play loads the game scene.
    /// </summary>
    public class MainMenuController : MonoBehaviour
    {
        [SerializeField] private string gameSceneName = "GameScene";
        [SerializeField] private Button playButton;
        [SerializeField] private Button quitButton;

        private void Awake()
        {
            playButton.onClick.AddListener(Play);
            quitButton.onClick.AddListener(Quit);
        }

        private void OnDestroy()
        {
            playButton.onClick.RemoveListener(Play);
            quitButton.onClick.RemoveListener(Quit);
        }

        private void Play()
        {
            SceneManager.LoadScene(gameSceneName);
        }

        private void Quit()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
    }
}
