using System.Collections.Generic;
using FPS.Core.Catalog;
using FPS.Core.Models;
using UnityEngine;

namespace VanguardBreach.View.Integration
{
    /// <summary>
    /// Handles runtime melee swings, grenade throw arcs + detonation VFX,
    /// and tactical equipment deployment using catalog definitions and Resources prefabs.
    /// </summary>
    public sealed class ArenaEquipmentRuntime : MonoBehaviour
    {
        private readonly DefaultCatalogRegistry _catalog = new DefaultCatalogRegistry();
        private readonly List<ActiveGrenade> _activeGrenades = new List<ActiveGrenade>();
        private readonly List<ActiveTactical> _activeTacticals = new List<ActiveTactical>();

        private float _nextMeleeTime;
        private float _meleeMaxCooldown = 0.6f;
        private float _nextGrenadeTime;
        private float _grenadeMaxCooldown = 4.0f;
        private float _nextTacticalTime;
        private float _tacticalMaxCooldown = 4.0f;
        private readonly Dictionary<string, int> _remainingCharges = new Dictionary<string, int>();

        private sealed class ActiveGrenade
        {
            public GameObject Instance;
            public Vector3 Velocity;
            public float FuseRemaining;
            public EquipmentDefinition Definition;
        }

        private sealed class ActiveTactical
        {
            public GameObject Instance;
            public float RemainingDuration;
            public bool IsHovering;
            public float BaseY;
        }

        public DefaultCatalogRegistry Catalog => _catalog;
        public float MeleeCooldownRemaining => Mathf.Max(0f, _nextMeleeTime - Time.time);
        public float MeleeMaxCooldown => Mathf.Max(0.01f, _meleeMaxCooldown);
        public float GrenadeCooldownRemaining => Mathf.Max(0f, _nextGrenadeTime - Time.time);
        public float GrenadeMaxCooldown => Mathf.Max(0.01f, _grenadeMaxCooldown);
        public float TacticalCooldownRemaining => Mathf.Max(0f, _nextTacticalTime - Time.time);
        public float TacticalMaxCooldown => Mathf.Max(0.01f, _tacticalMaxCooldown);

        public int GetRemainingCharges(string equipmentId)
        {
            if (string.IsNullOrEmpty(equipmentId) || !_catalog.TryGetEquipment(equipmentId, out EquipmentDefinition def))
            {
                return 0;
            }

            if (def.Category == EquipmentCategory.Melee)
            {
                return 1;
            }

            int max = Mathf.Max(1, def.MaxCharges);
            return _remainingCharges.TryGetValue(equipmentId, out int rem) ? rem : max;
        }

        public int GetMaxCharges(string equipmentId)
        {
            if (string.IsNullOrEmpty(equipmentId) || !_catalog.TryGetEquipment(equipmentId, out EquipmentDefinition def))
            {
                return 0;
            }

            return def.Category == EquipmentCategory.Melee ? 1 : Mathf.Max(1, def.MaxCharges);
        }

        public string GetEquipmentDisplayName(string equipmentId)
        {
            if (!string.IsNullOrEmpty(equipmentId) && _catalog.TryGetEquipment(equipmentId, out EquipmentDefinition def))
            {
                return def.DisplayName;
            }
            return equipmentId ?? string.Empty;
        }

        public void RefillCharges()
        {
            _remainingCharges.Clear();
        }

        public bool TryMelee(string meleeId, Transform cameraTransform, FirstPersonWeaponViewmodel viewmodel)
        {
            if (cameraTransform == null || Time.time < _nextMeleeTime)
            {
                return false;
            }

            if (!_catalog.TryGetEquipment(meleeId, out EquipmentDefinition def) || def.Category != EquipmentCategory.Melee)
            {
                return false;
            }

            _meleeMaxCooldown = Mathf.Max(0.2f, def.CooldownSec);
            _nextMeleeTime = Time.time + _meleeMaxCooldown;

            if (viewmodel != null)
            {
                viewmodel.EquipResourcePrefab(def.PrefabPath, def.Id);
                viewmodel.NotifyMeleeSwing();
            }

            Ray ray = new Ray(cameraTransform.position, cameraTransform.forward);
            if (Physics.SphereCast(ray, 0.35f, out RaycastHit hit, def.RangeOrRadiusMeters))
            {
                var bot = hit.collider.GetComponentInParent<BotCombatant>();
                if (bot != null)
                {
                    bot.ApplyDamage(def.Damage, true);
                }

                SpawnTransientMarker("MeleeHitVfx", hit.point, 0.16f, new Color(0.25f, 0.9f, 1f), 0.18f);
            }

            return true;
        }

        public bool TryThrowGrenade(string grenadeId, Transform cameraTransform)
        {
            if (cameraTransform == null || Time.time < _nextGrenadeTime)
            {
                return false;
            }

            if (!_catalog.TryGetEquipment(grenadeId, out EquipmentDefinition def) || def.Category != EquipmentCategory.Grenade)
            {
                return false;
            }

            GameObject prefab = Resources.Load<GameObject>(def.PrefabPath);
            if (prefab == null)
            {
                Debug.LogWarning("[ArenaEquipmentRuntime] Missing grenade prefab at Resources/" + def.PrefabPath);
                return false;
            }

            int gRem = GetRemainingCharges(grenadeId);
            if (gRem <= 0)
            {
                return false;
            }

            _grenadeMaxCooldown = Mathf.Max(0.5f, def.CooldownSec * 0.25f);
            _nextGrenadeTime = Time.time + _grenadeMaxCooldown;
            _remainingCharges[grenadeId] = gRem - 1;

            Vector3 spawnPos = cameraTransform.position + cameraTransform.forward * 0.65f + Vector3.up * -0.1f;
            GameObject instance = Instantiate(prefab, spawnPos, Quaternion.LookRotation(cameraTransform.forward));
            instance.name = "Thrown_" + def.Id;

            _activeGrenades.Add(new ActiveGrenade
            {
                Instance = instance,
                Velocity = cameraTransform.forward * 15f + Vector3.up * 4.5f,
                FuseRemaining = Mathf.Max(0.5f, def.FuseOrDurationSec),
                Definition = def
            });

            return true;
        }

        public bool TryDeployTactical(string tacticalId, Transform cameraTransform)
        {
            if (cameraTransform == null || Time.time < _nextTacticalTime)
            {
                return false;
            }

            if (!_catalog.TryGetEquipment(tacticalId, out EquipmentDefinition def) || def.Category != EquipmentCategory.Tactical)
            {
                return false;
            }

            GameObject prefab = Resources.Load<GameObject>(def.PrefabPath);
            if (prefab == null)
            {
                Debug.LogWarning("[ArenaEquipmentRuntime] Missing tactical prefab at Resources/" + def.PrefabPath);
                return false;
            }

            int tRem = GetRemainingCharges(tacticalId);
            if (tRem <= 0)
            {
                return false;
            }

            _tacticalMaxCooldown = Mathf.Max(0.5f, def.CooldownSec * 0.25f);
            _nextTacticalTime = Time.time + _tacticalMaxCooldown;
            _remainingCharges[tacticalId] = tRem - 1;

            Vector3 deployPos = cameraTransform.position + cameraTransform.forward * 2.2f;
            if (Physics.Raycast(deployPos + Vector3.up * 1.5f, Vector3.down, out RaycastHit groundHit, 6f))
            {
                deployPos = groundHit.point;
            }
            else
            {
                deployPos.y = 0.1f;
            }

            bool isHovering = def.Id == "tac_firefly_drone";
            if (isHovering)
            {
                deployPos.y += 1.25f;
            }

            Vector3 flatForward = new Vector3(cameraTransform.forward.x, 0f, cameraTransform.forward.z);
            Quaternion rot = flatForward.sqrMagnitude > 0.001f ? Quaternion.LookRotation(flatForward.normalized) : Quaternion.identity;

            GameObject instance = Instantiate(prefab, deployPos, rot);
            instance.name = "Deployed_" + def.Id;

            _activeTacticals.Add(new ActiveTactical
            {
                Instance = instance,
                RemainingDuration = Mathf.Max(2f, def.FuseOrDurationSec),
                IsHovering = isHovering,
                BaseY = deployPos.y
            });

            return true;
        }

        private void Update()
        {
            UpdateGrenades();
            UpdateTacticals();
        }

        private void UpdateGrenades()
        {
            for (int i = _activeGrenades.Count - 1; i >= 0; i--)
            {
                ActiveGrenade g = _activeGrenades[i];
                if (g.Instance == null)
                {
                    _activeGrenades.RemoveAt(i);
                    continue;
                }

                g.Velocity += Vector3.down * 18f * Time.deltaTime;
                Vector3 nextPos = g.Instance.transform.position + g.Velocity * Time.deltaTime;
                if (nextPos.y <= 0.15f)
                {
                    nextPos.y = 0.15f;
                    g.Velocity = new Vector3(g.Velocity.x * 0.55f, Mathf.Abs(g.Velocity.y) * 0.35f, g.Velocity.z * 0.55f);
                }

                g.Instance.transform.position = nextPos;
                g.Instance.transform.Rotate(180f * Time.deltaTime, 90f * Time.deltaTime, 0f);
                g.FuseRemaining -= Time.deltaTime;

                if (g.FuseRemaining <= 0f)
                {
                    DetonateGrenade(g);
                    Destroy(g.Instance);
                    _activeGrenades.RemoveAt(i);
                }
            }
        }

        private static void DetonateGrenade(ActiveGrenade grenade)
        {
            Vector3 center = grenade.Instance.transform.position;
            float radius = grenade.Definition.RangeOrRadiusMeters;

            if (grenade.Definition.Damage > 0f)
            {
                Collider[] hits = Physics.OverlapSphere(center, radius);
                var damagedBots = new HashSet<BotCombatant>();
                for (int i = 0; i < hits.Length; i++)
                {
                    var bot = hits[i].GetComponentInParent<BotCombatant>();
                    if (bot != null && damagedBots.Add(bot))
                    {
                        float dist = Vector3.Distance(center, bot.transform.position);
                        float falloff = Mathf.Clamp01(1f - dist / Mathf.Max(0.1f, radius));
                        bot.ApplyDamage(grenade.Definition.Damage * Mathf.Max(0.25f, falloff), true);
                    }
                }
            }

            Color vfxColor = grenade.Definition.Id == "gren_veil_canister"
                ? new Color(0.7f, 0.78f, 0.85f, 0.6f)
                : new Color(1f, 0.48f, 0.15f, 0.8f);
            SpawnTransientMarker("GrenadeDetonationVfx", center, radius * 0.65f, vfxColor, 0.35f);
        }

        private void UpdateTacticals()
        {
            for (int i = _activeTacticals.Count - 1; i >= 0; i--)
            {
                ActiveTactical t = _activeTacticals[i];
                if (t.Instance == null)
                {
                    _activeTacticals.RemoveAt(i);
                    continue;
                }

                if (t.IsHovering)
                {
                    Vector3 pos = t.Instance.transform.position;
                    pos.y = t.BaseY + Mathf.Sin(Time.time * 3f) * 0.12f;
                    t.Instance.transform.position = pos;
                    t.Instance.transform.Rotate(0f, 45f * Time.deltaTime, 0f);
                }

                t.RemainingDuration -= Time.deltaTime;
                if (t.RemainingDuration <= 0f)
                {
                    Destroy(t.Instance);
                    _activeTacticals.RemoveAt(i);
                }
            }
        }

        private static void SpawnTransientMarker(string name, Vector3 position, float diameter, Color color, float lifetimeSec)
        {
            GameObject marker = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            marker.name = name;
            marker.transform.position = position;
            marker.transform.localScale = Vector3.one * diameter;
            if (marker.TryGetComponent(out Collider col))
            {
                col.enabled = false;
            }
            if (marker.TryGetComponent(out Renderer renderer))
            {
                var mat = new Material(Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard"));
                mat.color = color;
                renderer.sharedMaterial = mat;
            }
            Destroy(marker, lifetimeSec);
        }
    }
}
