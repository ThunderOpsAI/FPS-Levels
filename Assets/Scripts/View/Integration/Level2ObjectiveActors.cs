using System;
using FPS.Core.Story;
using UnityEngine;
using UnityEngine.InputSystem;
using VanguardBreach.View.Art;

namespace VanguardBreach.View.Integration
{
    /// <summary>
    /// Shootable/damageable Power Core actor for Level 2 Sector 2 (South Power Substation).
    /// Transitions from energized cyan/amber to spark/disabled dark state when destroyed.
    /// </summary>
    public sealed class Level2DestructibleCoreActor : MonoBehaviour
    {
        public const float DefaultMaxHealth = 140f;

        [SerializeField] private float maxHealth = DefaultMaxHealth;
        [SerializeField] private int coreIndex;

        private float _health;
        private bool _isDestroyed;
        private Renderer _coreRenderer;
        private Material _coreMaterial;
        private Action<Level2DestructibleCoreActor> _onDestroyed;

        public int CoreIndex => coreIndex;
        public float Health => _health;
        public float MaxHealth => maxHealth;
        public bool IsDestroyed => _isDestroyed;

        public void Initialize(int index, float initialHealth = DefaultMaxHealth, Action<Level2DestructibleCoreActor> onDestroyed = null)
        {
            coreIndex = index;
            maxHealth = Mathf.Max(1f, initialHealth);
            _health = maxHealth;
            _isDestroyed = false;
            _onDestroyed = onDestroyed;

            BoxCollider col = GetComponent<BoxCollider>();
            if (col == null)
            {
                col = gameObject.AddComponent<BoxCollider>();
            }

            col.enabled = true;
            col.center = new Vector3(0f, 1.4f, 0f);
            col.size = new Vector3(1.6f, 2.8f, 1.6f);

            Transform visual = transform.Find("PowerCoreEnergyCell");
            if (visual != null)
            {
                _coreRenderer = visual.GetComponent<Renderer>();
            }
            else
            {
                _coreRenderer = GetComponentInChildren<Renderer>();
            }

            if (_coreRenderer != null)
            {
                _coreMaterial = new Material(TacticalShaderIds.FindUrpUnlitShader()) { name = $"L2_PowerCoreMat_{index}" };
                SetCoreColor(new Color(1.0f, 0.45f, 0.12f, 1f));
                _coreRenderer.sharedMaterial = _coreMaterial;
            }
        }

        public void SetDestroyedCallback(Action<Level2DestructibleCoreActor> onDestroyed)
        {
            _onDestroyed = onDestroyed;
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
                _isDestroyed = true;
                SetCoreColor(new Color(0.16f, 0.18f, 0.22f, 1f));
                SpawnDestroyedVfx();
                _onDestroyed?.Invoke(this);
            }
            else if (_coreMaterial != null)
            {
                float ratio = _health / maxHealth;
                SetCoreColor(Color.Lerp(new Color(1f, 0.12f, 0.12f, 1f), new Color(1f, 0.45f, 0.12f, 1f), ratio));
            }
        }

        private void SetCoreColor(Color color)
        {
            if (_coreMaterial == null)
            {
                return;
            }

            _coreMaterial.color = color;
            if (_coreMaterial.HasProperty(TacticalShaderIds.BaseColor))
            {
                _coreMaterial.SetColor(TacticalShaderIds.BaseColor, color);
            }
        }

        private void SpawnDestroyedVfx()
        {
            var vfxRoot = new GameObject("PowerCoreDestroyedVfx");
            vfxRoot.transform.SetParent(transform, false);
            vfxRoot.transform.localPosition = new Vector3(0f, 1.4f, 0f);

            Material sparkMat = Resources.Load<Material>("VFX/M_vfx_spark");
            Material smokeMat = Resources.Load<Material>("VFX/M_vfx_smoke_puff");

            if (sparkMat != null)
            {
                var ps = vfxRoot.AddComponent<ParticleSystem>();
                var main = ps.main;
                main.loop = true;
                main.startLifetime = 0.45f;
                main.startSpeed = 4.2f;
                main.startSize = 0.2f;
                main.startColor = new Color(1f, 0.65f, 0.2f, 1f);
                var emission = ps.emission;
                emission.rateOverTime = 14f;
                var renderer = ps.GetComponent<ParticleSystemRenderer>();
                renderer.sharedMaterial = sparkMat;
            }

            if (smokeMat != null)
            {
                var smokeGo = new GameObject("SmokePuff");
                smokeGo.transform.SetParent(vfxRoot.transform, false);
                var ps = smokeGo.AddComponent<ParticleSystem>();
                var main = ps.main;
                main.loop = true;
                main.startLifetime = 1.6f;
                main.startSpeed = 1.3f;
                main.startSize = 1.1f;
                main.startColor = new Color(0.22f, 0.24f, 0.28f, 0.65f);
                var emission = ps.emission;
                emission.rateOverTime = 6f;
                var renderer = ps.GetComponent<ParticleSystemRenderer>();
                renderer.sharedMaterial = smokeMat;
            }
        }
    }

    public enum Level2InteractableKind
    {
        RelayJammer = 0,
        IntelServer = 1,
        ConvoyBeacon = 2,
        ExtractionLift = 3,
        LaunchClamp = 4
    }

    /// <summary>
    /// Proximity [F] interactable actor for Level 2 major objectives and the Orbital Extraction Lift.
    /// </summary>
    public sealed class Level2InteractableObjectiveActor : MonoBehaviour
    {
        [SerializeField] private Level2InteractableKind kind;
        [SerializeField] private float interactRadius = 4.5f;
        [SerializeField] private string promptLabel = "[F] INTERACT";

        private bool _isCompleted;
        private bool _isInteractable = true;
        private Renderer _statusRenderer;
        private Material _statusMaterial;
        private Action<Level2InteractableObjectiveActor> _onInteract;

        public Level2InteractableKind Kind => kind;
        public float InteractRadius => interactRadius;
        public string PromptLabel => promptLabel;
        public bool IsCompleted => _isCompleted;
        public bool IsInteractable => _isInteractable && !_isCompleted;

        public void Initialize(
            Level2InteractableKind interactableKind,
            string label,
            float radius = 4.5f,
            bool startInteractable = true,
            Action<Level2InteractableObjectiveActor> onInteract = null)
        {
            kind = interactableKind;
            promptLabel = string.IsNullOrWhiteSpace(label) ? "[F] INTERACT" : label;
            interactRadius = Mathf.Max(2f, radius);
            _isInteractable = startInteractable;
            _isCompleted = false;
            _onInteract = onInteract;

            Transform beacon = transform.Find("ObjectiveStatusBeacon");
            if (beacon != null)
            {
                _statusRenderer = beacon.GetComponent<Renderer>();
            }
            if (_statusRenderer != null)
            {
                _statusMaterial = new Material(TacticalShaderIds.FindUrpUnlitShader()) { name = $"L2_ObjBeacon_{interactableKind}" };
                _statusRenderer.sharedMaterial = _statusMaterial;
                RefreshVisual();
            }
        }

        public void SetInteractCallback(Action<Level2InteractableObjectiveActor> onInteract)
        {
            _onInteract = onInteract;
        }

        public void SetInteractable(bool interactable)
        {
            _isInteractable = interactable;
            RefreshVisual();
        }

        public void MarkCompleted()
        {
            _isCompleted = true;
            _isInteractable = false;
            RefreshVisual();
        }

        public bool IsPlayerInRange(Transform playerTransform)
        {
            if (playerTransform == null)
            {
                return false;
            }

            return Vector3.Distance(playerTransform.position, transform.position) <= interactRadius;
        }

        public bool TryInteract()
        {
            if (!IsInteractable)
            {
                return false;
            }

            _onInteract?.Invoke(this);
            return true;
        }

        private void Update()
        {
            bool interactTriggered = (Keyboard.current != null && Keyboard.current.fKey.wasPressedThisFrame)
                || ArenaTouchControls.WasInteractTriggeredThisFrame;
            if (!IsInteractable || !interactTriggered)
            {
                return;
            }

            Transform player = ArenaFirstPersonController.ActivePlayerTransform;
            if (IsPlayerInRange(player))
            {
                TryInteract();
            }
        }

        private void RefreshVisual()
        {
            if (_statusMaterial == null)
            {
                return;
            }

            Color color;
            if (_isCompleted)
            {
                color = new Color(0.18f, 0.96f, 0.54f, 1f); // Emerald done
            }
            else if (_isInteractable)
            {
                color = new Color(0.20f, 0.88f, 1.0f, 1f); // Cyan active
            }
            else
            {
                color = new Color(1.0f, 0.58f, 0.14f, 1f); // Amber locked
            }

            _statusMaterial.color = color;
            if (_statusMaterial.HasProperty(TacticalShaderIds.BaseColor))
            {
                _statusMaterial.SetColor(TacticalShaderIds.BaseColor, color);
            }
        }
    }

    /// <summary>
    /// Mid-mission Armoury Resupply Terminal actor.
    /// Starts locked (amber) until its paired Level 2 objective completes, then turns cyan and
    /// allows [F] to refill health/ammo and open ArmouryLoadoutOverlay live mid-mission.
    /// </summary>
    public sealed class Level2ResupplyTerminalActor : MonoBehaviour
    {
        [SerializeField] private Level2ObjectiveId linkedObjectiveId;
        [SerializeField] private float interactRadius = 4.5f;

        private bool _isUnlocked;
        private Renderer _statusRenderer;
        private Material _statusMaterial;
        private Action<Level2ResupplyTerminalActor> _onUse;

        public Level2ObjectiveId LinkedObjectiveId => linkedObjectiveId;
        public bool IsUnlocked => _isUnlocked;
        public float InteractRadius => interactRadius;
        public string PromptLabel => _isUnlocked ? "[F] RESUPPLY & LOADOUT" : "RESUPPLY LOCKED // COMPLETE SECTOR OBJECTIVE";

        public void Initialize(
            Level2ObjectiveId objectiveId,
            float radius = 4.5f,
            Action<Level2ResupplyTerminalActor> onUse = null)
        {
            linkedObjectiveId = objectiveId;
            interactRadius = Mathf.Max(2f, radius);
            _isUnlocked = false;
            _onUse = onUse;

            Transform beacon = transform.Find("TerminalStatusLight");
            if (beacon != null)
            {
                _statusRenderer = beacon.GetComponent<Renderer>();
            }
            if (_statusRenderer != null)
            {
                _statusMaterial = new Material(TacticalShaderIds.FindUrpUnlitShader()) { name = $"L2_ResupplyLight_{objectiveId}" };
                _statusRenderer.sharedMaterial = _statusMaterial;
                RefreshVisual();
            }
        }

        public void SetUseCallback(Action<Level2ResupplyTerminalActor> onUse)
        {
            _onUse = onUse;
        }

        public void Unlock()
        {
            if (_isUnlocked)
            {
                return;
            }

            _isUnlocked = true;
            RefreshVisual();
        }

        public bool IsPlayerInRange(Transform playerTransform)
        {
            if (playerTransform == null)
            {
                return false;
            }

            return Vector3.Distance(playerTransform.position, transform.position) <= interactRadius;
        }

        public bool TryUse()
        {
            if (!_isUnlocked)
            {
                return false;
            }

            _onUse?.Invoke(this);
            return true;
        }

        private void Update()
        {
            bool interactTriggered = (Keyboard.current != null && Keyboard.current.fKey.wasPressedThisFrame)
                || ArenaTouchControls.WasInteractTriggeredThisFrame;
            if (!_isUnlocked || !interactTriggered)
            {
                return;
            }

            Transform player = ArenaFirstPersonController.ActivePlayerTransform;
            if (IsPlayerInRange(player))
            {
                TryUse();
            }
        }

        private void RefreshVisual()
        {
            if (_statusMaterial == null)
            {
                return;
            }

            Color color = _isUnlocked
                ? new Color(0.16f, 0.92f, 1.0f, 1f)  // Cyan unlocked
                : new Color(1.0f, 0.52f, 0.12f, 1f); // Amber locked

            _statusMaterial.color = color;
            if (_statusMaterial.HasProperty(TacticalShaderIds.BaseColor))
            {
                _statusMaterial.SetColor(TacticalShaderIds.BaseColor, color);
            }
        }
    }

    /// <summary>
    /// Lightweight destructible cover barrier or explosive hazard barrel for Level 2 tactical depth.
    /// Kept separate from Level2DestructibleCoreActor so it never interferes with Power Core tracking.
    /// </summary>
    public sealed class Level2DestructiblePropActor : MonoBehaviour
    {
        [SerializeField] private float maxHealth = 60f;
        [SerializeField] private bool isExplosive;
        [SerializeField] private float blastRadius = 5.5f;
        [SerializeField] private float blastDamage = 75f;

        private float _health;
        private bool _isDestroyed;
        private Renderer _propRenderer;
        private Material _propMaterial;
        private Action<Level2DestructiblePropActor> _onDestroyed;

        public float Health => _health;
        public float MaxHealth => maxHealth;
        public bool IsExplosive => isExplosive;
        public bool IsDestroyed => _isDestroyed;
        public float BlastRadius => blastRadius;
        public float BlastDamage => blastDamage;

        public void SetDestroyedCallback(Action<Level2DestructiblePropActor> onDestroyed)
        {
            _onDestroyed = onDestroyed;
        }

        public void Initialize(float initialHealth, bool explosive, float radius = 5.5f, float damage = 75f, Action<Level2DestructiblePropActor> onDestroyed = null)
        {
            maxHealth = Mathf.Max(1f, initialHealth);
            _health = maxHealth;
            isExplosive = explosive;
            blastRadius = Mathf.Max(1f, radius);
            blastDamage = Mathf.Max(0f, damage);
            _isDestroyed = false;
            _onDestroyed = onDestroyed;

            _propRenderer = GetComponentInChildren<Renderer>();
            if (_propRenderer != null && isExplosive)
            {
                _propMaterial = new Material(TacticalShaderIds.FindUrpUnlitShader()) { name = $"L2_HazardBarrelMat_{gameObject.name}" };
                SetPropColor(new Color(0.92f, 0.24f, 0.14f, 1f));
                _propRenderer.sharedMaterial = _propMaterial;
            }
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
                _isDestroyed = true;
                if (TryGetComponent(out Collider c))
                {
                    c.enabled = false;
                }
                foreach (Collider childCol in GetComponentsInChildren<Collider>(true))
                {
                    childCol.enabled = false;
                }
                foreach (Renderer r in GetComponentsInChildren<Renderer>(true))
                {
                    r.enabled = false;
                }

                SpawnDestroyedVfx();
                _onDestroyed?.Invoke(this);
            }
            else if (isExplosive && _propMaterial != null)
            {
                float ratio = _health / maxHealth;
                SetPropColor(Color.Lerp(new Color(1f, 0.72f, 0.12f, 1f), new Color(0.92f, 0.24f, 0.14f, 1f), ratio));
            }
        }

        private void SetPropColor(Color color)
        {
            if (_propMaterial == null)
            {
                return;
            }

            _propMaterial.color = color;
            if (_propMaterial.HasProperty(TacticalShaderIds.BaseColor))
            {
                _propMaterial.SetColor(TacticalShaderIds.BaseColor, color);
            }
        }

        private void SpawnDestroyedVfx()
        {
            Material smokeMat = Resources.Load<Material>("VFX/M_vfx_smoke_puff");
            if (smokeMat == null)
            {
                return;
            }

            var vfxGo = new GameObject("PropDestroyedVfx");
            vfxGo.transform.SetParent(transform, false);
            vfxGo.transform.localPosition = new Vector3(0f, 0.7f, 0f);
            var ps = vfxGo.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.loop = false;
            main.startLifetime = isExplosive ? 1.1f : 0.65f;
            main.startSpeed = isExplosive ? 6.0f : 2.2f;
            main.startSize = isExplosive ? 1.8f : 0.85f;
            main.startColor = isExplosive ? new Color(1f, 0.42f, 0.12f, 0.9f) : new Color(0.32f, 0.34f, 0.38f, 0.7f);
            var emission = ps.emission;
            emission.rateOverTime = 0f;
            emission.SetBursts(new[] { new ParticleSystem.Burst(0f, isExplosive ? (short)18 : (short)8) });
            ps.GetComponent<ParticleSystemRenderer>().sharedMaterial = smokeMat;
        }
    }
}
