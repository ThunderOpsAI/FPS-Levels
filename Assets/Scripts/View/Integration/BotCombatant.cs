using System.Collections.Generic;
using FPS.Core.Match;
using UnityEngine;

namespace VanguardBreach.View.Integration
{
    public sealed class BotCombatant : MonoBehaviour
    {
        private static readonly List<BotCombatant> s_activeBots = new List<BotCombatant>();
        public static IReadOnlyList<BotCombatant> ActiveBots => s_activeBots;

        [SerializeField] private float maxHealth = 100f;
        [SerializeField] private float fireRange = 42f;
        [SerializeField] private float fireInterval = 1.15f;

        private float _health;
        private float _nextFireTime;
        private float _respawnTime;
        private Vector3 _spawnPosition;
        private TeamId _team;
        private GameObject _localPlayer;
        private ArenaMatchRuntime _matchRuntime;
        private Transform _muzzleTransform;
        private WeaponMuzzleVfx _muzzleVfx;
        private readonly RaycastHit[] _losHits = new RaycastHit[32];

        public float Health => _health;
        public TeamId Team => _team;
        public bool IsAlive => _health > 0f;

        public void Initialize(TeamId team, Vector3 spawnPosition)
        {
            _team = team;
            _spawnPosition = spawnPosition;
            _health = maxHealth;
            _nextFireTime = Time.time + Random.Range(0.25f, fireInterval);
            if (!s_activeBots.Contains(this))
            {
                s_activeBots.Add(this);
            }
        }

        private void OnEnable()
        {
            if (!s_activeBots.Contains(this))
            {
                s_activeBots.Add(this);
            }
        }

        private void OnDisable()
        {
            s_activeBots.Remove(this);
        }

        private void OnDestroy()
        {
            s_activeBots.Remove(this);
        }

        private Animator _animator;
        private Transform _leftHandGrip;

        public void SetMuzzleTransform(Transform muzzleTransform)
        {
            _muzzleTransform = muzzleTransform;
            if (_muzzleVfx == null)
            {
                _muzzleVfx = GetComponent<WeaponMuzzleVfx>() ?? gameObject.AddComponent<WeaponMuzzleVfx>();
            }

            _animator = GetComponentInChildren<Animator>();
            if (muzzleTransform != null)
            {
                Transform grip = muzzleTransform.parent != null ? muzzleTransform.parent.Find("LeftHandGrip") : null;
                _leftHandGrip = grip;
            }
        }

        private void OnAnimatorIK(int layerIndex)
        {
            if (_animator == null || !_animator.isHuman || !IsAlive)
            {
                return;
            }

            if (_leftHandGrip != null)
            {
                _animator.SetIKPositionWeight(AvatarIKGoal.LeftHand, 1f);
                _animator.SetIKRotationWeight(AvatarIKGoal.LeftHand, 0.8f);
                _animator.SetIKPosition(AvatarIKGoal.LeftHand, _leftHandGrip.position);
                _animator.SetIKRotation(AvatarIKGoal.LeftHand, _leftHandGrip.rotation);
            }

            if (_localPlayer != null)
            {
                _animator.SetLookAtWeight(0.75f, 0.35f, 0.8f);
                _animator.SetLookAtPosition(_localPlayer.transform.position + Vector3.up * 1.4f);
            }
        }

        private void Update()
        {
            if (_localPlayer == null)
            {
                _localPlayer = GameObject.Find("Local_Player");
            }

            if (!IsAlive)
            {
                _respawnTime -= Time.deltaTime;
                if (_respawnTime <= 0f)
                {
                    Respawn();
                }
                return;
            }

            if (_localPlayer == null)
            {
                return;
            }

            if (_matchRuntime == null)
            {
                _matchRuntime = Object.FindFirstObjectByType<ArenaMatchRuntime>();
            }

            bool hostileToLocalPlayer = _team != TeamId.Alpha
                || (_matchRuntime != null && _matchRuntime.Mode == GameMode.FreeForAll);
            if (!hostileToLocalPlayer)
            {
                return;
            }

            Vector3 toPlayer = _localPlayer.transform.position - transform.position;
            toPlayer.y = 0f;
            float distance = toPlayer.magnitude;

            if (distance <= fireRange && toPlayer.sqrMagnitude > 0.001f)
            {
                transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(toPlayer.normalized), 8f * Time.deltaTime);
                if (Time.time >= _nextFireTime)
                {
                    _nextFireTime = Time.time + fireInterval;
                    AttemptFire(distance);
                }
            }
        }

        public bool HasUnobstructedLineOfSight(out Vector3 targetHitPoint)
        {
            targetHitPoint = Vector3.zero;
            if (_localPlayer == null)
            {
                _localPlayer = GameObject.Find("Local_Player");
            }

            if (_localPlayer == null)
            {
                return false;
            }

            Vector3 eyeOrigin = transform.position + Vector3.up * 1.35f;
            Vector3 target = _localPlayer.transform.position + Vector3.up * 1.25f;
            Vector3 toTarget = target - eyeOrigin;
            float distToTarget = toTarget.magnitude;
            if (distToTarget <= 0.001f || distToTarget > fireRange)
            {
                return false;
            }

            Vector3 direction = toTarget / distToTarget;
            int hitCount = Physics.RaycastNonAlloc(
                eyeOrigin,
                direction,
                _losHits,
                distToTarget + 0.5f,
                ~0,
                QueryTriggerInteraction.Ignore);
            if (hitCount <= 0)
            {
                return false;
            }

            float closestDist = float.MaxValue;
            Collider closestCol = null;
            for (int i = 0; i < hitCount; i++)
            {
                Collider col = _losHits[i].collider;
                if (col == null || col.transform.root == transform.root)
                {
                    continue;
                }

                if (_losHits[i].distance < closestDist)
                {
                    closestDist = _losHits[i].distance;
                    closestCol = col;
                    targetHitPoint = _losHits[i].point;
                }
            }

            if (closestCol == null)
            {
                return false;
            }

            return closestCol.transform.root == _localPlayer.transform.root;
        }

        public bool TryFireAtLocalPlayer()
        {
            if (!IsAlive || _localPlayer == null)
            {
                return false;
            }

            float distance = Vector3.Distance(transform.position, _localPlayer.transform.position);
            if (distance > fireRange)
            {
                return false;
            }

            return AttemptFire(distance);
        }

        private bool AttemptFire(float distance)
        {
            if (!HasUnobstructedLineOfSight(out Vector3 tracerTarget))
            {
                return false;
            }

            Vector3 eyeOrigin = transform.position + Vector3.up * 1.35f;
            Vector3 target = _localPlayer.transform.position + Vector3.up * 1.25f;
            Vector3 direction = (target - eyeOrigin).normalized;
            Vector3 vfxOrigin = _muzzleTransform != null
                ? _muzzleTransform.position
                : transform.position + Vector3.up * 1.25f + transform.forward * 0.4f;

            float accuracyFactor = Mathf.Clamp01(1f - (distance - 6f) / 36f);
            if (Random.value <= accuracyFactor * 0.34f)
            {
                ApplyLocalPlayerDamage(8f);
            }

            if (_muzzleVfx == null)
            {
                _muzzleVfx = GetComponent<WeaponMuzzleVfx>() ?? gameObject.AddComponent<WeaponMuzzleVfx>();
            }

            Color laserColor = Team == FPS.Core.Match.TeamId.Alpha
                ? new Color(0.18f, 1.0f, 0.35f, 1f)
                : new Color(1.0f, 0.22f, 0.18f, 1f);
            _muzzleVfx.PlayShot(vfxOrigin, direction, tracerTarget, laserColor);
            return true;
        }

        private static void ApplyLocalPlayerDamage(float damage)
        {
            ArenaMatchRuntime runtime = Object.FindFirstObjectByType<ArenaMatchRuntime>();
            if (runtime != null)
            {
                runtime.ApplyLocalDamage(damage);
            }
        }

        public void ApplyDamage(float damage, bool fromLocalPlayer, bool isHeadshot = false)
        {
            if (!IsAlive)
            {
                return;
            }

            _health = Mathf.Max(0f, _health - Mathf.Max(0f, damage));
            if (_health <= 0f)
            {
                ArenaMatchRuntime runtime = Object.FindFirstObjectByType<ArenaMatchRuntime>();
                if (runtime != null)
                {
                    runtime.RecordElimination(fromLocalPlayer ? 0 : -1, gameObject.name, isHeadshot);
                }

                SetCombatantVisualsActive(false);
                _respawnTime = 3f;
            }
        }

        private void Respawn()
        {
            _health = maxHealth;
            transform.position = _spawnPosition;
            SetCombatantVisualsActive(true);
        }

        private void SetCombatantVisualsActive(bool active)
        {
            Renderer[] renderers = GetComponentsInChildren<Renderer>(true);
            for (int i = 0; i < renderers.Length; i++)
            {
                if (renderers[i] != null)
                {
                    renderers[i].enabled = active;
                }
            }

            Collider[] colliders = GetComponentsInChildren<Collider>(true);
            for (int i = 0; i < colliders.Length; i++)
            {
                if (colliders[i] != null)
                {
                    colliders[i].enabled = active;
                }
            }
        }
    }
}
