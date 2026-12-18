using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using BulletHeaven.Core;
using BulletHeaven.Core.Save;

namespace BulletHeaven.UI
{
    /// <summary>
    /// Menu shell for the main menu scene. Play continues the saved level.
    /// Levels lists every configured level and starts the one that is picked.
    /// </summary>
    public class MainMenuController : MonoBehaviour
    {
        [SerializeField] private string gameSceneName = "GameScene";
        [SerializeField] private Button playButton;
        [SerializeField] private Button levelsButton;
        [SerializeField] private Button quitButton;
        [SerializeField] private LevelConfigSO levelConfig;

        private ISaveService _saveService;
        private GameObject _levelSelectRoot;

        private void Awake()
        {
            _saveService = new JsonSaveService();

            playButton.onClick.AddListener(Play);
            levelsButton.onClick.AddListener(ShowLevels);
            quitButton.onClick.AddListener(Quit);
            BuildLevelSelect();
        }

        private void OnDestroy()
        {
            if (playButton != null)
                playButton.onClick.RemoveListener(Play);

            if (levelsButton != null)
                levelsButton.onClick.RemoveListener(ShowLevels);

            if (quitButton != null)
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

        private void ShowLevels()
        {
            SetMainButtonsVisible(false);
            _levelSelectRoot.SetActive(true);
        }

        private void ShowMain()
        {
            _levelSelectRoot.SetActive(false);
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

        private void BuildLevelSelect()
        {
            _levelSelectRoot = new GameObject("Level Select", typeof(RectTransform));
            _levelSelectRoot.transform.SetParent(transform, false);

            RectTransform root = _levelSelectRoot.GetComponent<RectTransform>();
            root.anchorMin = Vector2.zero;
            root.anchorMax = Vector2.one;
            root.offsetMin = Vector2.zero;
            root.offsetMax = Vector2.zero;

            RectTransform playRect = playButton.GetComponent<RectTransform>();
            RectTransform levelsRect = levelsButton.GetComponent<RectTransform>();
            float stride = playRect.anchoredPosition.y - levelsRect.anchoredPosition.y;
            if (Mathf.Abs(stride) < 1f)
                stride = playRect.sizeDelta.y + 60f;

            GameSaveData data = _saveService.Load();
            int unlocked = Mathf.Max(1, data.UnlockedLevelIndex);
            int count = LevelCount();
            float y = playRect.anchoredPosition.y + stride;

            for (int i = 0; i < count; i++)
            {
                int levelIndex = i + 1;
                CreateChoice(playButton, root, $"LEVEL {levelIndex}", y, levelIndex <= unlocked, () => StartLevel(levelIndex));
                y -= stride;
            }

            CreateChoice(quitButton, root, "BACK", y, true, ShowMain);
            _levelSelectRoot.SetActive(false);
        }

        private int LevelCount()
        {
            if (levelConfig != null && levelConfig.levels != null && levelConfig.levels.Count > 0)
                return Mathf.Min(levelConfig.levels.Count, GameManager.MaxLevel);

            return GameManager.MaxLevel;
        }

        private static void CreateChoice(Button template, RectTransform parent, string label, float y, bool interactable, UnityAction onClick)
        {
            Button button = Instantiate(template, parent);
            button.gameObject.SetActive(true);
            button.name = label;

            RectTransform source = template.GetComponent<RectTransform>();
            RectTransform rect = button.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = source.sizeDelta;
            rect.anchoredPosition = new Vector2(source.anchoredPosition.x, y);

            Navigation navigation = button.navigation;
            navigation.mode = Navigation.Mode.Automatic;
            button.navigation = navigation;

            button.onClick.RemoveAllListeners();
            button.interactable = interactable;
            if (interactable)
                button.onClick.AddListener(onClick);

            TextMeshProUGUI text = button.GetComponentInChildren<TextMeshProUGUI>();
            if (text != null)
                text.text = label;
        }
    }
}
