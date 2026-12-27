using UnityEngine;
using UnityEngine.UI;

namespace BulletHeaven.Statues
{
    /// <summary>
    /// World-space activation bar above a statue. Faces the camera.
    /// Drive fill with <see cref="SetProgress"/>; activation logic stays outside this class.
    /// </summary>
    public class StatueBar : MonoBehaviour
    {
        [SerializeField] private Image fill;
        [SerializeField, Range(0f, 1f)] private float progress;
        [SerializeField, Min(0.01f)] private float fadeDuration = 0.5f;

        private Transform _cameraTransform;
        private CanvasGroup _canvasGroup;
        private float _targetAlpha;

        public float Progress => progress;

        private void Awake()
        {
            _canvasGroup = GetComponent<CanvasGroup>();
            if (_canvasGroup == null)
                _canvasGroup = gameObject.AddComponent<CanvasGroup>();

            _canvasGroup.blocksRaycasts = false;
            _canvasGroup.interactable = false;

            SetProgress(progress);
            _canvasGroup.alpha = _targetAlpha;
        }

        private void Start()
        {
            Camera cam = Camera.main;
            if (cam != null)
                _cameraTransform = cam.transform;
        }

        private void Update()
        {
            if (_canvasGroup == null) return;
            _canvasGroup.alpha = Mathf.MoveTowards(_canvasGroup.alpha, _targetAlpha, Time.deltaTime / fadeDuration);
        }

        private void LateUpdate()
        {
            if (_cameraTransform == null) return;
            transform.rotation = _cameraTransform.rotation;
        }

        /// <summary>Sets fill from 0 (empty) to 1 (full).</summary>
        public void SetProgress(float value)
        {
            progress = Mathf.Clamp01(value);
            if (fill != null)
                fill.fillAmount = progress;

            _targetAlpha = progress > 0f ? 1f : 0f;
        }
    }
}
