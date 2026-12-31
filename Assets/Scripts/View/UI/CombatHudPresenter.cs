using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace VanguardBreach.View.UI
{
    /// <summary>
    /// Snapshot of live combat HUD values fed from runtime controllers (zero mock numbers).
    /// </summary>
    public readonly struct CombatHudSnapshot
    {
        public float Health { get; }
        public float MaxHealth { get; }
        public float Armour { get; }
        public float MaxArmour { get; }
        public string WeaponName { get; }
        public int CurrentAmmo { get; }
        public int ClipSize { get; }
        public bool IsReloading { get; }
        public float ReloadProgress { get; }
        public float ReloadRemainingSec { get; }

        public string MeleeName { get; }
        public float MeleeCooldownRemaining { get; }
        public float MeleeMaxCooldown { get; }

        public string GrenadeName { get; }
        public int GrenadeCharges { get; }
        public int GrenadeMaxCharges { get; }
        public float GrenadeCooldownRemaining { get; }
        public float GrenadeMaxCooldown { get; }

        public string TacticalName { get; }
        public int TacticalCharges { get; }
        public int TacticalMaxCharges { get; }
        public float TacticalCooldownRemaining { get; }
        public float TacticalMaxCooldown { get; }

        public float GrappleCooldownRemaining { get; }
        public float GrappleMaxCooldown { get; }
        public int BlinkCharges { get; }
        public int BlinkMaxCharges { get; }
        public float BlinkRechargeRemaining { get; }
        public float BlinkRechargeDuration { get; }
        public float JetFuel { get; }
        public float MaxJetFuel { get; }

        public CombatHudSnapshot(
            float health,
            float maxHealth,
            float armour,
            float maxArmour,
            string weaponName,
            int currentAmmo,
            int clipSize,
            bool isReloading,
            float reloadProgress,
            float reloadRemainingSec,
            string meleeName,
            float meleeCooldownRemaining,
            float meleeMaxCooldown,
            string grenadeName,
            int grenadeCharges,
            int grenadeMaxCharges,
            float grenadeCooldownRemaining,
            float grenadeMaxCooldown,
            string tacticalName,
            int tacticalCharges,
            int tacticalMaxCharges,
            float tacticalCooldownRemaining,
            float tacticalMaxCooldown,
            float grappleCooldownRemaining = 0f,
            float grappleMaxCooldown = 3f,
            int blinkCharges = 2,
            int blinkMaxCharges = 2,
            float blinkRechargeRemaining = 0f,
            float blinkRechargeDuration = 4.5f,
            float jetFuel = 100f,
            float maxJetFuel = 100f)
        {
            Health = health;
            MaxHealth = maxHealth;
            Armour = armour;
            MaxArmour = maxArmour;
            WeaponName = weaponName ?? string.Empty;
            CurrentAmmo = currentAmmo;
            ClipSize = clipSize;
            IsReloading = isReloading;
            ReloadProgress = reloadProgress;
            ReloadRemainingSec = reloadRemainingSec;
            MeleeName = meleeName ?? string.Empty;
            MeleeCooldownRemaining = meleeCooldownRemaining;
            MeleeMaxCooldown = meleeMaxCooldown;
            GrenadeName = grenadeName ?? string.Empty;
            GrenadeCharges = grenadeCharges;
            GrenadeMaxCharges = grenadeMaxCharges;
            GrenadeCooldownRemaining = grenadeCooldownRemaining;
            GrenadeMaxCooldown = grenadeMaxCooldown;
            TacticalName = tacticalName ?? string.Empty;
            TacticalCharges = tacticalCharges;
            TacticalMaxCharges = tacticalMaxCharges;
            TacticalCooldownRemaining = tacticalCooldownRemaining;
            TacticalMaxCooldown = tacticalMaxCooldown;
            GrappleCooldownRemaining = grappleCooldownRemaining;
            GrappleMaxCooldown = grappleMaxCooldown;
            BlinkCharges = blinkCharges;
            BlinkMaxCharges = blinkMaxCharges;
            BlinkRechargeRemaining = blinkRechargeRemaining;
            BlinkRechargeDuration = blinkRechargeDuration;
            JetFuel = jetFuel;
            MaxJetFuel = maxJetFuel;
        }
    }

    public enum HudWarningLevel
    {
        Normal = 0,
        Warning = 1,
        Critical = 2
    }

    /// <summary>
    /// Pure formatting helpers for the upgraded Combat HUD (HP, Armour, Ammo/Reload, Equipment/Ability Cooldowns).
    /// </summary>
    public static class CombatHudFormatter
    {
        public const float HealthWarningRatio = 0.50f;
        public const float HealthCriticalRatio = 0.30f;
        public const float AmmoLowRatio = 0.25f;

        /// <summary>
        /// Safely normalizes current/max into [0, 1], returning 0 for non-positive max or non-finite values.
        /// </summary>
        public static float ClampRatio(float current, float max)
        {
            if (float.IsNaN(current) || float.IsInfinity(current) ||
                float.IsNaN(max) || float.IsInfinity(max) || max <= 0.01f)
            {
                return 0f;
            }

            return Mathf.Clamp01(current / max);
        }

        public static HudWarningLevel EvaluateHealthWarning(float current, float max)
        {
            float ratio = ClampRatio(current, max);
            if (ratio <= HealthCriticalRatio)
            {
                return HudWarningLevel.Critical;
            }

            return ratio <= HealthWarningRatio ? HudWarningLevel.Warning : HudWarningLevel.Normal;
        }

        public static HudWarningLevel EvaluateAmmoWarning(int currentAmmo, int clipSize, bool isReloading)
        {
            if (isReloading)
            {
                return HudWarningLevel.Normal;
            }

            int clampedAmmo = Mathf.Max(0, currentAmmo);
            if (clampedAmmo == 0)
            {
                return HudWarningLevel.Critical;
            }

            float ratio = ClampRatio(clampedAmmo, Mathf.Max(1, clipSize));
            return ratio <= AmmoLowRatio ? HudWarningLevel.Warning : HudWarningLevel.Normal;
        }

        public static string FormatHealth(float current, float max)
        {
            float safeMax = IsFinite(max) ? Mathf.Max(0f, max) : 0f;
            float safeCur = IsFinite(current) ? Mathf.Clamp(current, 0f, safeMax) : 0f;
            int cur = Mathf.CeilToInt(safeCur);
            int cap = Mathf.CeilToInt(Mathf.Max(1f, safeMax));
            return $"HP {cur:000}/{cap:000}";
        }

        public static string FormatArmour(float current, float max)
        {
            float safeMax = IsFinite(max) ? Mathf.Max(0f, max) : 0f;
            float safeCur = IsFinite(current) ? Mathf.Clamp(current, 0f, safeMax) : 0f;
            int cur = Mathf.CeilToInt(safeCur);
            int cap = Mathf.CeilToInt(Mathf.Max(1f, safeMax));
            return $"ARMOUR {cur:00}/{cap:00}";
        }

        public static string FormatWeaponAmmo(string weaponName, int currentAmmo, int clipSize, bool isReloading, float reloadRemainingSec)
        {
            string name = string.IsNullOrWhiteSpace(weaponName) ? "WEAPON" : weaponName.ToUpperInvariant();
            if (isReloading)
            {
                float safeRemain = IsFinite(reloadRemainingSec) ? reloadRemainingSec : 0f;
                return safeRemain > 0.05f
                    ? $"{name}  |  RELOADING {safeRemain:0.0}s"
                    : $"{name}  |  RELOADING...";
            }

            int safeClip = Mathf.Max(1, clipSize);
            int safeAmmo = Mathf.Clamp(currentAmmo, 0, safeClip);
            return $"{name}  |  {safeAmmo}/{safeClip}";
        }

        public static string FormatCooldown(float remainingSec)
        {
            if (!IsFinite(remainingSec) || remainingSec <= 0.05f)
            {
                return "READY";
            }

            return $"{remainingSec:0.0}s";
        }

        public static string FormatEquipmentSlot(
            string keyLabel,
            string displayName,
            int remainingCharges,
            int maxCharges,
            float cooldownRemainingSec,
            bool showCharges = true)
        {
            string name = string.IsNullOrWhiteSpace(displayName) ? "NONE" : displayName.ToUpperInvariant();
            string status = FormatCooldown(cooldownRemainingSec);
            if (showCharges && maxCharges > 0)
            {
                return $"[{keyLabel}] {name}  x{Mathf.Max(0, remainingCharges)}  [{status}]";
            }

            return $"[{keyLabel}] {name}  [{status}]";
        }

        private static bool IsFinite(float value)
        {
            return !float.IsNaN(value) && !float.IsInfinity(value);
        }
    }

    /// <summary>
    /// Renders live HP bar, separate Armour/Ablative bar, Weapon/Ammo/Reload bar,
    /// and Equipment + Traversal ability cooldown slots on the match Canvas.
    /// </summary>
    public sealed class CombatHudView : MonoBehaviour
    {
        private static CombatHudView _activeInstance;
        public static bool HasActiveInstance => _activeInstance != null;

        private static readonly Color HealthNormalColor = new Color(0.18f, 0.90f, 0.72f, 0.95f);
        private static readonly Color HealthWarningColor = new Color(0.98f, 0.78f, 0.22f, 0.95f);
        private static readonly Color HealthLowColor = new Color(0.96f, 0.24f, 0.24f, 0.95f);
        private static readonly Color AmmoLowColor = new Color(0.98f, 0.72f, 0.18f, 0.98f);
        private static readonly Color AmmoEmptyColor = new Color(0.96f, 0.28f, 0.28f, 0.98f);
        private static readonly Color ArmourColor = new Color(0.98f, 0.72f, 0.18f, 0.95f);
        private static readonly Color ReloadColor = new Color(0.24f, 0.86f, 1.00f, 0.95f);
        private static readonly Color ReadyBarColor = new Color(0.22f, 0.92f, 0.56f, 0.92f);
        private static readonly Color CooldownBarColor = new Color(0.96f, 0.62f, 0.18f, 0.92f);
        private static readonly Color BarBgColor = new Color(0.06f, 0.10f, 0.15f, 0.85f);

        private TMP_Text _healthLabel;
        private Image _healthFill;
        private TMP_Text _armourLabel;
        private Image _armourFill;

        private TMP_Text _weaponAmmoLabel;
        private GameObject _reloadBarBg;
        private Image _reloadBarFill;

        private SlotWidget _meleeSlot;
        private SlotWidget _grenadeSlot;
        private SlotWidget _tacticalSlot;
        private SlotWidget _grappleSlot;
        private SlotWidget _blinkSlot;
        private SlotWidget _jetSlot;

        // Zero-alloc UI text caches
        private int _lastHpCur = -1;
        private int _lastHpMax = -1;
        private int _lastArmourCur = -1;
        private int _lastArmourMax = -1;
        private string _lastWeaponName;
        private int _lastAmmo = -1;
        private int _lastClip = -1;
        private bool _lastReloading;
        private int _lastReloadTenths = -1;
        private int _lastJetPct = -1;
        private int _lastBlinkCharges = -1;
        private int _lastBlinkMaxCharges = -1;
        private int _lastBlinkTenths = -1;
        private int _lastGrappleTenths = -1;

        private sealed class SlotWidget
        {
            public TMP_Text Label;
            public Image Fill;
            public string LastName;
            public int LastCharges = -1;
            public int LastMaxCharges = -1;
            public int LastCooldownTenths = -1;
        }

        public void Build(Transform canvasTransform)
        {
            if (canvasTransform == null) return;
            _activeInstance = this;

            // Bottom-left: Health & Armour stack (above safe margin, clear of left thumbstick)
            var vitalsRoot = CreatePanel(canvasTransform, "VitalsHudPanel", new Vector2(0.025f, 0.16f), new Vector2(300f, 82f), new Vector2(0f, 0.5f));
            _healthLabel = CreateLabel(vitalsRoot, "HpLabel", new Vector2(0f, 24f), new Vector2(280f, 22f), 16f, TextAlignmentOptions.Left, HealthNormalColor);
            _healthFill = CreateBar(vitalsRoot, "HpBar", new Vector2(0f, 6f), new Vector2(276f, 12f), HealthNormalColor);
            _armourLabel = CreateLabel(vitalsRoot, "ArmourLabel", new Vector2(0f, -14f), new Vector2(280f, 20f), 14f, TextAlignmentOptions.Left, ArmourColor);
            _armourFill = CreateBar(vitalsRoot, "ArmourBar", new Vector2(0f, -30f), new Vector2(276f, 10f), ArmourColor);

            // Bottom-right: Weapon & Ammo readout + Reload bar
            var weaponRoot = CreatePanel(canvasTransform, "WeaponAmmoHudPanel", new Vector2(0.84f, 0.16f), new Vector2(340f, 64f));
            _weaponAmmoLabel = CreateLabel(weaponRoot, "WeaponAmmoLabel", new Vector2(0f, 10f), new Vector2(320f, 26f), 17f, TextAlignmentOptions.Right, Color.white);
            _reloadBarFill = CreateBar(weaponRoot, "ReloadProgressBar", new Vector2(0f, -16f), new Vector2(316f, 8f), ReloadColor);
            _reloadBarBg = _reloadBarFill.transform.parent.gameObject;
            _reloadBarBg.SetActive(false);

            // Bottom-center-right: Compact Equipment & Traversal Cooldown strip (does not overlap center crosshair or touch fire buttons)
            var equipRoot = CreatePanel(canvasTransform, "EquipmentCooldownPanel", new Vector2(0.50f, 0.055f), new Vector2(680f, 76f));
            _meleeSlot = CreateCooldownSlot(equipRoot, "MeleeSlot", new Vector2(-220f, 18f), new Vector2(210f, 28f));
            _grenadeSlot = CreateCooldownSlot(equipRoot, "GrenadeSlot", new Vector2(0f, 18f), new Vector2(210f, 28f));
            _tacticalSlot = CreateCooldownSlot(equipRoot, "TacticalSlot", new Vector2(220f, 18f), new Vector2(210f, 28f));
            _grappleSlot = CreateCooldownSlot(equipRoot, "GrappleSlot", new Vector2(-220f, -18f), new Vector2(210f, 28f));
            _blinkSlot = CreateCooldownSlot(equipRoot, "BlinkSlot", new Vector2(0f, -18f), new Vector2(210f, 28f));
            _jetSlot = CreateCooldownSlot(equipRoot, "JetSlot", new Vector2(220f, -18f), new Vector2(210f, 28f));
        }

        private void OnDestroy()
        {
            if (_activeInstance == this)
            {
                _activeInstance = null;
            }
        }

        public void Apply(in CombatHudSnapshot snap)
        {
            // HP (cached text updates + warning/critical thresholds)
            float hpRatio = CombatHudFormatter.ClampRatio(snap.Health, snap.MaxHealth);
            HudWarningLevel hpWarning = CombatHudFormatter.EvaluateHealthWarning(snap.Health, snap.MaxHealth);
            Color hpColor = hpWarning == HudWarningLevel.Critical
                ? HealthLowColor
                : (hpWarning == HudWarningLevel.Warning ? HealthWarningColor : HealthNormalColor);

            int hpCur = Mathf.CeilToInt(float.IsNaN(snap.Health) || float.IsInfinity(snap.Health) ? 0f : Mathf.Clamp(snap.Health, 0f, Mathf.Max(0f, snap.MaxHealth)));
            int hpMax = Mathf.CeilToInt(float.IsNaN(snap.MaxHealth) || float.IsInfinity(snap.MaxHealth) ? 1f : Mathf.Max(1f, snap.MaxHealth));
            if (_healthLabel != null)
            {
                if (hpCur != _lastHpCur || hpMax != _lastHpMax)
                {
                    _lastHpCur = hpCur;
                    _lastHpMax = hpMax;
                    _healthLabel.text = CombatHudFormatter.FormatHealth(snap.Health, snap.MaxHealth);
                }
                _healthLabel.color = hpColor;
            }
            if (_healthFill != null)
            {
                _healthFill.rectTransform.anchorMax = new Vector2(hpRatio, 1f);
                _healthFill.color = hpColor;
            }

            // Armour / Ablative (cached text updates)
            float arRatio = CombatHudFormatter.ClampRatio(snap.Armour, snap.MaxArmour);
            int arCur = Mathf.CeilToInt(float.IsNaN(snap.Armour) || float.IsInfinity(snap.Armour) ? 0f : Mathf.Clamp(snap.Armour, 0f, Mathf.Max(0f, snap.MaxArmour)));
            int arMax = Mathf.CeilToInt(float.IsNaN(snap.MaxArmour) || float.IsInfinity(snap.MaxArmour) ? 1f : Mathf.Max(1f, snap.MaxArmour));
            if (_armourLabel != null && (arCur != _lastArmourCur || arMax != _lastArmourMax))
            {
                _lastArmourCur = arCur;
                _lastArmourMax = arMax;
                _armourLabel.text = CombatHudFormatter.FormatArmour(snap.Armour, snap.MaxArmour);
            }
            if (_armourFill != null)
            {
                _armourFill.rectTransform.anchorMax = new Vector2(arRatio, 1f);
            }

            // Weapon & Ammo / Reload (cached text updates + low-ammo warning color)
            int reloadTenths = ToCooldownTenths(snap.ReloadRemainingSec);
            if (_weaponAmmoLabel != null)
            {
                if (_lastWeaponName != snap.WeaponName ||
                    _lastAmmo != snap.CurrentAmmo ||
                    _lastClip != snap.ClipSize ||
                    _lastReloading != snap.IsReloading ||
                    (snap.IsReloading && _lastReloadTenths != reloadTenths))
                {
                    _lastWeaponName = snap.WeaponName;
                    _lastAmmo = snap.CurrentAmmo;
                    _lastClip = snap.ClipSize;
                    _lastReloading = snap.IsReloading;
                    _lastReloadTenths = reloadTenths;
                    _weaponAmmoLabel.text = CombatHudFormatter.FormatWeaponAmmo(
                        snap.WeaponName, snap.CurrentAmmo, snap.ClipSize, snap.IsReloading, snap.ReloadRemainingSec);
                }

                HudWarningLevel ammoWarning = CombatHudFormatter.EvaluateAmmoWarning(snap.CurrentAmmo, snap.ClipSize, snap.IsReloading);
                _weaponAmmoLabel.color = ammoWarning == HudWarningLevel.Critical
                    ? AmmoEmptyColor
                    : (ammoWarning == HudWarningLevel.Warning ? AmmoLowColor : Color.white);
            }
            if (_reloadBarBg != null && _reloadBarFill != null)
            {
                _reloadBarBg.SetActive(snap.IsReloading);
                if (snap.IsReloading)
                {
                    float progress = float.IsNaN(snap.ReloadProgress) || float.IsInfinity(snap.ReloadProgress)
                        ? 0f
                        : Mathf.Clamp01(snap.ReloadProgress);
                    _reloadBarFill.rectTransform.anchorMax = new Vector2(progress, 1f);
                }
            }

            // Equipment cooldowns (cached text updates)
            UpdateEquipmentSlot(_meleeSlot, "V", snap.MeleeName, 1, 1, snap.MeleeCooldownRemaining, snap.MeleeMaxCooldown, showCharges: false);
            UpdateEquipmentSlot(_grenadeSlot, "G", snap.GrenadeName, snap.GrenadeCharges, snap.GrenadeMaxCharges, snap.GrenadeCooldownRemaining, snap.GrenadeMaxCooldown, showCharges: true);
            UpdateEquipmentSlot(_tacticalSlot, "E", snap.TacticalName, snap.TacticalCharges, snap.TacticalMaxCharges, snap.TacticalCooldownRemaining, snap.TacticalMaxCooldown, showCharges: true);

            // Traversal abilities (cached text updates)
            int grappleTenths = ToCooldownTenths(snap.GrappleCooldownRemaining);
            if (_grappleSlot != null && grappleTenths != _lastGrappleTenths)
            {
                _lastGrappleTenths = grappleTenths;
                if (_grappleSlot.Label != null)
                {
                    _grappleSlot.Label.text = $"[C] GRAPPLE [{CombatHudFormatter.FormatCooldown(snap.GrappleCooldownRemaining)}]";
                }
            }
            UpdateSlotBar(_grappleSlot, snap.GrappleCooldownRemaining, snap.GrappleMaxCooldown);

            int blinkTenths = ToCooldownTenths(snap.BlinkRechargeRemaining);
            if (_blinkSlot != null && (blinkTenths != _lastBlinkTenths || snap.BlinkCharges != _lastBlinkCharges || snap.BlinkMaxCharges != _lastBlinkMaxCharges))
            {
                _lastBlinkTenths = blinkTenths;
                _lastBlinkCharges = snap.BlinkCharges;
                _lastBlinkMaxCharges = snap.BlinkMaxCharges;
                if (_blinkSlot.Label != null)
                {
                    _blinkSlot.Label.text = $"[X] BLINK x{Mathf.Max(0, snap.BlinkCharges)}/{Mathf.Max(0, snap.BlinkMaxCharges)} [{CombatHudFormatter.FormatCooldown(snap.BlinkRechargeRemaining)}]";
                }
            }
            UpdateSlotBar(_blinkSlot, snap.BlinkRechargeRemaining, snap.BlinkRechargeDuration);

            float jetRatio = CombatHudFormatter.ClampRatio(snap.JetFuel, snap.MaxJetFuel);
            int jetPct = Mathf.RoundToInt(jetRatio * 100f);
            if (_jetSlot != null)
            {
                if (_jetSlot.Label != null && jetPct != _lastJetPct)
                {
                    _lastJetPct = jetPct;
                    _jetSlot.Label.text = $"[SPACE] JETPACK {jetPct}%";
                }
                if (_jetSlot.Fill != null)
                {
                    _jetSlot.Fill.rectTransform.anchorMax = new Vector2(jetRatio, 1f);
                    _jetSlot.Fill.color = ReloadColor;
                }
            }
        }

        private static int ToCooldownTenths(float remainingSec)
        {
            if (float.IsNaN(remainingSec) || float.IsInfinity(remainingSec) || remainingSec <= 0.05f)
            {
                return 0;
            }

            return Mathf.CeilToInt(remainingSec * 10f);
        }

        private static void UpdateEquipmentSlot(
            SlotWidget slot,
            string keyLabel,
            string displayName,
            int remainingCharges,
            int maxCharges,
            float cooldownRemaining,
            float maxCooldown,
            bool showCharges)
        {
            if (slot == null) return;
            int tenths = ToCooldownTenths(cooldownRemaining);
            if (slot.Label != null &&
                (slot.LastName != displayName ||
                 slot.LastCharges != remainingCharges ||
                 slot.LastMaxCharges != maxCharges ||
                 slot.LastCooldownTenths != tenths))
            {
                slot.LastName = displayName;
                slot.LastCharges = remainingCharges;
                slot.LastMaxCharges = maxCharges;
                slot.LastCooldownTenths = tenths;
                slot.Label.text = CombatHudFormatter.FormatEquipmentSlot(
                    keyLabel, displayName, remainingCharges, maxCharges, cooldownRemaining, showCharges);
            }

            UpdateSlotBar(slot, cooldownRemaining, maxCooldown);
        }

        private static void UpdateSlotBar(SlotWidget slot, float cooldownRemaining, float maxCooldown)
        {
            if (slot == null || slot.Fill == null) return;
            bool onCooldown = !float.IsNaN(cooldownRemaining) && !float.IsInfinity(cooldownRemaining) && cooldownRemaining > 0.05f;
            float fill = onCooldown
                ? Mathf.Clamp01(1f - (cooldownRemaining / Mathf.Max(0.01f, maxCooldown)))
                : 1f;
            slot.Fill.rectTransform.anchorMax = new Vector2(fill, 1f);
            slot.Fill.color = onCooldown ? CooldownBarColor : ReadyBarColor;
        }

        private static RectTransform CreatePanel(Transform parent, string name, Vector2 anchor, Vector2 size, Vector2? pivot = null)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var img = go.GetComponent<Image>();
            img.color = new Color(0.03f, 0.06f, 0.10f, 0.58f);
            img.raycastTarget = false;
            var rt = img.rectTransform;
            rt.anchorMin = anchor;
            rt.anchorMax = anchor;
            if (pivot.HasValue)
            {
                rt.pivot = pivot.Value;
            }
            rt.sizeDelta = size;
            return rt;
        }

        private static TMP_Text CreateLabel(Transform parent, string name, Vector2 pos, Vector2 size, float fontSize, TextAlignmentOptions align, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            var txt = go.GetComponent<TextMeshProUGUI>();
            txt.fontSize = fontSize;
            txt.alignment = align;
            txt.color = color;
            txt.raycastTarget = false;
            return txt;
        }

        private static Image CreateBar(Transform parent, string name, Vector2 pos, Vector2 size, Color fillColor)
        {
            var bgGo = new GameObject(name + "_Bg", typeof(RectTransform), typeof(Image));
            bgGo.transform.SetParent(parent, false);
            var bg = bgGo.GetComponent<Image>();
            bg.color = BarBgColor;
            bg.raycastTarget = false;
            var bgRt = bg.rectTransform;
            bgRt.anchorMin = bgRt.anchorMax = new Vector2(0.5f, 0.5f);
            bgRt.anchoredPosition = pos;
            bgRt.sizeDelta = size;

            var fillGo = new GameObject(name + "_Fill", typeof(RectTransform), typeof(Image));
            fillGo.transform.SetParent(bgGo.transform, false);
            var fill = fillGo.GetComponent<Image>();
            fill.color = fillColor;
            fill.raycastTarget = false;
            var fillRt = fill.rectTransform;
            fillRt.anchorMin = Vector2.zero;
            fillRt.anchorMax = Vector2.one;
            fillRt.offsetMin = new Vector2(1f, 1f);
            fillRt.offsetMax = new Vector2(-1f, -1f);
            return fill;
        }

        private static SlotWidget CreateCooldownSlot(Transform parent, string name, Vector2 pos, Vector2 size)
        {
            var label = CreateLabel(parent, name + "_Label", new Vector2(pos.x, pos.y + 6f), new Vector2(size.x, 16f), 11f, TextAlignmentOptions.Left, Color.white);
            var fill = CreateBar(parent, name + "_Bar", new Vector2(pos.x, pos.y - 6f), new Vector2(size.x, 5f), ReadyBarColor);
            return new SlotWidget { Label = label, Fill = fill };
        }
    }
}
