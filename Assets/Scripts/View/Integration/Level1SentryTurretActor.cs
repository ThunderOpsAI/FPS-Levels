using UnityEngine;
using VanguardBreach.View.Art;

namespace VanguardBreach.View.Integration
{
    /// <summary>
    /// Interactive Level 1 sentry turret actor:
    /// - Damageable hitbox (raycast/projectile friendly)
    /// - Yaw-tracking turret head within 28m range
    /// - Red LineRenderer targeting laser telegraph
    /// - Periodic burst damage via ArenaMatchRuntime.ApplyLocalDamage
    /// - Spark + smoke disabled state when Health <= 0
    /// </summary>
    public sealed class Level1SentryTurretActor : MonoBehaviour
    {
        public const float DefaultMaxHealth = 120f;
        public const float DefaultDetectionRange = 28f;
        public const float DefaultBurstInterval = 1.6f;
        public const float DefaultBurstDamage = 11f;

        [SerializeField] private float maxHealth = DefaultMaxHealth;
        [SerializeField] private float detectionRange = DefaultDetectionRange;
        [SerializeField] private float burstInterval = DefaultBurstInterval;
        [SerializeField] private float burstDamage = DefaultBurstDamage;

        private float _health;
        private float _nextBurstTime;
        private bool _isDestroyed;
        private LineRenderer _laserLine;
        private Renderer _beaconRenderer;
        private Material _beaconMat;
        private GameObject _disabledVfxRoot;
        private Transform _targetOverride;
        private ArenaMatchRuntime _matchRuntime;

        public float Health => _health;
        public float MaxHealth => maxHealth;
        public bool IsDestroyed => _isDestroyed;
        public float DetectionRange => detectionRange;
        public bool HasLaserTelegraph => _laserLine != null;

        public void Initialize(float initialHealth = DefaultMaxHealth)
        {
            maxHealth = Mathf.Max(1f, initialHealth);
            _health = maxHealth;
            _isDestroyed = false;
            _nextBurstTime = Time.time + burstInterval;

            // Ensure collidable hitbox for player shots
            BoxCollider col = GetComponent<BoxCollider>();
            if (col == null)
            {
                col = gameObject.AddComponent<BoxCollider>();
            }
            col.enabled = true;
            col.center = new Vector3(0f, 0.75f, 0f);
            col.size = new Vector3(1.1f, 1.5f, 1.1f);

            // Disable child colliders so raycasts hit root cleanly once
            Collider[] childCols = GetComponentsInChildren<Collider>(true);
            for (int i = 0; i < childCols.Length; i++)
            {
                if (childCols[i] != col)
                {
                    childCols[i].enabled = false;
                }
            }

            if (_laserLine == null)
            {
                _laserLine = gameObject.AddComponent<LineRenderer>();
                _laserLine.positionCount = 2;
                _laserLine.startWidth = 0.035f;
                _laserLine.endWidth = 0.02f;
                _laserLine.useWorldSpace = true;
                _laserLine.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                _laserLine.receiveShadows = false;

                var laserMat = new Material(TacticalShaderIds.FindUrpUnlitShader()) { name = "SentryLaserMat" };
                Color red = new Color(1f, 0.16f, 0.14f, 0.9f);
                laserMat.color = red;
                if (laserMat.HasProperty(TacticalShaderIds.BaseColor))
                {
                    laserMat.SetColor(TacticalShaderIds.BaseColor, red);
                }
                _laserLine.sharedMaterial = laserMat;
            }

            if (_beaconRenderer == null)
            {
                GameObject beacon = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                beacon.name = "TurretStatusBeacon";
                beacon.transform.SetParent(transform, false);
                beacon.transform.localPosition = new Vector3(0f, 1.48f, 0f);
                beacon.transform.localScale = Vector3.one * 0.18f;
                if (beacon.TryGetComponent(out Collider bCol)) bCol.enabled = false;
                _beaconRenderer = beacon.GetComponent<Renderer>();
                _beaconMat = new Material(TacticalShaderIds.FindUrpUnlitShader()) { name = "SentryBeaconMat" };
                Color amber = new Color(1f, 0.35f, 0.12f, 1f);
                _beaconMat.color = amber;
                if (_beaconMat.HasProperty(TacticalShaderIds.BaseColor)) _beaconMat.SetColor(TacticalShaderIds.BaseColor, amber);
                _beaconRenderer.sharedMaterial = _beaconMat;
            }

            UpdateLaserDefaultSweep(0f);
        }

        public void SetTargetOverride(Transform target)
        {
            _targetOverride = target;
        }

        public void ApplyDamage(float damage)
        {
            if (_isDestroyed || damage <= 0f)
            {
                return;
            }

            _health = Mathf.Max(0f, _health - damage);
            if (_health <= 0f)
            {
                EnterDestroyedState();
            }
        }

        private void EnterDestroyedState()
        {
            _isDestroyed = true;
            if (_laserLine != null)
            {
                _laserLine.enabled = false;
            }

            if (_beaconMat != null)
            {
                Color off = new Color(0.18f, 0.18f, 0.20f, 1f);
                _beaconMat.color = off;
                if (_beaconMat.HasProperty(TacticalShaderIds.BaseColor)) _beaconMat.SetColor(TacticalShaderIds.BaseColor, off);
            }

            SpawnDisabledVfx();
        }

        private void SpawnDisabledVfx()
        {
            if (_disabledVfxRoot != null)
            {
                return;
            }

            _disabledVfxRoot = new GameObject("TurretDisabledVfx");
            _disabledVfxRoot.transform.SetParent(transform, false);
            _disabledVfxRoot.transform.localPosition = new Vector3(0f, 1.0f, 0f);

            Material sparkMat = Resources.Load<Material>("VFX/M_vfx_spark");
            Material smokeMat = Resources.Load<Material>("VFX/M_vfx_smoke_puff");

            if (sparkMat != null)
            {
                AddSmallEmitter(_disabledVfxRoot.transform, "TurretSparks", sparkMat, 12, 5f, 0.35f, new Color(1f, 0.62f, 0.18f, 0.95f), 0.55f);
            }
            if (smokeMat != null)
            {
                AddSmallEmitter(_disabledVfxRoot.transform, "TurretSmoke", smokeMat, 10, 3f, 0.95f, new Color(0.32f, 0.34f, 0.38f, 0.45f), 1.8f);
            }
        }

        private static void AddSmallEmitter(Transform parent, string name, Material mat, int maxParticles, float rate, float size, Color color, float lifetime)
        {
            var go = new GameObject(name, typeof(ParticleSystem));
            go.transform.SetParent(parent, false);
            go.transform.localRotation = Quaternion.Euler(-90f, 0f, 0f);
            var ps = go.GetComponent<ParticleSystem>();
            var main = ps.main;
            main.loop = true;
            main.maxParticles = Mathf.Min(24, maxParticles);
            main.startLifetime = lifetime;
            main.startSpeed = 1.6f;
            main.startSize = size;
            main.startColor = color;
            var emission = ps.emission;
            emission.rateOverTime = rate;
            var rend = go.GetComponent<ParticleSystemRenderer>();
            rend.sharedMaterial = mat;
            rend.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            rend.receiveShadows = false;
        }

        private void Update()
        {
            if (_isDestroyed)
            {
                return;
            }

            Transform target = _targetOverride;
            if (target == null)
            {
                GameObject player = GameObject.Find("Local_Player");
                if (player != null)
                {
                    target = player.transform;
                }
            }

            Vector3 muzzlePos = transform.position + Vector3.up * 1.15f;
            if (target != null)
            {
                Vector3 toTarget = target.position + Vector3.up * 1.1f - muzzlePos;
                float dist = toTarget.magnitude;
                if (dist <= detectionRange && dist > 0.2f)
                {
                    Vector3 flat = new Vector3(toTarget.x, 0f, toTarget.z);
                    if (flat.sqrMagnitude > 0.01f)
                    {
                        transform.rotation = Quaternion.Slerp(
                            transform.rotation,
                            Quaternion.LookRotation(flat.normalized, Vector3.up),
                            Time.deltaTime * 4.5f);
                    }

                    if (_laserLine != null)
                    {
                        _laserLine.enabled = true;
                        _laserLine.SetPosition(0, muzzlePos);
                        _laserLine.SetPosition(1, target.position + Vector3.up * 1.1f);
                    }

                    if (Time.time >= _nextBurstTime)
                    {
                        _nextBurstTime = Time.time + burstInterval;
                        if (_matchRuntime == null)
                        {
                            _matchRuntime = FindFirstObjectByType<ArenaMatchRuntime>();
                        }
                        _matchRuntime?.ApplyLocalDamage(burstDamage);
                    }
                    return;
                }
            }

            UpdateLaserDefaultSweep(Time.time);
        }

        private void UpdateLaserDefaultSweep(float t)
        {
            if (_laserLine == null)
            {
                return;
            }

            Vector3 muzzlePos = transform.position + Vector3.up * 1.15f;
            float sweepAngle = Mathf.Sin(t * 0.9f) * 32f;
            Vector3 dir = Quaternion.Euler(0f, sweepAngle, 0f) * transform.forward;
            _laserLine.enabled = true;
            _laserLine.SetPosition(0, muzzlePos);
            _laserLine.SetPosition(1, muzzlePos + dir * 10f);
        }
    }
}
