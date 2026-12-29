using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using BulletHeaven.Core;
using BulletHeaven.Core.Save;

namespace BulletHeaven.UI
{
    /// <summary>
    /// Menu shell for the main menu scene. Play continues the saved level.
    /// The level list lives in the scene and stays inactive until Levels is pressed.
    /// </summary>
    public class MainMenuController : MonoBehaviour
    {
        [SerializeField] private string gameSceneName = "GameScene";
        [SerializeField] private Button playButton;
        [SerializeField] private Button levelsButton;
        [SerializeField] private Button quitButton;
        [SerializeField] private LevelConfigSO levelConfig;

        [Header("Level Select")]
        [SerializeField] private GameObject levelSelect;
        [SerializeField] private Button level1Button;
        [SerializeField] private Button level2Button;
        [SerializeField] private Button level3Button;
        [SerializeField] private Button backButton;

        private ISaveService _saveService;

        private void Awake()
        {
            Application.targetFrameRate = 60;

            _saveService = new JsonSaveService();
            levelSelect.SetActive(false);

            playButton.onClick.AddListener(Play);
            levelsButton.onClick.AddListener(ShowLevels);
            quitButton.onClick.AddListener(Quit);
            backButton.onClick.AddListener(ShowMain);

            GameSaveData data = _saveService.Load();
            int unlocked = Mathf.Max(1, data.UnlockedLevelIndex);
            int count = LevelCount();
            BindLevelButton(level1Button, 1, count, unlocked);
            BindLevelButton(level2Button, 2, count, unlocked);
            BindLevelButton(level3Button, 3, count, unlocked);
        }

        private void OnDestroy()
        {
            if (playButton != null)
                playButton.onClick.RemoveListener(Play);

            if (levelsButton != null)
                levelsButton.onClick.RemoveListener(ShowLevels);

            if (quitButton != null)
                quitButton.onClick.RemoveListener(Quit);

            if (backButton != null)
                backButton.onClick.RemoveListener(ShowMain);

            ClearLevelButton(level1Button);
            ClearLevelButton(level2Button);
            ClearLevelButton(level3Button);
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

        private void ShowLevels()
        {
            SetMainButtonsVisible(false);
            levelSelect.SetActive(true);
        }

        private void ShowMain()
        {
            levelSelect.SetActive(false);
            SetMainButtonsVisible(true);
        }

        private void StartLevel(int levelIndex)
        {
            GameSaveData data = _saveService.Load();
            data.CurrentLevelIndex = Mathf.Clamp(levelIndex, 1, LevelCount());
            _saveService.Save(data);
            SceneManager.LoadScene(gameSceneName);
        }

        private void SetMainButtonsVisible(bool visible)
        {
            playButton.gameObject.SetActive(visible);
            levelsButton.gameObject.SetActive(visible);
            quitButton.gameObject.SetActive(visible);
        }

        private void BindLevelButton(Button button, int levelIndex, int count, int unlocked)
        {
            bool exists = levelIndex <= count;
            button.gameObject.SetActive(exists);
            if (!exists)
                return;

            button.interactable = levelIndex <= unlocked;
            button.onClick.AddListener(() => StartLevel(levelIndex));
        }

        private static void ClearLevelButton(Button button)
        {
            if (button != null)
                button.onClick.RemoveAllListeners();
        }

        private int LevelCount()
        {
            if (levelConfig != null && levelConfig.levels != null && levelConfig.levels.Count > 0)
                return Mathf.Min(levelConfig.levels.Count, GameManager.MaxLevel);

            return GameManager.MaxLevel;
        }
    }
}
