using System.Collections.Generic;
using FPS.Core.Match;
using UnityEngine;

namespace VanguardBreach.View.Integration
{
    public sealed class BotCombatant : MonoBehaviour
    {
        public const float DefaultFireRangeMeters = BotWeaponFalloff.MaxEngagementRangeMeters;
        public const float LastKnownMemorySec = 5.0f;

        private static readonly List<BotCombatant> s_activeBots = new List<BotCombatant>();
        public static IReadOnlyList<BotCombatant> ActiveBots => s_activeBots;

        [SerializeField] private float maxHealth = 100f;
        [SerializeField] private float fireRange = DefaultFireRangeMeters;
        [SerializeField] private float fireInterval = 1.15f;

        private float _health;
        private float _nextFireTime;
        private float _respawnTime;
        private float _spawnProtectionRemaining;
        private Vector3 _spawnPosition;
        private TeamId _team;
        private int _slotId = -1;
        private string _weaponId = "wpn_ar9_pulse";
        private GameObject _localPlayer;
        private ArenaFirstPersonController _localPlayerController;
        private ArenaMatchRuntime _matchRuntime;
        private float _nextLookupTime;
        private Transform _muzzleTransform;
        private WeaponMuzzleVfx _muzzleVfx;
        private readonly RaycastHit[] _losHits = new RaycastHit[32];

        private Transform _currentTargetTransform;
        private BotCombatant _currentTargetBot;
        private bool _currentTargetIsPlayer;
        private int _currentTargetSlotId = -1;
        private Vector3 _lastKnownTargetPos;
        private bool _hasLastKnownTarget;
        private float _lastSeenTargetTime;

        private Animator _animator;
        private Transform _leftHandGrip;
        private Transform _rightHandGrip;

        public float Health => _health;
        public TeamId Team => _team;
        public int SlotId => _slotId;
        public string WeaponId => _weaponId;
        public float FireRange => fireRange;
        public bool IsAlive => _health > 0f;
        public float SpawnProtectionRemaining => _spawnProtectionRemaining;
        public bool IsSpawnProtected => _spawnProtectionRemaining > 0f;
        public Transform CurrentTargetTransform => _currentTargetTransform;
        public int CurrentTargetSlotId => _currentTargetSlotId;
        public bool HasLastKnownTarget => _hasLastKnownTarget;
        public Vector3 LastKnownTargetPosition => _lastKnownTargetPos;

        public void Initialize(TeamId team, Vector3 spawnPosition)
        {
            Initialize(-1, team, spawnPosition, "wpn_ar9_pulse");
        }

        public void Initialize(int slotId, TeamId team, Vector3 spawnPosition, string weaponId = "wpn_ar9_pulse")
        {
            _slotId = slotId;
            _team = team;
            _spawnPosition = spawnPosition;
            _weaponId = string.IsNullOrEmpty(weaponId) ? "wpn_ar9_pulse" : weaponId;
            _health = maxHealth;
            _spawnProtectionRemaining = 0f;
            _hasLastKnownTarget = false;
            _currentTargetTransform = null;
            _currentTargetBot = null;
            _currentTargetIsPlayer = false;
            _currentTargetSlotId = -1;
            _nextFireTime = Time.time + Random.Range(0.25f, fireInterval);
            if (!s_activeBots.Contains(this))
            {
                s_activeBots.Add(this);
            }
        }

        public void AssignSlotId(int slotId)
        {
            _slotId = slotId;
        }

        public void ActivateSpawnProtection()
        {
            _spawnProtectionRemaining = RespawnRuleEngine.SpawnProtectionDurationSec;
        }

        public void ClearSpawnProtection()
        {
            _spawnProtectionRemaining = 0f;
        }

        public void TickSpawnProtectionForTest(float deltaTimeSec)
        {
            if (deltaTimeSec > 0f && _spawnProtectionRemaining > 0f)
            {
                _spawnProtectionRemaining = Mathf.Max(0f, _spawnProtectionRemaining - deltaTimeSec);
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

        public void SetMuzzleTransform(Transform muzzleTransform)
        {
            _muzzleTransform = muzzleTransform;
            if (_muzzleVfx == null)
            {
                _muzzleVfx = GetComponent<WeaponMuzzleVfx>() ?? gameObject.AddComponent<WeaponMuzzleVfx>();
            }

            _animator = GetComponentInChildren<Animator>();
            if (_animator != null && _animator.gameObject != gameObject)
            {
                // Unity only calls OnAnimatorIK on components attached to the same GameObject as the Animator.
                BotAnimatorIkRelay relay = _animator.GetComponent<BotAnimatorIkRelay>()
                    ?? _animator.gameObject.AddComponent<BotAnimatorIkRelay>();
                relay.Bind(this);
            }

            _leftHandGrip = FindChildRecursive(transform, "LeftHandGrip");
            _rightHandGrip = FindChildRecursive(transform, "RightHandGrip");
        }

        private static Transform FindChildRecursive(Transform root, string targetName)
        {
            if (root == null)
            {
                return null;
            }
            if (root.name == targetName)
            {
                return root;
            }
            for (int i = 0; i < root.childCount; i++)
            {
                Transform found = FindChildRecursive(root.GetChild(i), targetName);
                if (found != null)
                {
                    return found;
                }
            }
            return null;
        }

        internal void ApplyAnimatorIK(int layerIndex)
        {
            if (_animator == null || !_animator.isHuman || !IsAlive)
            {
                return;
            }

            if (_rightHandGrip != null)
            {
                _animator.SetIKPositionWeight(AvatarIKGoal.RightHand, 1f);
                _animator.SetIKRotationWeight(AvatarIKGoal.RightHand, 0f);
                _animator.SetIKPosition(AvatarIKGoal.RightHand, _rightHandGrip.position);
                _animator.SetIKHintPositionWeight(AvatarIKHint.RightElbow, 0.65f);
                _animator.SetIKHintPosition(AvatarIKHint.RightElbow, transform.TransformPoint(new Vector3(0.30f, 1.05f, 0.08f)));
            }

            if (_leftHandGrip != null)
            {
                _animator.SetIKPositionWeight(AvatarIKGoal.LeftHand, 1f);
                _animator.SetIKRotationWeight(AvatarIKGoal.LeftHand, 0f);
                _animator.SetIKPosition(AvatarIKGoal.LeftHand, _leftHandGrip.position);
                _animator.SetIKHintPositionWeight(AvatarIKHint.LeftElbow, 0.65f);
                _animator.SetIKHintPosition(AvatarIKHint.LeftElbow, transform.TransformPoint(new Vector3(-0.26f, 1.05f, 0.16f)));
            }

            if (_currentTargetTransform != null)
            {
                _animator.SetLookAtWeight(0.75f, 0.35f, 0.8f);
                _animator.SetLookAtPosition(_currentTargetTransform.position + Vector3.up * 1.4f);
            }
            else if (_hasLastKnownTarget)
            {
                _animator.SetLookAtWeight(0.55f, 0.2f, 0.6f);
                _animator.SetLookAtPosition(_lastKnownTargetPos + Vector3.up * 1.4f);
            }
        }

        private void OnAnimatorIK(int layerIndex)
        {
            ApplyAnimatorIK(layerIndex);
        }

        private void RefreshCachedReferences()
        {
            Transform activePlayerTr = ArenaFirstPersonController.ActivePlayerTransform;
            if (activePlayerTr != null)
            {
                _localPlayer = activePlayerTr.gameObject;
                if (_localPlayerController == null || _localPlayerController.transform != activePlayerTr)
                {
                    _localPlayerController = activePlayerTr.GetComponent<ArenaFirstPersonController>();
                }
            }
            else if (_localPlayer == null && Time.time >= _nextLookupTime)
            {
                _localPlayer = GameObject.Find("Local_Player");
                _localPlayerController = _localPlayer != null ? _localPlayer.GetComponent<ArenaFirstPersonController>() : null;
            }

            if (_matchRuntime == null && Time.time >= _nextLookupTime)
            {
                _matchRuntime = Object.FindFirstObjectByType<ArenaMatchRuntime>();
                _nextLookupTime = Time.time + 0.5f;
            }
        }

        public const float DistantAiDistanceMeters = 45.0f;
        public const float DistantAiIntervalSeconds = 0.20f; // 5 Hz (MAPS_SPEC Section 7)

        private float _nextDistantThinkTime;
        private bool _cachedFoundLosTarget;

        public static bool ShouldThrottleAiAtDistance(float distanceToPlayerMeters)
        {
            return distanceToPlayerMeters > DistantAiDistanceMeters;
        }

        private void Update()
        {
            RefreshCachedReferences();

            if (!IsAlive)
            {
                _respawnTime -= Time.deltaTime;
                if (_respawnTime <= 0f)
                {
                    Respawn();
                }
                return;
            }

            if (_spawnProtectionRemaining > 0f)
            {
                _spawnProtectionRemaining = Mathf.Max(0f, _spawnProtectionRemaining - Time.deltaTime);
            }

            GameMode mode = _matchRuntime != null ? _matchRuntime.Mode : GameMode.TeamDeathmatch;
            bool isDistant = false;
            if (_localPlayer != null)
            {
                float distSq = (_localPlayer.transform.position - transform.position).sqrMagnitude;
                isDistant = distSq > (DistantAiDistanceMeters * DistantAiDistanceMeters);
            }

            bool foundLosTarget;
            if (isDistant && Time.time < _nextDistantThinkTime)
            {
                foundLosTarget = _cachedFoundLosTarget;
            }
            else
            {
                foundLosTarget = AcquireBestHostileTarget(mode);
                _cachedFoundLosTarget = foundLosTarget;
                if (isDistant)
                {
                    _nextDistantThinkTime = Time.time + DistantAiIntervalSeconds;
                }
            }

            if (foundLosTarget && _currentTargetTransform != null)
            {
                Vector3 toTarget = _currentTargetTransform.position - transform.position;
                toTarget.y = 0f;
                float distance = toTarget.magnitude;
                if (toTarget.sqrMagnitude > 0.001f)
                {
                    transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(toTarget.normalized), 8f * Time.deltaTime);
                }

                if (distance <= fireRange && Time.time >= _nextFireTime)
                {
                    _nextFireTime = Time.time + fireInterval;
                    AttemptFireAtTarget(_currentTargetTransform, _currentTargetBot, _currentTargetIsPlayer, _currentTargetSlotId, distance);
                }
            }
            else if (_hasLastKnownTarget)
            {
                if (Time.time - _lastSeenTargetTime > LastKnownMemorySec)
                {
                    _hasLastKnownTarget = false;
                }
                else
                {
                    Vector3 toLastKnown = _lastKnownTargetPos - transform.position;
                    toLastKnown.y = 0f;
                    if (toLastKnown.sqrMagnitude > 0.01f)
                    {
                        transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(toLastKnown.normalized), 5f * Time.deltaTime);
                    }
                }
            }
        }

        public bool AcquireBestHostileTargetForTest(GameMode mode)
        {
            RefreshCachedReferences();
            return AcquireBestHostileTarget(mode);
        }

        private bool AcquireBestHostileTarget(GameMode mode)
        {
            Transform bestTransform = null;
            BotCombatant bestBot = null;
            bool bestIsPlayer = false;
            int bestSlotId = -1;
            float bestDistSq = float.MaxValue;
            float rangeSq = fireRange * fireRange;

            // Consider local player if hostile and alive.
            bool localHostile = _localPlayer != null
                && _localPlayer.activeInHierarchy
                && (_matchRuntime == null || _matchRuntime.LocalHealth > 0f)
                && (_team != TeamId.Alpha || mode == GameMode.FreeForAll);

            if (localHostile)
            {
                Vector3 toPlayer = _localPlayer.transform.position - transform.position;
                float distSq = toPlayer.sqrMagnitude;
                if (distSq <= rangeSq && HasUnobstructedLineOfSightTo(_localPlayer.transform, out _))
                {
                    bestDistSq = distSq;
                    bestTransform = _localPlayer.transform;
                    bestBot = null;
                    bestIsPlayer = true;
                    bestSlotId = _localPlayerController != null ? _localPlayerController.SlotId : 0;
                }
            }

            // Consider all other active hostile bots (TDM/Dom opposite team, FFA any other combatant).
            for (int i = 0; i < s_activeBots.Count; i++)
            {
                BotCombatant candidate = s_activeBots[i];
                if (candidate == null || candidate == this || !candidate.IsAlive)
                {
                    continue;
                }

                bool isHostile = mode == GameMode.FreeForAll || candidate.Team != _team;
                if (!isHostile)
                {
                    continue;
                }

                Vector3 toCandidate = candidate.transform.position - transform.position;
                float distSq = toCandidate.sqrMagnitude;
                if (distSq > rangeSq || distSq >= bestDistSq)
                {
                    continue;
                }

                if (HasUnobstructedLineOfSightTo(candidate.transform, out _))
                {
                    bestDistSq = distSq;
                    bestTransform = candidate.transform;
                    bestBot = candidate;
                    bestIsPlayer = false;
                    bestSlotId = candidate.SlotId;
                }
            }

            if (bestTransform != null)
            {
                _currentTargetTransform = bestTransform;
                _currentTargetBot = bestBot;
                _currentTargetIsPlayer = bestIsPlayer;
                _currentTargetSlotId = bestSlotId;
                _lastKnownTargetPos = bestTransform.position;
                _hasLastKnownTarget = true;
                _lastSeenTargetTime = Time.time;
                return true;
            }

            _currentTargetTransform = null;
            _currentTargetBot = null;
            _currentTargetIsPlayer = false;
            _currentTargetSlotId = -1;
            return false;
        }

        public bool HasUnobstructedLineOfSight(out Vector3 targetHitPoint)
        {
            targetHitPoint = Vector3.zero;
            if (_localPlayer == null)
            {
                RefreshCachedReferences();
                if (_localPlayer == null)
                {
                    _localPlayer = GameObject.Find("Local_Player");
                }
            }

            if (_localPlayer == null)
            {
                return false;
            }

            return HasUnobstructedLineOfSightTo(_localPlayer.transform, out targetHitPoint);
        }

        public bool HasUnobstructedLineOfSightTo(Transform targetTransform, out Vector3 targetHitPoint)
        {
            targetHitPoint = Vector3.zero;
            if (targetTransform == null)
            {
                return false;
            }

            Vector3 eyeOrigin = transform.position + Vector3.up * 1.35f;
            Vector3 target = targetTransform.position + Vector3.up * 1.25f;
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

            return closestCol.transform.root == targetTransform.root;
        }

        public bool TryFireAtLocalPlayer()
        {
            if (!IsAlive)
            {
                return false;
            }

            if (_localPlayer == null)
            {
                RefreshCachedReferences();
            }

            if (_localPlayer == null)
            {
                return false;
            }

            float distance = Vector3.Distance(transform.position, _localPlayer.transform.position);
            if (distance > fireRange)
            {
                return false;
            }

            int playerSlot = _localPlayerController != null ? _localPlayerController.SlotId : 0;
            return AttemptFireAtTarget(_localPlayer.transform, null, isLocalPlayer: true, playerSlot, distance);
        }

        public bool TryFireAtTarget(Transform targetTransform, BotCombatant targetBot, bool isLocalPlayer, int targetSlotId)
        {
            if (!IsAlive || targetTransform == null)
            {
                return false;
            }

            float distance = Vector3.Distance(transform.position, targetTransform.position);
            if (distance > fireRange)
            {
                return false;
            }

            return AttemptFireAtTarget(targetTransform, targetBot, isLocalPlayer, targetSlotId, distance);
        }

        private bool AttemptFireAtTarget(
            Transform targetTransform,
            BotCombatant targetBot,
            bool isLocalPlayer,
            int targetSlotId,
            float distance)
        {
            if (targetTransform == null || !HasUnobstructedLineOfSightTo(targetTransform, out Vector3 tracerTarget))
            {
                return false;
            }

            // B11: firing immediately ends spawn protection.
            _spawnProtectionRemaining = 0f;

            Vector3 eyeOrigin = transform.position + Vector3.up * 1.35f;
            Vector3 target = targetTransform.position + Vector3.up * 1.25f;
            Vector3 direction = (target - eyeOrigin).normalized;
            Vector3 vfxOrigin = _muzzleTransform != null
                ? _muzzleTransform.position
                : transform.position + Vector3.up * 1.25f + transform.forward * 0.4f;

            // B12: 75 m engagement range with per-weapon accuracy & damage falloff.
            float hitChance = BotWeaponFalloff.EvaluateAccuracy(_weaponId, distance);
            float shotDamage = BotWeaponFalloff.EvaluateDamage(_weaponId, distance);
            if (Random.value <= hitChance && shotDamage > 0f)
            {
                if (isLocalPlayer)
                {
                    if (_matchRuntime == null)
                    {
                        _matchRuntime = Object.FindFirstObjectByType<ArenaMatchRuntime>();
                    }
                    _matchRuntime?.ApplyLocalDamage(shotDamage, _slotId, _weaponId);
                }
                else if (targetBot != null)
                {
                    targetBot.ApplyDamageFromAttacker(shotDamage, _slotId, _weaponId, isHeadshot: false);
                }
            }

            if (_muzzleVfx == null)
            {
                _muzzleVfx = GetComponent<WeaponMuzzleVfx>() ?? gameObject.AddComponent<WeaponMuzzleVfx>();
            }

            Color laserColor = Team == TeamId.Alpha
                ? new Color(0.18f, 1.0f, 0.35f, 1f)
                : new Color(1.0f, 0.22f, 0.18f, 1f);
            _muzzleVfx.PlayShot(vfxOrigin, direction, tracerTarget, laserColor);
            return true;
        }

        public void ApplyDamage(float damage, bool fromLocalPlayer, bool isHeadshot = false)
        {
            ApplyDamageFromAttacker(damage, fromLocalPlayer ? 0 : -1, attackerWeaponId: null, isHeadshot: isHeadshot);
        }

        public void ApplyDamageFromAttacker(
            float damage,
            int attackerSlotId,
            string attackerWeaponId = null,
            bool isHeadshot = false)
        {
            if (!IsAlive || _spawnProtectionRemaining > 0f)
            {
                return;
            }

            float clampedDamage = Mathf.Max(0f, damage);
            if (clampedDamage <= 0f)
            {
                return;
            }

            if (_matchRuntime == null)
            {
                _matchRuntime = Object.FindFirstObjectByType<ArenaMatchRuntime>();
            }

            if (_matchRuntime != null && _slotId >= 0 && attackerSlotId >= 0)
            {
                _matchRuntime.RecordCombatDamage(attackerSlotId, _slotId, clampedDamage);
            }

            _health = Mathf.Max(0f, _health - clampedDamage);
            if (_health <= 0f)
            {
                if (_matchRuntime != null)
                {
                    _matchRuntime.RecordDeathPosition(transform.position);
                    if (_slotId >= 0)
                    {
                        _matchRuntime.RecordCombatElimination(attackerSlotId, _slotId, attackerWeaponId, isHeadshot);
                    }
                    else
                    {
                        _matchRuntime.RecordElimination(attackerSlotId, gameObject.name, isHeadshot);
                    }
                }

                SetCombatantVisualsActive(false);
                _respawnTime = 3f;
            }
        }

        private void Respawn()
        {
            _health = maxHealth;
            if (_matchRuntime == null)
            {
                _matchRuntime = Object.FindFirstObjectByType<ArenaMatchRuntime>();
            }

            Vector3 destination = _matchRuntime != null
                ? _matchRuntime.RequestRespawnPosition(_slotId, _team, _spawnPosition)
                : _spawnPosition;

            transform.position = destination;
            _hasLastKnownTarget = false;
            _currentTargetTransform = null;
            _currentTargetBot = null;
            _currentTargetIsPlayer = false;
            _currentTargetSlotId = -1;
            ActivateSpawnProtection();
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

    /// <summary>
    /// Placed on the child GameObject holding the Animator so Unity invokes OnAnimatorIK
    /// and forwards it to the parent BotCombatant.
    /// </summary>
    public sealed class BotAnimatorIkRelay : MonoBehaviour
    {
        private BotCombatant _owner;

        public void Bind(BotCombatant owner)
        {
            _owner = owner;
        }

        private void OnAnimatorIK(int layerIndex)
        {
            if (_owner != null)
            {
                _owner.ApplyAnimatorIK(layerIndex);
            }
        }
    }
}
