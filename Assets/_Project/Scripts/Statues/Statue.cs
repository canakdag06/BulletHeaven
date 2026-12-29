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
        [SerializeField, Min(0.5f)] private float circleRevealRadius = 10f;
        [SerializeField] private Color circleIdleColor = new(0.35f, 0.85f, 1f, 1f);
        [SerializeField] private Color circleActiveColor = new(1f, 0.85f, 0.25f, 1f);

        [Header("Lantern Glow")]
        [SerializeField] private Transform lanternGlow;

        private ParticleSystem[] _circleSystems;
        private ParticleSystem.Particle[] _particleBuffer;
        private float _progress;
        private bool _playerInside;
        private bool _circleVisible = true;
        private bool _circleColorInitialized;
        private bool _circleColorInside;

        public bool IsActivated => _progress >= 1f;
        public float Progress => _progress;

        private void Awake()
        {
            if (bar == null)
                bar = GetComponentInChildren<StatueBar>(true);

            CacheCircleSystems();
            ApplyStatueCircleScale();
            SetCircleVisible(false);
            SetLanternGlowActive(false);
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

            float distanceSqr = GetPlayerDistanceSqr();
            SetCircleVisible(distanceSqr <= circleRevealRadius * circleRevealRadius);
            TryDisableCircleWhenDead();

            _playerInside = IsPlayerAlive() && distanceSqr <= activationRadius * activationRadius;
            ApplyCircleColor(_playerInside);

            float fillRate = 1f / fillDuration;

            if (_playerInside)
                _progress += fillRate * Time.deltaTime;
            else if (IsPlayerAlive())
                _progress -= fillRate * drainSpeedFactor * Time.deltaTime;

            _progress = Mathf.Clamp01(_progress);
            ApplyVisuals();

            if (IsActivated)
                CompleteActivation();
        }

        private float GetPlayerDistanceSqr()
        {
            Transform player = GameManager.Instance != null ? GameManager.Instance.PlayerTransform : null;
            if (player == null) return float.PositiveInfinity;

            Vector3 delta = player.position - transform.position;
            delta.y = 0f;
            return delta.sqrMagnitude;
        }

        private static bool IsPlayerAlive()
        {
            Transform player = GameManager.Instance != null ? GameManager.Instance.PlayerTransform : null;
            if (player == null) return false;

            PlayerHealth health = player.GetComponent<PlayerHealth>();
            return health != null && !health.IsDead;
        }

        private void ApplyVisuals()
        {
            if (bar != null)
                bar.SetProgress(_progress);
        }

        private void CompleteActivation()
        {
            SetLanternGlowActive(true);

            if (bar != null)
                bar.gameObject.SetActive(false);

            _circleVisible = false;
            if (statueCircle != null)
                statueCircle.gameObject.SetActive(false);
        }

        private void SetLanternGlowActive(bool active)
        {
            if (lanternGlow == null) return;

            lanternGlow.gameObject.SetActive(active);
            if (!active) return;

            ParticleSystem glow = lanternGlow.GetComponent<ParticleSystem>();
            if (glow != null)
                glow.Play(true);
        }

        private void ApplyStatueCircleScale()
        {
            if (statueCircle == null || statueCircleAuthoredRadius <= 0f) return;

            float scale = activationRadius / statueCircleAuthoredRadius;
            statueCircle.localScale = new Vector3(scale, scale, scale);
        }

        private void CacheCircleSystems()
        {
            if (statueCircle == null) return;
            _circleSystems = statueCircle.GetComponentsInChildren<ParticleSystem>(true);
        }

        private void ApplyCircleColor(bool inside)
        {
            if (_circleSystems == null) return;
            if (_circleColorInitialized && _circleColorInside == inside) return;

            _circleColorInitialized = true;
            _circleColorInside = inside;

            Color color = inside ? circleActiveColor : circleIdleColor;
            for (int i = 0; i < _circleSystems.Length; i++)
            {
                ParticleSystem system = _circleSystems[i];
                if (system == null) continue;

                ParticleSystem.MainModule main = system.main;
                main.startColor = color;
                TintLivingParticles(system, color);
            }
        }

        private void TintLivingParticles(ParticleSystem system, Color color)
        {
            int count = system.particleCount;
            if (count <= 0) return;

            if (_particleBuffer == null || _particleBuffer.Length < count)
                _particleBuffer = new ParticleSystem.Particle[count];

            int written = system.GetParticles(_particleBuffer);
            for (int i = 0; i < written; i++)
            {
                Color current = _particleBuffer[i].startColor;
                current.r = color.r;
                current.g = color.g;
                current.b = color.b;
                _particleBuffer[i].startColor = current;
            }

            system.SetParticles(_particleBuffer, written);
        }

        private void SetCircleVisible(bool visible)
        {
            if (statueCircle == null || _circleVisible == visible) return;

            _circleVisible = visible;

            if (visible)
            {
                statueCircle.gameObject.SetActive(true);
                PlayCircle();
            }
            else
            {
                StopCircleEmitting();
            }
        }

        private void PlayCircle()
        {
            if (_circleSystems == null) return;

            for (int i = 0; i < _circleSystems.Length; i++)
                _circleSystems[i].Play(true);
        }

        private void StopCircleEmitting()
        {
            if (_circleSystems == null) return;

            for (int i = 0; i < _circleSystems.Length; i++)
                _circleSystems[i].Stop(true, ParticleSystemStopBehavior.StopEmitting);
        }

        private void TryDisableCircleWhenDead()
        {
            if (_circleVisible || statueCircle == null || !statueCircle.gameObject.activeSelf)
                return;

            if (IsCircleAlive()) return;
            statueCircle.gameObject.SetActive(false);
        }

        private bool IsCircleAlive()
        {
            if (_circleSystems == null) return false;

            for (int i = 0; i < _circleSystems.Length; i++)
            {
                if (_circleSystems[i] != null && _circleSystems[i].IsAlive(true))
                    return true;
            }

            return false;
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = new Color(0.35f, 0.85f, 1f, 0.8f);
            Gizmos.DrawWireSphere(transform.position, activationRadius);

            Gizmos.color = new Color(1f, 0.85f, 0.25f, 0.5f);
            Gizmos.DrawWireSphere(transform.position, circleRevealRadius);
        }
    }
}
