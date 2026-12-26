using UnityEngine;
using VanguardBreach.View.Art;

namespace VanguardBreach.View.Integration
{
    /// <summary>
    /// Interactive ablative armor plate pickup for Level 1:
    /// - Pulsing cyan highlight ring
    /// - Proximity collection radius (1.6m)
    /// - Grants +35 ablative health/shield via ArenaMatchRuntime.RestoreLocalHealth
    /// - Deactivates cleanly on pickup
    /// </summary>
    public sealed class Level1ArmorPickupActor : MonoBehaviour
    {
        public const float DefaultHealAmount = 35f;
        public const float DefaultPickupRadius = 1.6f;

        [SerializeField] private float healAmount = DefaultHealAmount;
        [SerializeField] private float pickupRadius = DefaultPickupRadius;

        private Transform _ringTransform;
        private bool _collected;
        private ArenaMatchRuntime _matchRuntime;

        public bool IsCollected => _collected;
        public float HealAmount => healAmount;
        public float PickupRadius => pickupRadius;

        public void Initialize(float amount = DefaultHealAmount, float radius = DefaultPickupRadius)
        {
            healAmount = Mathf.Max(1f, amount);
            pickupRadius = Mathf.Max(0.4f, radius);
            _collected = false;

            if (_ringTransform == null)
            {
                GameObject ring = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                ring.name = "ArmorPickupPulseRing";
                ring.transform.SetParent(transform, false);
                ring.transform.localPosition = new Vector3(0f, 0.04f, 0f);
                ring.transform.localScale = new Vector3(1.1f, 0.025f, 1.1f);
                if (ring.TryGetComponent(out Collider col)) col.enabled = false;

                var ringMat = new Material(TacticalShaderIds.FindUrpUnlitShader()) { name = "ArmorPickupRingMat" };
                Color cyan = new Color(0.18f, 0.90f, 1f, 0.95f);
                ringMat.color = cyan;
                if (ringMat.HasProperty(TacticalShaderIds.BaseColor))
                {
                    ringMat.SetColor(TacticalShaderIds.BaseColor, cyan);
                }
                ring.GetComponent<Renderer>().sharedMaterial = ringMat;
                _ringTransform = ring.transform;
            }
        }

        public bool TryCollect(Vector3 collectorWorldPos, ArenaMatchRuntime matchRuntime)
        {
            if (_collected)
            {
                return false;
            }

            float distSq = (collectorWorldPos - transform.position).sqrMagnitude;
            if (distSq > pickupRadius * pickupRadius)
            {
                return false;
            }

            _collected = true;
            if (matchRuntime != null)
            {
                matchRuntime.RestoreLocalHealth(healAmount);
            }
            gameObject.SetActive(false);
            return true;
        }

        private void Update()
        {
            if (_collected)
            {
                return;
            }

            if (_ringTransform != null)
            {
                float pulse = 1.0f + Mathf.Sin(Time.time * 4.2f) * 0.14f;
                _ringTransform.localScale = new Vector3(1.1f * pulse, 0.025f, 1.1f * pulse);
            }

            GameObject localPlayer = GameObject.Find("Local_Player");
            if (localPlayer == null)
            {
                return;
            }

            if (_matchRuntime == null)
            {
                _matchRuntime = FindFirstObjectByType<ArenaMatchRuntime>();
            }
            TryCollect(localPlayer.transform.position, _matchRuntime);
        }
    }
}
