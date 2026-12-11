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
        private float _manualHoldTimer;
        private float _openFactor;
        private bool _manualOpen;

        private static readonly Color ClosedColor = new Color(0.95f, 0.52f, 0.12f, 1f);
        private static readonly Color OpenColor = new Color(0.16f, 0.92f, 0.55f, 1f);

        public bool IsOpen => _openFactor > 0.5f;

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
            _manualOpen = !_manualOpen;
            _manualHoldTimer = _manualOpen ? 4.0f : 0f;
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
            if (_manualHoldTimer > 0f)
            {
                _manualHoldTimer -= Time.deltaTime;
                if (_manualHoldTimer <= 0f)
                {
                    _manualOpen = false;
                }
            }

            bool shouldOpen = _manualOpen || IsAnyCombatantNearby();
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
            if (_statusMaterial != null)
            {
                _statusMaterial.color = shouldOpen ? OpenColor : ClosedColor;
            }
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
}
