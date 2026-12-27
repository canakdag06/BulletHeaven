using TMPro;
using UnityEngine;
using BulletHeaven.Core;

namespace BulletHeaven.UI
{
    public class TimerDisplay : MonoBehaviour
    {
        [SerializeField] private TextMeshProUGUI timerText;

        private void Start()
        {
            GameManager.Instance.OnTimerSecondChanged += UpdateTimerDisplay;
            GameManager.Instance.OnRoundReset         += OnRoundReset;
            UpdateTimerDisplay(Mathf.FloorToInt(GameManager.Instance.RoundTimer));
        }

        private void OnDestroy()
        {
            if (GameManager.Instance != null)
            {
                GameManager.Instance.OnTimerSecondChanged -= UpdateTimerDisplay;
                GameManager.Instance.OnRoundReset         -= OnRoundReset;
            }
        }

        private void OnRoundReset()
        {
            UpdateTimerDisplay(Mathf.FloorToInt(GameManager.Instance.RoundTimer));
        }

        private void UpdateTimerDisplay(int seconds)
        {
            int m = seconds / 60;
            int s = seconds % 60;
            timerText.text = $"{m:D2}:{s:D2}";
        }
    }
}
