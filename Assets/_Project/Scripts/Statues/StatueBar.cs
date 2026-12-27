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

        private Transform _cameraTransform;

        public float Progress => progress;

        private void Awake()
        {
            SetProgress(progress);
        }

        private void Start()
        {
            Camera cam = Camera.main;
            if (cam != null)
                _cameraTransform = cam.transform;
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
        }
    }
}
