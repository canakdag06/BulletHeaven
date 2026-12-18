using System;
using UnityEngine;
using UnityEngine.AI;
using BulletHeaven.Core;
using BulletHeaven.Collectibles;
using System.Collections;

namespace BulletHeaven.Enemy
{
    [RequireComponent(typeof(NavMeshAgent))]
    public class Enemy : PoolableBehaviour, IDamageable
    {
        public override EPoolType PoolType => EPoolType.Enemy;

        [Header("Navigation")]
        [SerializeField] private float destinationUpdateInterval = 0.4f;

        [Header("Push-Out")]
        [Tooltip("Extra gap kept between the player and the agent. Above ~0.02 the enemy can no longer touch the player, which stops contact damage.")]
        [SerializeField, Min(0f)] private float pushOutPadding = 0f;

        [Header("Visuals")]
        [SerializeField] private Transform    model;
        [SerializeField] private AnimatedMesh animatedMesh;
        [SerializeField] private MeshRenderer meshRenderer;

        [Header("Hit Flash")]
        [SerializeField] private Color flashColor    = Color.white;
        [SerializeField] private float flashDuration = 0.25f;
        [Tooltip("How long the flash takes to fade back out after the hold. 0 = instant.")]
        [SerializeField, Min(0f)] private float flashFadeDuration = 0.1f;
        private MaterialPropertyBlock _propBlock;
        private Coroutine             _flashRoutine;
        private static readonly int FlashColorId  = Shader.PropertyToID("_FlashColor");
        private static readonly int FlashAmountId = Shader.PropertyToID("_FlashAmount");

        public NavMeshAgent      Agent           { get; private set; }
        public Collider          HitCollider     { get; private set; }
        public AnimatedMesh      AnimatedMesh    => animatedMesh;
        public Transform         PlayerTransform { get; private set; }
        public EnemyDefinitionSO Definition      { get; private set; }

        public float  DestinationUpdateInterval => destinationUpdateInterval;
        public int    Damage                    => Definition.Damage;
        public float  AttackInterval            => Definition.AttackInterval;

        public bool IsDead => _currentState is EnemyDeadState;

        internal int  RegistryIndex     { get; set; } = -1;
        internal bool IsRegisteredAlive { get; set; }

        private IEnemyState _currentState;
        private float       _currentHealth;
        private Material[]  _defaultMaterials;
        private BoxCollider _boxCollider;
        private float       _playerRadius = 0.5f;

        // ── Lifecycle ─────────────────────────────────────────────────────────

        protected override void Awake()
        {
            base.Awake();
            Agent       = GetComponent<NavMeshAgent>();
            HitCollider  = GetComponent<Collider>();
            _boxCollider = HitCollider as BoxCollider;

            if (animatedMesh == null) animatedMesh = GetComponentInChildren<AnimatedMesh>();
            if (meshRenderer == null) meshRenderer = GetComponentInChildren<MeshRenderer>();
            if (model == null && animatedMesh != null) model = animatedMesh.transform;

            _defaultMaterials = meshRenderer != null ? meshRenderer.sharedMaterials : null;
            _propBlock = new MaterialPropertyBlock();
        }

        private void Update()
        {
            _currentState?.Tick();
        }

        // Runs after the agent has written its position for this frame.
        private void LateUpdate()
        {
            PushOutOfPlayer();
        }

        // ── Pool Callbacks ────────────────────────────────────────────────────

        public override void OnGet()
        {
            base.OnGet();
            CachePlayer();
            EnemyRegistry.Register(this);
        }

        public override void OnRelease()
        {
            if(_flashRoutine != null)
            {
                StopCoroutine(_flashRoutine);
                _flashRoutine = null;
            }
            ClearHitFlash();

            base.OnRelease();
            EnemyRegistry.Unregister(this);

            _currentState?.Exit();
            _currentState = null;

            StopAgent();
        }

        // ── State Machine ─────────────────────────────────────────────────────

        public void ChangeState(IEnemyState newState)
        {
            _currentState?.Exit();
            _currentState = newState;
            _currentState?.Enter();
        }

        // ── Freeze ────────────────────────────────────────────────────────────

        /// <summary>Stops movement and state ticks when the player dies.</summary>
        public void Freeze()
        {
            if (_currentState is EnemyDeadState) return;

            _currentState?.Exit();
            _currentState = null;

            StopAgent();
        }

        /// <summary>Stops and disables the agent. Safe to call when the agent is off the NavMesh.</summary>
        public void StopAgent()
        {
            if (!Agent.enabled) return;

            if (Agent.isOnNavMesh)
                Agent.isStopped = true;

            Agent.enabled = false;
        }

        // ── Configuration ─────────────────────────────────────────────────────

        /// <summary>
        /// Applies the definition's stats and visuals, then starts chasing.
        /// Must be called after the enemy is taken from the pool and positioned.
        /// </summary>
        public void Initialize(EnemyDefinitionSO definition)
        {
            Definition = definition;

            _currentHealth = Mathf.Max(1, Mathf.RoundToInt(definition.MaxHealth));
            Agent.speed    = definition.MoveSpeed;

            ApplyBody(definition);
            ApplyVisuals(definition);
            ChangeState(new EnemyChaseState(this));
        }

        // ── IDamageable ───────────────────────────────────────────────────────

        public void TakeDamage(float amount)
        {
            if (_currentState is EnemyDeadState) return;

            _currentHealth -= amount;
            SpawnHitEffect();
            SpawnDamageText(amount);
            PlayHitFlash();

            if (_currentHealth <= 0)
                Die();
        }

        // ── Unity Messages ────────────────────────────────────────────────────

        private void OnTriggerStay(Collider other)
        {
            if (!other.CompareTag("Player")) return;
            (_currentState as EnemyChaseState)?.OnHitPlayer(other.gameObject);
        }

        // ── Private ───────────────────────────────────────────────────────────

        private void Die()
        {
            GameManager.Instance?.OnEnemyDefeated();
            EnemyRegistry.MarkDead(this);
            Vector3 origin = transform.position;

            if (Definition != null && Definition.TryRollBoost(out BoostKind kind))
            {
                Vector3 side = RandomDropSide(0.6f);
                DropExperience(origin - side);
                DropBoost(origin + side, kind);
            }
            else
            {
                DropExperience(origin);
            }

            ChangeState(new EnemyDeadState(this));
        }

        private void DropExperience(Vector3 position)
        {
            if (Definition == null) return;

            if (PoolManager.Instance.Get(EPoolType.ExpGem) is ExpGem gem)
                gem.Initialize(position, Definition.RollExpTier());
        }

        private void DropBoost(Vector3 position, BoostKind kind)
        {
            if (PoolManager.Instance.Get(EPoolType.BoostPickup) is BoostPickup pickup)
                pickup.Initialize(position, kind);
        }

        private static Vector3 RandomDropSide(float distance)
        {
            Vector2 scatter = UnityEngine.Random.insideUnitCircle;
            if (scatter.sqrMagnitude < 0.0001f)
                scatter = Vector2.right;

            scatter.Normalize();
            return new Vector3(scatter.x, 0f, scatter.y) * distance;
        }

        private void ApplyBody(EnemyDefinitionSO definition)
        {
            if (_boxCollider != null)
            {
                _boxCollider.size   = definition.ColliderSize;
                _boxCollider.center = definition.ColliderCenter;
            }

            Agent.radius = definition.AgentRadius;
        }

        private void ApplyVisuals(EnemyDefinitionSO definition)
        {
            if (model != null)
            {
                model.localScale    = definition.ModelScale;
                model.localRotation = Quaternion.Euler(definition.ModelRotation);
            }

            if (meshRenderer != null)
            {
                Material[] materials = definition.Materials;
                meshRenderer.sharedMaterials = materials != null && materials.Length > 0
                    ? materials
                    : _defaultMaterials;
            }

            animatedMesh?.SetAnimationSet(definition.AnimationSet);
        }

        private void SpawnDamageText(float amount)
        {
            if (amount <= 0f) return;
            if (PoolManager.Instance.Get(EPoolType.DamageText) is not DamageText text) return;

            float height = HitCollider != null ? HitCollider.bounds.extents.y : 1f;
            text.Show(transform.position + Vector3.up * (height + 0.15f), amount);
        }

        private void SpawnHitEffect()
        {
            HitEffect effect = PoolManager.Instance.Get(EPoolType.HitEffect) as HitEffect;
            if (effect == null || PlayerTransform == null) return;

            Vector3 direction = (PlayerTransform.position - transform.position).normalized;
            effect.Play(transform.position + Vector3.up, direction);
        }

        private void PlayHitFlash()
        {
            if(meshRenderer == null) return;

            if(_flashRoutine != null)
            {
                StopCoroutine(_flashRoutine);
            }
            _flashRoutine = StartCoroutine(HitFlashRoutine());
        }

        private IEnumerator HitFlashRoutine()
        {
            // Snap to a full-strength flash: the shader fully overrides the texture at amount 1.
            SetFlash(flashColor, 1f);

            if (flashDuration > 0f)
                yield return new WaitForSeconds(flashDuration);

            // Smoothly fade the flash back out so the enemy pops rather than blinks.
            if (flashFadeDuration > 0f)
            {
                float t = 0f;
                while (t < flashFadeDuration)
                {
                    t += Time.deltaTime;
                    SetFlash(flashColor, 1f - (t / flashFadeDuration));
                    yield return null;
                }
            }

            ClearHitFlash();
            _flashRoutine = null;
        }

        private void SetFlash(Color color, float amount)
        {
            meshRenderer.GetPropertyBlock(_propBlock);
            _propBlock.SetColor(FlashColorId, color);
            _propBlock.SetFloat(FlashAmountId, Mathf.Clamp01(amount));
            meshRenderer.SetPropertyBlock(_propBlock);
        }

        private void ClearHitFlash()
        {
            if(meshRenderer == null) return;
            meshRenderer.SetPropertyBlock(null);
        }

        /// <summary>
        /// Displaces the agent out of the player's body so the player can walk through a crowd.
        /// Uses <see cref="NavMeshAgent.Move"/> so the agent stays on the NavMesh and keeps its path.
        /// </summary>
        private void PushOutOfPlayer()
        {
            if (PlayerTransform == null || !Agent.enabled || !Agent.isOnNavMesh) return;

            Vector3 offset = transform.position - PlayerTransform.position;
            offset.y = 0f;

            float minDistance = _playerRadius + Agent.radius + pushOutPadding;
            float distance    = offset.magnitude;

            if (distance >= minDistance) return;

            Vector3 direction = distance > 0.001f
                ? offset / distance
                : PlayerTransform.forward; // exactly overlapping — any direction will do

            Agent.Move(direction * (minDistance - distance));
        }

        private void CachePlayer()
        {
            PlayerTransform = GameManager.Instance?.PlayerTransform;
            if (PlayerTransform == null)
            {
                Debug.LogWarning("[Enemy] PlayerTransform not registered in GameManager.");
                return;
            }

            if (PlayerTransform.TryGetComponent(out CapsuleCollider playerCapsule))
                _playerRadius = playerCapsule.radius;
        }
    }
}
