using System.Collections.Generic;
using UnityEngine;

namespace VanguardBreach.View.Integration
{
    /// <summary>
    /// Twin-panel sliding blast door. Opens automatically when the player or a living bot approaches,
    /// or can be manually toggled via Interact (F / touch USE).
    /// </summary>
    public sealed class ArenaDoor : MonoBehaviour
    {
        private static readonly List<ArenaDoor> s_activeDoors = new List<ArenaDoor>();
        public static IReadOnlyList<ArenaDoor> ActiveDoors => s_activeDoors;

        private Transform _leftLeaf;
        private Transform _rightLeaf;
        private Renderer _statusStripRenderer;
        private Material _statusMaterial;
        private Vector3 _leftClosedLocal;
        private Vector3 _rightClosedLocal;
        private float _slideDistance = 1.45f;
        private float _openSpeed = 6.5f;
        private float _autoDetectRadius = 3.8f;
        private bool _autoOpen;
        private float _openFactor;
        private bool _manualOpen;
        private bool _canBeSealed;
        private bool _isSealed;

        private static readonly Color ClosedColor = new Color(0.95f, 0.52f, 0.12f, 1f);
        private static readonly Color OpenColor = new Color(0.16f, 0.92f, 0.55f, 1f);
        private static readonly Color SealedColor = new Color(0.95f, 0.18f, 0.12f, 1f);

        public bool IsOpen => _openFactor > 0.5f;
        public bool AutoOpen { get => _autoOpen; set => _autoOpen = value; }
        public bool CanBeSealed { get => _canBeSealed; set => _canBeSealed = value; }
        public bool IsSealed => _isSealed;
        public event System.Action<ArenaDoor> OnSealed;

        public void Initialize(
            Transform leftLeaf,
            Transform rightLeaf,
            Renderer statusStripRenderer,
            float slideDistance = 1.45f,
            float autoDetectRadius = 3.8f)
        {
            _leftLeaf = leftLeaf;
            _rightLeaf = rightLeaf;
            _statusStripRenderer = statusStripRenderer;
            _slideDistance = Mathf.Max(0.5f, slideDistance);
            _autoDetectRadius = Mathf.Max(1.5f, autoDetectRadius);

            if (_leftLeaf != null)
            {
                _leftClosedLocal = _leftLeaf.localPosition;
            }
            if (_rightLeaf != null)
            {
                _rightClosedLocal = _rightLeaf.localPosition;
            }

            if (_statusStripRenderer != null)
            {
                Shader shader = Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Unlit/Color");
                _statusMaterial = new Material(shader) { name = "Mat_DoorStatusStrip" };
                _statusMaterial.color = ClosedColor;
                if (_statusMaterial.HasProperty("_BaseColor"))
                {
                    _statusMaterial.SetColor("_BaseColor", ClosedColor);
                }
                _statusStripRenderer.sharedMaterial = _statusMaterial;
            }
        }

        private void OnEnable()
        {
            if (!s_activeDoors.Contains(this))
            {
                s_activeDoors.Add(this);
            }
        }

        private void OnDisable()
        {
            s_activeDoors.Remove(this);
        }

        private void OnDestroy()
        {
            if (_statusMaterial != null)
            {
                Destroy(_statusMaterial);
            }
        }

        public void ToggleManual()
        {
            if (_isSealed)
            {
                return;
            }

            if (_canBeSealed)
            {
                CloseAndSeal();
                return;
            }

            _manualOpen = true;
        }

        public void CloseAndSeal()
        {
            if (_isSealed)
            {
                return;
            }

            _isSealed = true;
            _manualOpen = false;
            _autoOpen = false;
            ApplyStatusColor(SealedColor);
            OnSealed?.Invoke(this);
        }

        public void ResetSealState()
        {
            _isSealed = false;
            _canBeSealed = false;
            _manualOpen = false;
            _autoOpen = false;
            ApplyStatusColor(ClosedColor);
        }

        private void ApplyStatusColor(Color stripColor)
        {
            if (_statusMaterial == null)
            {
                return;
            }

            _statusMaterial.color = stripColor;
            if (_statusMaterial.HasProperty("_BaseColor"))
            {
                _statusMaterial.SetColor("_BaseColor", stripColor);
            }
        }

        public string GetPromptText()
        {
            if (_isSealed)
            {
                return "BLAST DOOR SEALED";
            }

            return _canBeSealed ? "[F] SEAL BLAST DOOR" : "[F] OPEN DOOR";
        }

        public static ArenaDoor FindNearest(Vector3 worldPos, float maxDistance)
        {
            ArenaDoor nearest = null;
            float bestSq = maxDistance * maxDistance;
            for (int i = 0; i < s_activeDoors.Count; i++)
            {
                ArenaDoor door = s_activeDoors[i];
                if (door == null)
                {
                    continue;
                }

                float sq = (door.transform.position - worldPos).sqrMagnitude;
                if (sq <= bestSq)
                {
                    bestSq = sq;
                    nearest = door;
                }
            }

            return nearest;
        }

        private void Update()
        {
            bool shouldOpen = !_isSealed && (_manualOpen || (_autoOpen && IsAnyCombatantNearby()));
            float target = shouldOpen ? 1f : 0f;
            _openFactor = Mathf.MoveTowards(_openFactor, target, _openSpeed * Time.deltaTime);

            if (_leftLeaf != null)
            {
                _leftLeaf.localPosition = _leftClosedLocal + Vector3.left * (_slideDistance * _openFactor);
            }
            if (_rightLeaf != null)
            {
                _rightLeaf.localPosition = _rightClosedLocal + Vector3.right * (_slideDistance * _openFactor);
            }
            ApplyStatusColor(_isSealed ? SealedColor : (shouldOpen ? OpenColor : ClosedColor));
        }

        private bool IsAnyCombatantNearby()
        {
            float maxSq = _autoDetectRadius * _autoDetectRadius;
            Vector3 doorPos = transform.position;

            if (ArenaFirstPersonController.ActivePlayerTransform != null)
            {
                Vector3 delta = ArenaFirstPersonController.ActivePlayerTransform.position - doorPos;
                if (Mathf.Abs(delta.y) < 3.0f && (delta.x * delta.x + delta.z * delta.z) <= maxSq)
                {
                    return true;
                }
            }

            IReadOnlyList<BotCombatant> bots = BotCombatant.ActiveBots;
            for (int i = 0; i < bots.Count; i++)
            {
                BotCombatant bot = bots[i];
                if (bot == null || !bot.IsAlive)
                {
                    continue;
                }

                Vector3 delta = bot.transform.position - doorPos;
                if (Mathf.Abs(delta.y) < 3.0f && (delta.x * delta.x + delta.z * delta.z) <= maxSq)
                {
                    return true;
                }
            }

            return false;
        }
    }

    /// <summary>
    /// Bidirectional elevated zipline cable connecting two anchor pylons.
    /// </summary>
    public sealed class ArenaZipline : MonoBehaviour
    {
        private static readonly List<ArenaZipline> s_activeZiplines = new List<ArenaZipline>();
        public static IReadOnlyList<ArenaZipline> ActiveZiplines => s_activeZiplines;

        public Vector3 StartPoint { get; private set; }
        public Vector3 EndPoint { get; private set; }
        public float RideSpeed { get; private set; } = 19f;

        public void Initialize(Vector3 startPoint, Vector3 endPoint, float rideSpeed = 19f)
        {
            StartPoint = startPoint;
            EndPoint = endPoint;
            RideSpeed = Mathf.Max(6f, rideSpeed);
        }

        private void OnEnable()
        {
            if (!s_activeZiplines.Contains(this))
            {
                s_activeZiplines.Add(this);
            }
        }

        private void OnDisable()
        {
            s_activeZiplines.Remove(this);
        }

        public static bool FindNearestEntry(
            Vector3 playerEyeOrBodyPos,
            float maxDistance,
            out ArenaZipline zipline,
            out bool startToEnd,
            out float initialProgress)
        {
            zipline = null;
            startToEnd = true;
            initialProgress = 0f;
            float bestSq = maxDistance * maxDistance;

            for (int i = 0; i < s_activeZiplines.Count; i++)
            {
                ArenaZipline z = s_activeZiplines[i];
                if (z == null)
                {
                    continue;
                }

                Vector3 seg = z.EndPoint - z.StartPoint;
                float lenSq = seg.sqrMagnitude;
                if (lenSq < 0.01f)
                {
                    continue;
                }

                float t = Mathf.Clamp01(Vector3.Dot(playerEyeOrBodyPos - z.StartPoint, seg) / lenSq);
                Vector3 closest = z.StartPoint + seg * t;
                float distSq = (playerEyeOrBodyPos - closest).sqrMagnitude;
                if (distSq <= bestSq)
                {
                    bestSq = distSq;
                    zipline = z;
                    // Ride away from the closer endpoint toward the farther endpoint.
                    startToEnd = t <= 0.5f;
                    initialProgress = startToEnd ? t : (1f - t);
                }
            }

            return zipline != null;
        }
    }

    /// <summary>
    /// Glowing floor pad that launches the player along a preset ballistic velocity vector.
    /// </summary>
    public sealed class ArenaJumpPad : MonoBehaviour
    {
        private static readonly List<ArenaJumpPad> s_activeJumpPads = new List<ArenaJumpPad>();

        private Vector3 _launchVelocity = new Vector3(0f, 15f, 0f);
        private float _triggerRadius = 1.65f;
        private float _nextTriggerTime;

        public Vector3 LaunchVelocity => _launchVelocity;
        public float TriggerRadius => _triggerRadius;

        public void Initialize(Vector3 launchVelocity, float triggerRadius = 1.65f)
        {
            _launchVelocity = launchVelocity;
            _triggerRadius = Mathf.Max(0.8f, triggerRadius);
        }

        private void OnEnable()
        {
            if (!s_activeJumpPads.Contains(this))
            {
                s_activeJumpPads.Add(this);
            }
        }

        private void OnDisable()
        {
            s_activeJumpPads.Remove(this);
        }

        public static bool TryConsumeLaunch(Vector3 playerFootPos, out Vector3 launchVelocity)
        {
            float now = Time.time;
            for (int i = 0; i < s_activeJumpPads.Count; i++)
            {
                ArenaJumpPad pad = s_activeJumpPads[i];
                if (pad == null || now < pad._nextTriggerTime)
                {
                    continue;
                }

                Vector3 delta = playerFootPos - pad.transform.position;
                float horizSq = delta.x * delta.x + delta.z * delta.z;
                if (Mathf.Abs(delta.y) <= 1.45f && horizSq <= pad._triggerRadius * pad._triggerRadius)
                {
                    pad._nextTriggerTime = now + 0.45f;
                    launchVelocity = pad._launchVelocity;
                    return true;
                }
            }

            launchVelocity = Vector3.zero;
            return false;
        }
    }

    /// <summary>
    /// World-space grapple anchor node for snappy aiming on both mouse and touch screens.
    /// </summary>
    public sealed class ArenaGrappleAnchor : MonoBehaviour
    {
        private static readonly List<ArenaGrappleAnchor> s_activeAnchors = new List<ArenaGrappleAnchor>();
        public static IReadOnlyList<ArenaGrappleAnchor> ActiveAnchors => s_activeAnchors;

        private Transform _beaconRing;

        public void SetBeaconTransform(Transform beaconRing)
        {
            _beaconRing = beaconRing;
        }

        private void Update()
        {
            if (_beaconRing != null)
            {
                _beaconRing.Rotate(0f, 0f, 48f * Time.deltaTime, Space.Self);
            }
        }

        private void OnEnable()
        {
            if (!s_activeAnchors.Contains(this))
            {
                s_activeAnchors.Add(this);
            }
        }

        private void OnDisable()
        {
            s_activeAnchors.Remove(this);
        }

        public static bool TryFindBestAnchor(
            Vector3 cameraOrigin,
            Vector3 cameraForward,
            float maxRange,
            float maxAngleDegrees,
            out Vector3 anchorPosition)
        {
            anchorPosition = Vector3.zero;
            float minDot = Mathf.Cos(maxAngleDegrees * Mathf.Deg2Rad);
            float bestScore = -1f;
            float maxRangeSq = maxRange * maxRange;

            for (int i = 0; i < s_activeAnchors.Count; i++)
            {
                ArenaGrappleAnchor anchor = s_activeAnchors[i];
                if (anchor == null)
                {
                    continue;
                }

                Vector3 toAnchor = anchor.transform.position - cameraOrigin;
                float distSq = toAnchor.sqrMagnitude;
                if (distSq < 9f || distSq > maxRangeSq)
                {
                    continue;
                }

                float dot = Vector3.Dot(cameraForward, toAnchor.normalized);
                if (dot >= minDot && dot > bestScore)
                {
                    bestScore = dot;
                    anchorPosition = anchor.transform.position;
                }
            }

            return bestScore >= minDot;
        }
    }

    /// <summary>
    /// Climbable industrial ladder volume for Level 1 verticality.
    /// </summary>
    [ExecuteAlways]
    public sealed class ArenaLadder : MonoBehaviour
    {
        private static readonly List<ArenaLadder> s_activeLadders = new List<ArenaLadder>();
        public static IReadOnlyList<ArenaLadder> ActiveLadders => s_activeLadders;

        public Vector3 BottomPosition { get; private set; }
        public Vector3 TopPosition { get; private set; }
        public Vector3 ClimbNormal { get; private set; }
        public float InteractRadius { get; private set; } = 2.4f;

        public void Initialize(Vector3 bottomPosition, Vector3 topPosition, Vector3 climbNormal, float interactRadius = 2.4f)
        {
            BottomPosition = bottomPosition;
            TopPosition = topPosition;
            ClimbNormal = climbNormal.sqrMagnitude > 0.01f ? climbNormal.normalized : Vector3.back;
            InteractRadius = Mathf.Max(1.2f, interactRadius);
            Register();
        }

        private void OnEnable()
        {
            Register();
        }

        private void OnDisable()
        {
            s_activeLadders.Remove(this);
        }

        private void OnDestroy()
        {
            s_activeLadders.Remove(this);
        }

        private void Register()
        {
            if (isActiveAndEnabled && !s_activeLadders.Contains(this))
            {
                s_activeLadders.Add(this);
            }
        }

        public static ArenaLadder FindNearest(Vector3 worldPos, float maxDistance)
        {
            ArenaLadder best = null;
            float bestDistSq = maxDistance * maxDistance;

            for (int i = 0; i < s_activeLadders.Count; i++)
            {
                ArenaLadder ladder = s_activeLadders[i];
                if (ladder == null)
                {
                    continue;
                }

                Vector3 closest = ClosestPointOnSegment(ladder.BottomPosition, ladder.TopPosition, worldPos);
                float distSq = (closest - worldPos).sqrMagnitude;
                float limit = Mathf.Min(maxDistance, ladder.InteractRadius);
                if (distSq <= limit * limit && distSq < bestDistSq)
                {
                    bestDistSq = distSq;
                    best = ladder;
                }
            }

            return best;
        }

        private static Vector3 ClosestPointOnSegment(Vector3 a, Vector3 b, Vector3 p)
        {
            Vector3 ab = b - a;
            float lenSq = ab.sqrMagnitude;
            if (lenSq < 0.0001f)
            {
                return a;
            }

            float t = Mathf.Clamp01(Vector3.Dot(p - a, ab) / lenSq);
            return a + ab * t;
        }
    }

    /// <summary>
    /// Climbable / mantleable elevated ledge block.
    /// </summary>
    [ExecuteAlways]
    public sealed class ArenaMantleLedge : MonoBehaviour
    {
        private static readonly List<ArenaMantleLedge> s_activeLedges = new List<ArenaMantleLedge>();
        public static IReadOnlyList<ArenaMantleLedge> ActiveLedges => s_activeLedges;

        public Vector3 TopLandingPosition { get; private set; }
        public float TriggerRadius { get; private set; } = 3.0f;

        public void Initialize(Vector3 topLandingPosition, float triggerRadius = 3.0f)
        {
            TopLandingPosition = topLandingPosition;
            TriggerRadius = Mathf.Max(1.5f, triggerRadius);
            Register();
        }

        private void OnEnable()
        {
            Register();
        }

        private void OnDisable()
        {
            s_activeLedges.Remove(this);
        }

        private void OnDestroy()
        {
            s_activeLedges.Remove(this);
        }

        private void Register()
        {
            if (isActiveAndEnabled && !s_activeLedges.Contains(this))
            {
                s_activeLedges.Add(this);
            }
        }

        public static ArenaMantleLedge FindNearest(Vector3 worldPos)
        {
            ArenaMantleLedge best = null;
            float bestDistSq = float.MaxValue;

            for (int i = 0; i < s_activeLedges.Count; i++)
            {
                ArenaMantleLedge ledge = s_activeLedges[i];
                if (ledge == null)
                {
                    continue;
                }

                Vector3 delta = worldPos - ledge.transform.position;
                float horizSq = delta.x * delta.x + delta.z * delta.z;
                if (horizSq <= ledge.TriggerRadius * ledge.TriggerRadius &&
                    worldPos.y <= ledge.TopLandingPosition.y + 0.5f &&
                    worldPos.y >= ledge.transform.position.y - 2.0f &&
                    horizSq < bestDistSq)
                {
                    bestDistSq = horizSq;
                    best = ledge;
                }
            }

            return best;
        }
    }

    /// <summary>
    /// Low tactical barricade that the player can vault over with Space.
    /// </summary>
    [ExecuteAlways]
    public sealed class ArenaVaultBarricade : MonoBehaviour
    {
        private static readonly List<ArenaVaultBarricade> s_activeVaults = new List<ArenaVaultBarricade>();
        public static IReadOnlyList<ArenaVaultBarricade> ActiveVaults => s_activeVaults;

        public float VaultHeight { get; private set; } = 1.25f;
        public float TriggerRadius { get; private set; } = 2.6f;

        public void Initialize(float vaultHeight = 1.25f, float triggerRadius = 2.6f)
        {
            VaultHeight = Mathf.Clamp(vaultHeight, 0.7f, 2.2f);
            TriggerRadius = Mathf.Max(1.5f, triggerRadius);
            Register();
        }

        private void OnEnable()
        {
            Register();
        }

        private void OnDisable()
        {
            s_activeVaults.Remove(this);
        }

        private void OnDestroy()
        {
            s_activeVaults.Remove(this);
        }

        private void Register()
        {
            if (isActiveAndEnabled && !s_activeVaults.Contains(this))
            {
                s_activeVaults.Add(this);
            }
        }

        public static ArenaVaultBarricade FindNearest(Vector3 worldPos)
        {
            ArenaVaultBarricade best = null;
            float bestDistSq = float.MaxValue;

            for (int i = 0; i < s_activeVaults.Count; i++)
            {
                ArenaVaultBarricade vault = s_activeVaults[i];
                if (vault == null)
                {
                    continue;
                }

                Vector3 delta = worldPos - vault.transform.position;
                float horizSq = delta.x * delta.x + delta.z * delta.z;
                if (horizSq <= vault.TriggerRadius * vault.TriggerRadius &&
                    Mathf.Abs(delta.y) <= 1.8f &&
                    horizSq < bestDistSq)
                {
                    bestDistSq = horizSq;
                    best = vault;
                }
            }

            return best;
        }
    }

    /// <summary>
    /// Electrified / laser hazard zone on the arena floor.
    /// </summary>
    [ExecuteAlways]
    public sealed class ArenaHazardZone : MonoBehaviour
    {
        private static readonly List<ArenaHazardZone> s_activeHazards = new List<ArenaHazardZone>();
        public static IReadOnlyList<ArenaHazardZone> ActiveHazards => s_activeHazards;

        public Vector3 HalfExtents { get; private set; } = new Vector3(4f, 1.5f, 3f);
        public float DamagePerSecond { get; private set; } = 18f;

        public void Initialize(Vector3 size, float damagePerSecond)
        {
            HalfExtents = new Vector3(
                Mathf.Max(0.8f, size.x * 0.5f),
                Mathf.Max(1.2f, size.y),
                Mathf.Max(0.8f, size.z * 0.5f));
            DamagePerSecond = Mathf.Max(1f, damagePerSecond);
            Register();
        }

        private void OnEnable()
        {
            Register();
        }

        private void OnDisable()
        {
            s_activeHazards.Remove(this);
        }

        private void OnDestroy()
        {
            s_activeHazards.Remove(this);
        }

        private void Register()
        {
            if (isActiveAndEnabled && !s_activeHazards.Contains(this))
            {
                s_activeHazards.Add(this);
            }
        }

        public static bool IsInsideAny(Vector3 worldPos, out float damagePerSecond)
        {
            for (int i = 0; i < s_activeHazards.Count; i++)
            {
                ArenaHazardZone hazard = s_activeHazards[i];
                if (hazard == null)
                {
                    continue;
                }

                Vector3 local = worldPos - hazard.transform.position;
                if (Mathf.Abs(local.x) <= hazard.HalfExtents.x &&
                    Mathf.Abs(local.z) <= hazard.HalfExtents.z &&
                    local.y >= -0.6f &&
                    local.y <= hazard.HalfExtents.y + 1.2f)
                {
                    damagePerSecond = hazard.DamagePerSecond;
                    return true;
                }
            }

            damagePerSecond = 0f;
            return false;
        }
    }

    /// <summary>
    /// Oscillating elevated platform for Level 1 parkour traversal.
    /// </summary>
    public sealed class ArenaMovingPlatform : MonoBehaviour
    {
        private Vector3 _startPos;
        private Vector3 _endPos;
        private float _speed = 0.35f;
        private float _phase;
        private Vector3 _lastPosition;

        public Vector3 FrameDelta { get; private set; }

        public void Initialize(Vector3 startPos, Vector3 endPos, float cycleSpeed = 0.35f)
        {
            _startPos = startPos;
            _endPos = endPos;
            _speed = Mathf.Max(0.1f, cycleSpeed);
            _lastPosition = startPos;
            transform.position = startPos;
        }

        private void Update()
        {
            _phase += Time.deltaTime * _speed;
            float t = 0.5f - 0.5f * Mathf.Cos(_phase * Mathf.PI * 2f);
            Vector3 nextPos = Vector3.Lerp(_startPos, _endPos, t);
            FrameDelta = nextPos - _lastPosition;
            transform.position = nextPos;
            _lastPosition = nextPos;
        }
    }
}
