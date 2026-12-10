using FPS.Core.Match;
using UnityEngine;

namespace VanguardBreach.View.Integration
{
    public sealed class BotCombatant : MonoBehaviour
    {
        [SerializeField] private float maxHealth = 100f;
        [SerializeField] private float fireRange = 24f;
        [SerializeField] private float fireInterval = 1.15f;

        private float _health;
        private float _nextFireTime;
        private float _respawnTime;
        private Vector3 _spawnPosition;
        private TeamId _team;
        private GameObject _localPlayer;
        private ArenaMatchRuntime _matchRuntime;

        public float Health => _health;
        public TeamId Team => _team;
        public bool IsAlive => _health > 0f;

        public void Initialize(TeamId team, Vector3 spawnPosition)
        {
            _team = team;
            _spawnPosition = spawnPosition;
            _health = maxHealth;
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

            if (distance <= fireRange)
            {
                transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(toPlayer.normalized), 8f * Time.deltaTime);
                if (Time.time >= _nextFireTime)
                {
                    _nextFireTime = Time.time + fireInterval;
                    AttemptFire(distance);
                }
            }
        }

        private void AttemptFire(float distance)
        {
            Vector3 origin = transform.position + Vector3.up * 1.1f;
            Vector3 target = _localPlayer.transform.position + Vector3.up * 1.2f;
            Vector3 direction = (target - origin).normalized;

            if (Physics.Raycast(origin, direction, out RaycastHit hit, fireRange))
            {
                if (hit.collider.transform.root == _localPlayer.transform)
                {
                    float accuracyFactor = Mathf.Clamp01(1f - (distance - 5f) / 30f);
                    if (Random.value <= accuracyFactor * 0.32f)
                    {
                        ApplyLocalPlayerDamage(8f);
                    }
                }
            }
        }

        private static void ApplyLocalPlayerDamage(float damage)
        {
            ArenaMatchRuntime runtime = Object.FindFirstObjectByType<ArenaMatchRuntime>();
            if (runtime != null)
            {
                runtime.ApplyLocalDamage(damage);
            }
        }

        public void ApplyDamage(float damage, bool fromLocalPlayer)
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
                    runtime.RecordElimination(fromLocalPlayer ? 0 : -1, gameObject.name);
                }

                transform.localScale = new Vector3(transform.localScale.x, 0.18f, transform.localScale.z);
                transform.position = new Vector3(transform.position.x, 0.18f, transform.position.z);
                _respawnTime = 3f;
            }
        }

        private void Respawn()
        {
            _health = maxHealth;
            transform.localScale = new Vector3(0.8f, 1f, 0.8f);
            transform.position = _spawnPosition;
        }
    }
}
