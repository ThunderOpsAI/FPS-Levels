using System;
using FPS.Core.Story;
using UnityEngine;
using UnityEngine.InputSystem;
using VanguardBreach.View.Art;

namespace VanguardBreach.View.Integration
{
    /// <summary>
    /// Substation Generator objective actor for Story Level 3 ("Iron Spire: Hard Landing").
    /// Built around Props/prop_generator with a high-contrast energy core that shifts visual state
    /// at >=60% (cyan), <60% (amber), <=25% (critical red + sparks), and 0% (offline dark + smoke).
    /// </summary>
    public sealed class Level3GeneratorActor : MonoBehaviour
    {
        public const float DefaultMaxHealth = Level3IronSpireState.GeneratorMaxHealth;

        [SerializeField] private Level3GeneratorId generatorId;
        [SerializeField] private float maxHealth = DefaultMaxHealth;

        private float _health;
        private bool _isDestroyed;
        private Renderer _coreRenderer;
        private Material _coreMaterial;
        private GameObject _criticalSparkVfx;
        private GameObject _destroyedSmokeVfx;
        private Action<Level3GeneratorActor, float> _onDamaged;
        private Action<Level3GeneratorActor> _onDestroyed;

        public Level3GeneratorId GeneratorId => generatorId;
        public float Health => _health;
        public float MaxHealth => maxHealth;
        public float HealthPercent => maxHealth > 0f ? _health / maxHealth : 0f;
        public bool IsDestroyed => _isDestroyed;

        public void Initialize(
            Level3GeneratorId id,
            float initialMaxHealth = DefaultMaxHealth,
            Action<Level3GeneratorActor, float> onDamaged = null,
            Action<Level3GeneratorActor> onDestroyed = null)
        {
            generatorId = id;
            maxHealth = Mathf.Max(1f, initialMaxHealth);
            _health = maxHealth;
            _isDestroyed = false;
            _onDamaged = onDamaged;
            _onDestroyed = onDestroyed;

            BoxCollider col = GetComponent<BoxCollider>();
            if (col == null)
            {
                col = gameObject.AddComponent<BoxCollider>();
            }
            col.enabled = true;
            col.center = new Vector3(0f, 1.5f, 0f);
            col.size = new Vector3(2.8f, 3.0f, 2.8f);

            Transform core = transform.Find("GeneratorEnergyCore");
            _coreRenderer = core != null ? core.GetComponent<Renderer>() : GetComponentInChildren<Renderer>();
            if (_coreRenderer != null)
            {
                _coreMaterial = new Material(TacticalShaderIds.FindUrpUnlitShader())
                {
                    name = $"L3_GeneratorCoreMat_{id}"
                };
                _coreRenderer.sharedMaterial = _coreMaterial;
            }

            RefreshVisualState();
        }

        public void SetCallbacks(
            Action<Level3GeneratorActor, float> onDamaged,
            Action<Level3GeneratorActor> onDestroyed)
        {
            _onDamaged = onDamaged;
            _onDestroyed = onDestroyed;
        }

        public void ApplyDamage(float damage)
        {
            if (_isDestroyed || damage <= 0f)
            {
                return;
            }

            _health = Mathf.Max(0f, _health - damage);
            _onDamaged?.Invoke(this, damage);

            if (_health <= 0f)
            {
                _isDestroyed = true;
                RefreshVisualState();
                SpawnDestroyedSmokeVfx();
                _onDestroyed?.Invoke(this);
                return;
            }

            RefreshVisualState();
            if (HealthPercent <= 0.25f)
            {
                SpawnCriticalSparkVfx();
            }
        }

        public void RestoreHealth(float targetHealth)
        {
            _health = Mathf.Clamp(targetHealth, 0f, maxHealth);
            _isDestroyed = _health <= 0f;
            if (!_isDestroyed && _destroyedSmokeVfx != null)
            {
                if (Application.isPlaying)
                {
                    Destroy(_destroyedSmokeVfx);
                }
                else
                {
                    DestroyImmediate(_destroyedSmokeVfx);
                }
                _destroyedSmokeVfx = null;
            }
            if (HealthPercent > 0.25f && _criticalSparkVfx != null)
            {
                if (Application.isPlaying)
                {
                    Destroy(_criticalSparkVfx);
                }
                else
                {
                    DestroyImmediate(_criticalSparkVfx);
                }
                _criticalSparkVfx = null;
            }
            RefreshVisualState();
        }

        private void RefreshVisualState()
        {
            if (_coreMaterial == null)
            {
                return;
            }

            float pct = HealthPercent;
            Color color;
            if (_isDestroyed || pct <= 0f)
            {
                color = new Color(0.14f, 0.14f, 0.16f, 1f); // Offline dark
            }
            else if (pct <= 0.25f)
            {
                color = new Color(1.0f, 0.16f, 0.12f, 1f); // Critical red
            }
            else if (pct < Level3IronSpireState.SideObjectiveMinIntegrityRatio)
            {
                color = new Color(1.0f, 0.62f, 0.12f, 1f); // Degraded amber
            }
            else
            {
                color = new Color(0.16f, 0.94f, 0.96f, 1f); // Nominal cyan/teal
            }

            _coreMaterial.color = color;
            if (_coreMaterial.HasProperty(TacticalShaderIds.BaseColor))
            {
                _coreMaterial.SetColor(TacticalShaderIds.BaseColor, color);
            }
        }

        private void SpawnCriticalSparkVfx()
        {
            if (_criticalSparkVfx != null)
            {
                return;
            }

            Material sparkMat = Resources.Load<Material>("VFX/M_vfx_spark");
            if (sparkMat == null)
            {
                return;
            }

            _criticalSparkVfx = new GameObject("GeneratorCriticalSparks");
            _criticalSparkVfx.transform.SetParent(transform, false);
            _criticalSparkVfx.transform.localPosition = new Vector3(0f, 1.8f, 0f);
            _criticalSparkVfx.transform.localRotation = Quaternion.identity;

            var ps = _criticalSparkVfx.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.loop = true;
            main.startLifetime = 0.4f;
            main.startSpeed = 4.0f;
            main.startSize = 0.22f;
            main.startColor = new Color(1.0f, 0.48f, 0.14f, 1f);
            var emission = ps.emission;
            emission.rateOverTime = 12f;
            ps.GetComponent<ParticleSystemRenderer>().sharedMaterial = sparkMat;
        }

        private void SpawnDestroyedSmokeVfx()
        {
            if (_destroyedSmokeVfx != null)
            {
                return;
            }

            Material smokeMat = Resources.Load<Material>("VFX/M_vfx_smoke_puff");
            if (smokeMat == null)
            {
                return;
            }

            _destroyedSmokeVfx = new GameObject("GeneratorDestroyedSmoke");
            _destroyedSmokeVfx.transform.SetParent(transform, false);
            _destroyedSmokeVfx.transform.localPosition = new Vector3(0f, 2.0f, 0f);
            _destroyedSmokeVfx.transform.localRotation = Quaternion.identity;

            var ps = _destroyedSmokeVfx.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.loop = true;
            main.startLifetime = 1.8f;
            main.startSpeed = 1.4f;
            main.startSize = 1.3f;
            main.startColor = new Color(0.18f, 0.16f, 0.16f, 0.72f);
            var emission = ps.emission;
            emission.rateOverTime = 7f;
            ps.GetComponent<ParticleSystemRenderer>().sharedMaterial = smokeMat;
        }
    }

    /// <summary>
    /// Interactable [F] Reinforcement Beacon & Inter-Round Mod Station terminal in Substation Bastion.
    /// Starts Bastion wave defense when interacted initially, then opens Mod/Armoury upgrades during
    /// inter-round windows between waves 1->2 and 2->3.
    /// </summary>
    public sealed class Level3BeaconTerminalActor : MonoBehaviour
    {
        [SerializeField] private float interactRadius = 5.2f;
        [SerializeField] private string promptLabel = "[F] ACTIVATE REINFORCEMENT BEACON";

        private bool _isInteractable = true;
        private bool _isModWindowMode;
        private Renderer _statusRenderer;
        private Material _statusMaterial;
        private Action<Level3BeaconTerminalActor> _onInteract;

        public float InteractRadius => interactRadius;
        public string PromptLabel => promptLabel;
        public bool IsInteractable => _isInteractable;
        public bool IsModWindowMode => _isModWindowMode;

        public void Initialize(
            float radius = 5.2f,
            bool startInteractable = true,
            Action<Level3BeaconTerminalActor> onInteract = null)
        {
            interactRadius = Mathf.Max(2f, radius);
            _isInteractable = startInteractable;
            _isModWindowMode = false;
            _onInteract = onInteract;

            Transform strip = transform.Find("BeaconHoloStrip");
            _statusRenderer = strip != null ? strip.GetComponent<Renderer>() : null;
            if (_statusRenderer != null)
            {
                _statusMaterial = new Material(TacticalShaderIds.FindUrpUnlitShader())
                {
                    name = "L3_BeaconHoloMat"
                };
                _statusRenderer.sharedMaterial = _statusMaterial;
            }

            RefreshVisual();
        }

        public void SetInteractCallback(Action<Level3BeaconTerminalActor> onInteract)
        {
            _onInteract = onInteract;
        }

        public void SetMode(bool modWindowMode, bool interactable, string customLabel = null)
        {
            _isModWindowMode = modWindowMode;
            _isInteractable = interactable;
            if (!string.IsNullOrWhiteSpace(customLabel))
            {
                promptLabel = customLabel;
            }
            else if (modWindowMode)
            {
                promptLabel = "[F] OPEN MOD STATION & RESUPPLY";
            }
            else
            {
                promptLabel = interactable ? "[F] ACTIVATE REINFORCEMENT BEACON" : "BEACON TRANSMITTING";
            }
            RefreshVisual();
        }

        public bool IsPlayerInRange(Transform playerTransform)
        {
            return playerTransform != null &&
                   Vector3.Distance(playerTransform.position, transform.position) <= interactRadius;
        }

        public bool TryInteract()
        {
            if (!_isInteractable)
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
            if (!_isInteractable || !interactTriggered)
            {
                return;
            }

            if (IsPlayerInRange(ArenaFirstPersonController.ActivePlayerTransform))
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
            if (!_isInteractable)
            {
                color = new Color(1.0f, 0.58f, 0.14f, 1f); // Amber transmitting / busy
            }
            else if (_isModWindowMode)
            {
                color = new Color(0.18f, 0.96f, 0.62f, 1f); // Emerald Mod window open
            }
            else
            {
                color = new Color(0.16f, 0.92f, 1.0f, 1f); // High-contrast cyan ready
            }

            _statusMaterial.color = color;
            if (_statusMaterial.HasProperty(TacticalShaderIds.BaseColor))
            {
                _statusMaterial.SetColor(TacticalShaderIds.BaseColor, color);
            }
        }
    }

    /// <summary>
    /// Simple proximity [F] Armoury Resupply Terminal for Level 3 (South Maintenance Conduit Tunnel).
    /// Allows health refill and live loadout adjustments before entering the Viaduct / Bastion.
    /// </summary>
    public sealed class Level3ResupplyTerminalActor : MonoBehaviour
    {
        [SerializeField] private float interactRadius = 4.5f;

        private bool _isUnlocked = true;
        private Action<Level3ResupplyTerminalActor> _onUse;

        public bool IsUnlocked => _isUnlocked;
        public float InteractRadius => interactRadius;
        public string PromptLabel => _isUnlocked ? "[F] RESUPPLY & LOADOUT" : "TERMINAL OFFLINE";

        public void Initialize(bool unlocked = true, float radius = 4.5f, Action<Level3ResupplyTerminalActor> onUse = null)
        {
            _isUnlocked = unlocked;
            interactRadius = Mathf.Max(2f, radius);
            _onUse = onUse;
        }

        public void SetUseCallback(Action<Level3ResupplyTerminalActor> onUse)
        {
            _onUse = onUse;
        }

        public bool IsPlayerInRange(Transform playerTransform)
        {
            return playerTransform != null &&
                   Vector3.Distance(playerTransform.position, transform.position) <= interactRadius;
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

            if (IsPlayerInRange(ArenaFirstPersonController.ActivePlayerTransform))
            {
                TryUse();
            }
        }
    }

    /// <summary>
    /// Twin-leaf Reinforcement Convoy Gate actor in Zone 5.
    /// Starts locked/sealed via its attached ArenaDoor until Wave 3 clears, then slides open,
    /// shifts its status strip to emerald, and allows extraction via proximity trigger.
    /// </summary>
    public sealed class Level3ConvoyGateActor : MonoBehaviour
    {
        [SerializeField] private float exitTriggerRadius = 6.0f;

        private ArenaDoor _door;
        private Renderer _statusRenderer;
        private Material _statusMaterial;
        private bool _isUnlocked;
        private bool _exitTriggered;
        private Action<Level3ConvoyGateActor> _onExitTriggered;

        public ArenaDoor Door => _door;
        public bool IsUnlocked => _isUnlocked;
        public bool ExitTriggered => _exitTriggered;
        public float ExitTriggerRadius => exitTriggerRadius;

        public void Initialize(
            ArenaDoor door,
            Renderer statusStripRenderer,
            float triggerRadius = 6.0f,
            Action<Level3ConvoyGateActor> onExitTriggered = null)
        {
            _door = door;
            _statusRenderer = statusStripRenderer;
            exitTriggerRadius = Mathf.Max(2f, triggerRadius);
            _onExitTriggered = onExitTriggered;
            _isUnlocked = false;
            _exitTriggered = false;

            if (_statusRenderer != null)
            {
                _statusMaterial = new Material(TacticalShaderIds.FindUrpUnlitShader())
                {
                    name = "L3_ConvoyGateStatusMat"
                };
                _statusRenderer.sharedMaterial = _statusMaterial;
            }

            if (_door != null)
            {
                _door.AutoOpen = false;
                _door.CloseAndSeal();
            }

            RefreshStatusColor();
        }

        public void SetExitCallback(Action<Level3ConvoyGateActor> onExitTriggered)
        {
            _onExitTriggered = onExitTriggered;
        }

        public void UnlockAndOpen()
        {
            if (_isUnlocked)
            {
                return;
            }

            _isUnlocked = true;
            if (_door != null)
            {
                _door.ResetSealState();
                _door.AutoOpen = true;
                _door.ToggleManual();
            }

            RefreshStatusColor();
        }

        public bool IsPlayerInExitZone(Transform playerTransform)
        {
            if (playerTransform == null)
            {
                return false;
            }

            return Vector3.Distance(playerTransform.position, transform.position + new Vector3(4.5f, 0f, 0f)) <= exitTriggerRadius;
        }

        public bool TryTriggerExit()
        {
            if (!_isUnlocked || _exitTriggered)
            {
                return false;
            }

            _exitTriggered = true;
            _onExitTriggered?.Invoke(this);
            return true;
        }

        private void Update()
        {
            if (!_isUnlocked || _exitTriggered)
            {
                return;
            }

            if (IsPlayerInExitZone(ArenaFirstPersonController.ActivePlayerTransform))
            {
                TryTriggerExit();
            }
        }

        private void RefreshStatusColor()
        {
            if (_statusMaterial == null)
            {
                return;
            }

            Color color = _isUnlocked
                ? new Color(0.18f, 0.96f, 0.54f, 1f) // Emerald open
                : new Color(1.0f, 0.24f, 0.16f, 1f); // Locked red/amber

            _statusMaterial.color = color;
            if (_statusMaterial.HasProperty(TacticalShaderIds.BaseColor))
            {
                _statusMaterial.SetColor(TacticalShaderIds.BaseColor, color);
            }
        }
    }
}
