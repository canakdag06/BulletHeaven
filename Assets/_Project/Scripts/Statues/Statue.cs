using UnityEngine;
using BulletHeaven.Core;

namespace BulletHeaven.Statues
{
    /// <summary>
    /// Fills while the player stands in the activation circle.
    /// Outside the circle the bar drains at half the fill speed.
    /// </summary>
    public class Statue : MonoBehaviour
    {
        [SerializeField, Min(0.5f)] private float activationRadius = 7f;
        [SerializeField, Min(0.1f)] private float fillDuration = 20f;
        [SerializeField, Range(0.05f, 1f)] private float drainSpeedFactor = 0.5f;
        [SerializeField] private StatueBar bar;

        [Header("Statue Circle")]
        [SerializeField] private Transform statueCircle;
        [Tooltip("Radius of Statue Circle when its local scale is 1. Current prefab matches activationRadius 7 at scale 1.")]
        [SerializeField, Min(0.01f)] private float statueCircleAuthoredRadius = 7f;

        [Header("Ring")]
        [SerializeField] private Color ringIdleColor = new(0.35f, 0.85f, 1f, 0.9f);
        [SerializeField] private Color ringActiveColor = new(1f, 0.85f, 0.25f, 0.95f);
        [SerializeField] private Color ringDoneColor = new(0.35f, 1f, 0.45f, 0.95f);
        [SerializeField, Min(0.02f)] private float ringWidth = 0.12f;
        [SerializeField, Min(8)] private int ringSegments = 48;

        private LineRenderer _ring;
        private float _progress;
        private bool _playerInside;

        public bool IsActivated => _progress >= 1f;
        public float Progress => _progress;

        private void Awake()
        {
            if (bar == null)
                bar = GetComponentInChildren<StatueBar>(true);

            ApplyStatueCircleScale();
            CreateRing();
            ApplyVisuals();
        }

        private void OnValidate()
        {
            ApplyStatueCircleScale();
        }

        private void OnEnable()
        {
            StatueRegistry.Register(this);
        }

        private void OnDisable()
        {
            StatueRegistry.Unregister(this);
        }

        private void Update()
        {
            if (IsActivated) return;

            _playerInside = IsPlayerInside();
            float fillRate = 1f / fillDuration;

            if (_playerInside)
                _progress += fillRate * Time.deltaTime;
            else
                _progress -= fillRate * drainSpeedFactor * Time.deltaTime;

            _progress = Mathf.Clamp01(_progress);
            ApplyVisuals();
        }

        private bool IsPlayerInside()
        {
            Transform player = GameManager.Instance != null ? GameManager.Instance.PlayerTransform : null;
            if (player == null) return false;

            Vector3 delta = player.position - transform.position;
            delta.y = 0f;
            return delta.sqrMagnitude <= activationRadius * activationRadius;
        }

        private void ApplyVisuals()
        {
            if (bar != null)
                bar.SetProgress(_progress);

            if (_ring == null) return;

            Color color = IsActivated ? ringDoneColor : (_playerInside ? ringActiveColor : ringIdleColor);
            _ring.startColor = color;
            _ring.endColor = color;
        }

        private void ApplyStatueCircleScale()
        {
            if (statueCircle == null || statueCircleAuthoredRadius <= 0f) return;

            float scale = activationRadius / statueCircleAuthoredRadius;
            statueCircle.localScale = new Vector3(scale, scale, scale);
        }

        private void CreateRing()
        {
            var ringObject = new GameObject("ActivationRing");
            ringObject.transform.SetParent(transform, false);
            ringObject.transform.localPosition = new Vector3(0f, 0.05f, 0f);

            _ring = ringObject.AddComponent<LineRenderer>();
            _ring.loop = true;
            _ring.useWorldSpace = false;
            _ring.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            _ring.receiveShadows = false;
            _ring.widthMultiplier = ringWidth;
            _ring.positionCount = ringSegments;
            _ring.material = CreateRingMaterial();

            for (int i = 0; i < ringSegments; i++)
            {
                float angle = (i / (float)ringSegments) * Mathf.PI * 2f;
                _ring.SetPosition(i, new Vector3(Mathf.Cos(angle) * activationRadius, 0f, Mathf.Sin(angle) * activationRadius));
            }
        }

        private static Material CreateRingMaterial()
        {
            Shader shader = Shader.Find("Sprites/Default");
            if (shader == null)
                shader = Shader.Find("Universal Render Pipeline/Unlit");

            return new Material(shader);
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = new Color(0.35f, 0.85f, 1f, 0.8f);
            Gizmos.DrawWireSphere(transform.position, activationRadius);
        }
    }
}
