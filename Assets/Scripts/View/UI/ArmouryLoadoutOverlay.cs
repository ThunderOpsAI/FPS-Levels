using System;
using System.Collections.Generic;
using FPS.Core.Catalog;
using FPS.Core.Combat;
using FPS.Core.Meta;
using FPS.Core.Models;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace VanguardBreach.View.UI
{
    /// <summary>
    /// In-level Armoury Loadout overlay (Story Level 1 Phase C).
    /// Reads directly from DefaultCatalogRegistry with zero duplicated weapon tables,
    /// displays a live 3D rotating RenderTexture weapon preview with attachment mounts
    /// (auto-loading Resources/Attachments/&lt;id&gt; or color-coded proxy meshes), and invokes
    /// onDeploy to immediately start the Onslaught.
    /// </summary>
    public sealed class ArmouryLoadoutOverlay : MonoBehaviour
    {
        public readonly struct LoadoutSelection
        {
            public string PrimaryWeaponId { get; }
            public string SidearmWeaponId { get; }
            public string MeleeId { get; }
            public string GrenadeId { get; }
            public string TacticalId { get; }
            public IReadOnlyDictionary<AttachmentMountSlot, string> SelectedAttachmentIds { get; }

            public LoadoutSelection(
                string primaryWeaponId,
                string sidearmWeaponId,
                string meleeId,
                string grenadeId,
                string tacticalId,
                IReadOnlyDictionary<AttachmentMountSlot, string> selectedAttachmentIds = null)
            {
                PrimaryWeaponId = primaryWeaponId;
                SidearmWeaponId = sidearmWeaponId;
                MeleeId = meleeId;
                GrenadeId = grenadeId;
                TacticalId = tacticalId;
                SelectedAttachmentIds = selectedAttachmentIds;
            }
        }

        private sealed class PreviewDragHandler : MonoBehaviour, IDragHandler, IBeginDragHandler, IEndDragHandler
        {
            public Action<float> OnHorizontalDrag;
            public Action<bool> OnDraggingChanged;

            public void OnBeginDrag(PointerEventData eventData) => OnDraggingChanged?.Invoke(true);
            public void OnEndDrag(PointerEventData eventData) => OnDraggingChanged?.Invoke(false);
            public void OnDrag(PointerEventData eventData) => OnHorizontalDrag?.Invoke(eventData.delta.x);
        }

        private static readonly Vector3 PreviewStageOrigin = new Vector3(0f, -250f, 0f);
        private const int PreviewWidth = 512;
        private const int PreviewHeight = 384;
        private const float IdleSpinDegPerSec = 18f;

        private static readonly AttachmentMountSlot[] AllAttachmentSlots =
        {
            AttachmentMountSlot.Optic,
            AttachmentMountSlot.Barrel,
            AttachmentMountSlot.Grip,
            AttachmentMountSlot.Magazine,
            AttachmentMountSlot.Stock,
            AttachmentMountSlot.Signature
        };

        private DefaultCatalogRegistry _catalog;
        private GameObject _canvasGo;
        private GameObject _panelRoot;
        private Text _primaryLabel;
        private Text _sidearmLabel;
        private Text _meleeLabel;
        private Text _grenadeLabel;
        private Text _tacticalLabel;
        private Text _meleeStatsLabel;
        private Text _grenadeStatsLabel;
        private Text _tacticalStatsLabel;
        private Text _weaponStatsLabel;
        private Text _previewHeaderLabel;
        private RawImage _previewImage;

        private readonly Dictionary<AttachmentMountSlot, Text> _attachmentLabels = new Dictionary<AttachmentMountSlot, Text>();
        private readonly Dictionary<AttachmentMountSlot, Text> _attachmentDeltaLabels = new Dictionary<AttachmentMountSlot, Text>();
        private readonly Dictionary<AttachmentMountSlot, List<AttachmentPreviewOption>> _attachmentOptions = new Dictionary<AttachmentMountSlot, List<AttachmentPreviewOption>>();
        private readonly Dictionary<AttachmentMountSlot, int> _attachmentIndices = new Dictionary<AttachmentMountSlot, int>();

        private readonly List<string> _primaryIds = new List<string>();
        private readonly List<string> _sidearmIds = new List<string>();
        private readonly List<string> _meleeIds = new List<string>();
        private readonly List<string> _grenadeIds = new List<string>();
        private readonly List<string> _tacticalIds = new List<string>();

        private int _primaryIndex;
        private int _sidearmIndex;
        private int _meleeIndex;
        private int _grenadeIndex;
        private int _tacticalIndex;
        private bool _previewingSidearm;

        // 3D RenderTexture preview stage
        private GameObject _previewStageRoot;
        private Transform _previewPivot;
        private GameObject _previewWeaponInstance;
        private Camera _previewCamera;
        private RenderTexture _previewRt;
        private bool _isDraggingPreview;
        private float _previewYaw = 24f;
        private readonly Dictionary<AttachmentMountSlot, GameObject> _activeMountObjects = new Dictionary<AttachmentMountSlot, GameObject>();

        private Action<LoadoutSelection> _onDeploy;
        private bool _built;

        public bool IsVisible => _panelRoot != null && _panelRoot.activeSelf;
        public bool HasPreviewStage => _previewStageRoot != null && _previewCamera != null && _previewRt != null;
        public RenderTexture PreviewRenderTexture => _previewRt;
        public bool IsPreviewingSidearm => _previewingSidearm;
        public string ActivePreviewWeaponId => _previewingSidearm
            ? GetSafe(_sidearmIds, _sidearmIndex, "wpn_magnum_sidearm")
            : GetSafe(_primaryIds, _primaryIndex, "wpn_ar9_pulse");
        public GameObject PreviewWeaponInstance => _previewWeaponInstance;
        public string ActiveWeaponStatsText => _weaponStatsLabel != null ? _weaponStatsLabel.text : string.Empty;
        public string MeleeStatsText => _meleeStatsLabel != null ? _meleeStatsLabel.text : string.Empty;
        public string GrenadeStatsText => _grenadeStatsLabel != null ? _grenadeStatsLabel.text : string.Empty;
        public string TacticalStatsText => _tacticalStatsLabel != null ? _tacticalStatsLabel.text : string.Empty;

        public ResolvedWeaponStats GetEffectivePreviewStats()
        {
            if (_catalog == null || !_catalog.TryGetWeapon(ActivePreviewWeaponId, out WeaponDefinition baseWeapon))
            {
                return null;
            }

            var selected = new List<AttachmentPreviewOption>(AllAttachmentSlots.Length);
            for (int i = 0; i < AllAttachmentSlots.Length; i++)
            {
                selected.Add(GetSelectedAttachment(AllAttachmentSlots[i]));
            }

            return AttachmentStatAggregator.ResolveEffectiveStats(baseWeapon, selected, _catalog);
        }

        public void Show(
            DefaultCatalogRegistry catalog,
            PlayerProfileRecord profile,
            Action<LoadoutSelection> onDeploy)
        {
            _catalog = catalog;
            _onDeploy = onDeploy;
            PopulateFromCatalog(catalog, profile);
            EnsureUiBuilt();
            EnsurePreviewStageBuilt();
            RebuildAttachmentOptions();
            RefreshLabels();
            RebuildPreviewWeapon();

            _panelRoot.SetActive(true);
            if (_previewStageRoot != null) _previewStageRoot.SetActive(true);
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }

        public void Hide()
        {
            if (_panelRoot != null)
            {
                _panelRoot.SetActive(false);
            }
            if (_previewStageRoot != null)
            {
                _previewStageRoot.SetActive(false);
            }
            _isDraggingPreview = false;
        }

        public void SelectPreviewSlot(bool showSidearm)
        {
            if (_previewingSidearm == showSidearm && _previewWeaponInstance != null)
            {
                return;
            }
            _previewingSidearm = showSidearm;
            RebuildAttachmentOptions();
            RefreshLabels();
            RebuildPreviewWeapon();
        }

        public void CyclePrimary(int delta = 1)
        {
            if (_primaryIds.Count == 0) return;
            _primaryIndex = Mod(_primaryIndex + delta, _primaryIds.Count);
            _previewingSidearm = false;
            RebuildAttachmentOptions();
            RefreshLabels();
            RebuildPreviewWeapon();
        }

        public void CycleSidearm(int delta = 1)
        {
            if (_sidearmIds.Count == 0) return;
            _sidearmIndex = Mod(_sidearmIndex + delta, _sidearmIds.Count);
            _previewingSidearm = true;
            RebuildAttachmentOptions();
            RefreshLabels();
            RebuildPreviewWeapon();
        }

        public void CycleAttachment(AttachmentMountSlot slot, int delta = 1)
        {
            if (!_attachmentOptions.TryGetValue(slot, out List<AttachmentPreviewOption> list) || list.Count == 0)
            {
                return;
            }

            int current = _attachmentIndices.TryGetValue(slot, out int idx) ? idx : 0;
            _attachmentIndices[slot] = Mod(current + delta, list.Count);
            RefreshAttachmentLabels();
            RebuildAttachmentVisual(slot);
        }

        public AttachmentPreviewOption GetSelectedAttachment(AttachmentMountSlot slot)
        {
            if (_attachmentOptions.TryGetValue(slot, out List<AttachmentPreviewOption> list) && list.Count > 0)
            {
                int idx = _attachmentIndices.TryGetValue(slot, out int i) ? Mod(i, list.Count) : 0;
                return list[idx];
            }

            return new AttachmentPreviewOption(
                string.Empty,
                "Standard",
                slot,
                AttachmentPreviewCatalog.GetMountPointName(slot),
                "Base spec",
                false,
                true,
                0.7f, 0.75f, 0.8f);
        }

        public LoadoutSelection GetCurrentSelection()
        {
            var selectedAttachments = new Dictionary<AttachmentMountSlot, string>();
            for (int i = 0; i < AllAttachmentSlots.Length; i++)
            {
                AttachmentMountSlot slot = AllAttachmentSlots[i];
                AttachmentPreviewOption opt = GetSelectedAttachment(slot);
                if (!opt.IsNoneOption && !string.IsNullOrEmpty(opt.Id))
                {
                    selectedAttachments[slot] = opt.Id;
                }
            }

            return new LoadoutSelection(
                GetSafe(_primaryIds, _primaryIndex, "wpn_ar9_pulse"),
                GetSafe(_sidearmIds, _sidearmIndex, "wpn_magnum_sidearm"),
                GetSafe(_meleeIds, _meleeIndex, "melee_combat_knife"),
                GetSafe(_grenadeIds, _grenadeIndex, "grd_frag"),
                GetSafe(_tacticalIds, _tacticalIndex, "tac_stim"),
                selectedAttachments);
        }

        public void ConfirmDeploy()
        {
            LoadoutSelection selection = GetCurrentSelection();
            Hide();
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
            _onDeploy?.Invoke(selection);
        }

        private void Update()
        {
            if (!IsVisible || _previewPivot == null)
            {
                return;
            }

            if (!_isDraggingPreview)
            {
                _previewYaw += IdleSpinDegPerSec * Time.unscaledDeltaTime;
            }

            _previewPivot.localRotation = Quaternion.Euler(6f, _previewYaw, 0f);
        }

        private void OnDestroy()
        {
            if (_previewStageRoot != null)
            {
                DestroySafe(_previewStageRoot);
                _previewStageRoot = null;
            }
            if (_previewRt != null)
            {
                _previewRt.Release();
                DestroySafe(_previewRt);
                _previewRt = null;
            }
            if (_canvasGo != null)
            {
                DestroySafe(_canvasGo);
                _canvasGo = null;
            }
        }

        private void PopulateFromCatalog(DefaultCatalogRegistry catalog, PlayerProfileRecord profile)
        {
            _primaryIds.Clear();
            _sidearmIds.Clear();
            _meleeIds.Clear();
            _grenadeIds.Clear();
            _tacticalIds.Clear();

            if (catalog != null)
            {
                foreach (var w in catalog.GetAllWeapons())
                {
                    if (w == null) continue;
                    if (string.Equals(w.Id, "wpn_magnum_sidearm", StringComparison.Ordinal))
                    {
                        _sidearmIds.Add(w.Id);
                    }
                    else
                    {
                        _primaryIds.Add(w.Id);
                    }
                }

                foreach (var eq in catalog.GetEquipmentByCategory(EquipmentCategory.Melee))
                {
                    if (eq != null) _meleeIds.Add(eq.Id);
                }
                foreach (var eq in catalog.GetEquipmentByCategory(EquipmentCategory.Grenade))
                {
                    if (eq != null) _grenadeIds.Add(eq.Id);
                }
                foreach (var eq in catalog.GetEquipmentByCategory(EquipmentCategory.Tactical))
                {
                    if (eq != null) _tacticalIds.Add(eq.Id);
                }
            }

            if (_primaryIds.Count == 0) _primaryIds.Add("wpn_ar9_pulse");
            if (_sidearmIds.Count == 0) _sidearmIds.Add("wpn_magnum_sidearm");
            if (_meleeIds.Count == 0) _meleeIds.Add(profile != null && !string.IsNullOrEmpty(profile.EquippedMeleeId) ? profile.EquippedMeleeId : "melee_combat_knife");
            if (_grenadeIds.Count == 0) _grenadeIds.Add(profile != null && !string.IsNullOrEmpty(profile.EquippedGrenadeId) ? profile.EquippedGrenadeId : "grd_frag");
            if (_tacticalIds.Count == 0) _tacticalIds.Add(profile != null && !string.IsNullOrEmpty(profile.EquippedTacticalId) ? profile.EquippedTacticalId : "tac_stim");

            _primaryIndex = 0;
            _sidearmIndex = 0;
            _meleeIndex = 0;
            _grenadeIndex = 0;
            _tacticalIndex = 0;
            _previewingSidearm = false;
        }

        private void RebuildAttachmentOptions()
        {
            string weaponId = ActivePreviewWeaponId;
            for (int i = 0; i < AllAttachmentSlots.Length; i++)
            {
                AttachmentMountSlot slot = AllAttachmentSlots[i];
                _attachmentOptions[slot] = AttachmentPreviewCatalog.GetOptionsForSlot(_catalog, weaponId, slot);
                _attachmentIndices[slot] = 0;
            }
        }

        private void EnsurePreviewStageBuilt()
        {
            if (_previewStageRoot != null && _previewCamera != null && _previewRt != null)
            {
                return;
            }

            _previewRt = new RenderTexture(PreviewWidth, PreviewHeight, 16, RenderTextureFormat.ARGB32)
            {
                name = "ArmouryWeaponPreview_RT"
            };
            _previewRt.Create();

            _previewStageRoot = new GameObject("ArmouryPreviewStage");
            _previewStageRoot.transform.position = PreviewStageOrigin;

            var pivotGo = new GameObject("WeaponPivot");
            pivotGo.transform.SetParent(_previewStageRoot.transform, false);
            pivotGo.transform.localPosition = Vector3.zero;
            _previewPivot = pivotGo.transform;

            var camGo = new GameObject("PreviewCamera");
            camGo.transform.SetParent(_previewStageRoot.transform, false);
            camGo.transform.localPosition = new Vector3(0f, 0.20f, -1.65f);
            camGo.transform.LookAt(_previewStageRoot.transform.position);
            _previewCamera = camGo.AddComponent<Camera>();
            _previewCamera.clearFlags = CameraClearFlags.SolidColor;
            _previewCamera.backgroundColor = new Color(0.04f, 0.06f, 0.09f, 1f);
            _previewCamera.fieldOfView = 34f;
            _previewCamera.nearClipPlane = 0.05f;
            _previewCamera.farClipPlane = 12f;
            _previewCamera.targetTexture = _previewRt;
            _previewCamera.allowHDR = false;
            _previewCamera.allowMSAA = false;

            // Key light
            var keyGo = new GameObject("PreviewKeyLight");
            keyGo.transform.SetParent(_previewStageRoot.transform, false);
            keyGo.transform.localPosition = new Vector3(1.4f, 1.8f, -1.6f);
            var keyLight = keyGo.AddComponent<Light>();
            keyLight.type = LightType.Point;
            keyLight.color = new Color(0.95f, 0.97f, 1f);
            keyLight.intensity = 2.6f;
            keyLight.range = 8f;

            // Subtle cyan tactical rim light
            var rimGo = new GameObject("PreviewRimLight");
            rimGo.transform.SetParent(_previewStageRoot.transform, false);
            rimGo.transform.localPosition = new Vector3(-1.5f, 0.6f, 1.4f);
            var rimLight = rimGo.AddComponent<Light>();
            rimLight.type = LightType.Point;
            rimLight.color = new Color(0.22f, 0.85f, 1f);
            rimLight.intensity = 2.2f;
            rimLight.range = 7f;

            if (_previewImage != null)
            {
                _previewImage.texture = _previewRt;
            }
        }

        private void RebuildPreviewWeapon()
        {
            if (_previewPivot == null)
            {
                return;
            }

            _activeMountObjects.Clear();
            if (_previewWeaponInstance != null)
            {
                DestroySafe(_previewWeaponInstance);
                _previewWeaponInstance = null;
            }

            string weaponId = ActivePreviewWeaponId;
            GameObject prefab = Resources.Load<GameObject>("Weapons/" + weaponId);
            if (prefab != null)
            {
                _previewWeaponInstance = Instantiate(prefab, _previewPivot, false);
                _previewWeaponInstance.name = "Preview_" + weaponId;
                DisableColliders(_previewWeaponInstance);
                NormalizePreviewScale(_previewWeaponInstance);
            }
            else
            {
                _previewWeaponInstance = CreateFallbackWeaponSilhouette(weaponId, _previewPivot);
            }

            EnsureNamedMountPoints(_previewWeaponInstance.transform);

            for (int i = 0; i < AllAttachmentSlots.Length; i++)
            {
                RebuildAttachmentVisual(AllAttachmentSlots[i]);
            }

            if (_previewHeaderLabel != null)
            {
                string kind = _previewingSidearm ? "SIDEARM" : "PRIMARY";
                _previewHeaderLabel.text = $"3D PREVIEW [{kind}]: {weaponId.ToUpperInvariant()}  (DRAG TO ROTATE)";
            }
        }

        private static void NormalizePreviewScale(GameObject root)
        {
            root.transform.localPosition = Vector3.zero;
            root.transform.localRotation = Quaternion.Euler(0f, 90f, 0f);
            root.transform.localScale = Vector3.one;

            Renderer[] renderers = root.GetComponentsInChildren<Renderer>(true);
            if (renderers.Length == 0)
            {
                return;
            }

            Bounds b = renderers[0].bounds;
            for (int i = 1; i < renderers.Length; i++)
            {
                b.Encapsulate(renderers[i].bounds);
            }

            float maxDim = Mathf.Max(b.size.x, Mathf.Max(b.size.y, b.size.z));
            if (maxDim > 0.001f)
            {
                float targetSize = 1.05f;
                float s = targetSize / maxDim;
                root.transform.localScale = Vector3.one * s;
                Vector3 centerOffset = b.center - root.transform.position;
                root.transform.localPosition -= centerOffset * s;
            }
        }

        private static GameObject CreateFallbackWeaponSilhouette(string weaponId, Transform parent)
        {
            var root = new GameObject("Preview_" + weaponId);
            root.transform.SetParent(parent, false);
            Shader shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            var bodyMat = new Material(shader) { color = new Color(0.22f, 0.27f, 0.34f) };

            var receiver = GameObject.CreatePrimitive(PrimitiveType.Cube);
            receiver.name = "ReceiverBody";
            receiver.transform.SetParent(root.transform, false);
            receiver.transform.localScale = new Vector3(0.75f, 0.14f, 0.10f);
            if (receiver.TryGetComponent(out Renderer r)) r.sharedMaterial = bodyMat;
            DisableColliders(receiver);
            return root;
        }

        private static void EnsureNamedMountPoints(Transform weaponRoot)
        {
            EnsureMount(weaponRoot, "OpticMount", new Vector3(0f, 0.14f, 0.00f));
            EnsureMount(weaponRoot, "MuzzleMount", new Vector3(0f, 0.04f, 0.56f));
            EnsureMount(weaponRoot, "GripMount", new Vector3(0f, -0.10f, 0.16f));
            EnsureMount(weaponRoot, "MagMount", new Vector3(0f, -0.16f, -0.02f));
            EnsureMount(weaponRoot, "StockMount", new Vector3(0f, 0.02f, -0.44f));
        }

        private static Transform EnsureMount(Transform weaponRoot, string mountName, Vector3 defaultLocalPos)
        {
            Transform existing = FindChildRecursive(weaponRoot, mountName);
            if (existing != null)
            {
                return existing;
            }

            var go = new GameObject(mountName);
            go.transform.SetParent(weaponRoot, false);
            go.transform.localPosition = defaultLocalPos;
            go.transform.localRotation = Quaternion.identity;
            return go.transform;
        }

        private void RebuildAttachmentVisual(AttachmentMountSlot slot)
        {
            if (_activeMountObjects.TryGetValue(slot, out GameObject oldObj) && oldObj != null)
            {
                DestroySafe(oldObj);
                _activeMountObjects.Remove(slot);
            }

            if (_previewWeaponInstance == null)
            {
                return;
            }

            AttachmentPreviewOption opt = GetSelectedAttachment(slot);
            if (opt.IsNoneOption)
            {
                return;
            }

            Transform mount = EnsureMount(
                _previewWeaponInstance.transform,
                opt.MountPointName,
                Vector3.zero);

            GameObject attachmentPrefab = !string.IsNullOrEmpty(opt.ResourcePath)
                ? Resources.Load<GameObject>(opt.ResourcePath)
                : null;

            GameObject instance;
            if (attachmentPrefab != null)
            {
                instance = Instantiate(attachmentPrefab, mount, false);
                instance.name = "Att_" + opt.Id;
                DisableColliders(instance);
            }
            else
            {
                instance = CreateColorCodedProxyMesh(opt, mount);
            }

            _activeMountObjects[slot] = instance;
        }

        private static GameObject CreateColorCodedProxyMesh(AttachmentPreviewOption opt, Transform mount)
        {
            PrimitiveType primitive = PrimitiveType.Cube;
            Vector3 scale = new Vector3(0.08f, 0.08f, 0.14f);
            Vector3 localOffset = Vector3.zero;

            switch (opt.Slot)
            {
                case AttachmentMountSlot.Optic:
                    primitive = PrimitiveType.Cube;
                    scale = new Vector3(0.07f, 0.07f, 0.12f);
                    break;
                case AttachmentMountSlot.Barrel:
                    primitive = PrimitiveType.Cylinder;
                    scale = new Vector3(0.06f, 0.12f, 0.06f);
                    localOffset = new Vector3(0f, 0f, 0.08f);
                    break;
                case AttachmentMountSlot.Grip:
                    primitive = PrimitiveType.Cube;
                    scale = new Vector3(0.05f, 0.11f, 0.06f);
                    break;
                case AttachmentMountSlot.Magazine:
                    primitive = PrimitiveType.Cube;
                    scale = new Vector3(0.06f, 0.14f, 0.08f);
                    break;
                case AttachmentMountSlot.Stock:
                    primitive = PrimitiveType.Cube;
                    scale = new Vector3(0.06f, 0.11f, 0.22f);
                    break;
                case AttachmentMountSlot.Signature:
                    primitive = PrimitiveType.Sphere;
                    scale = new Vector3(0.07f, 0.07f, 0.07f);
                    localOffset = new Vector3(0.07f, 0.02f, 0f);
                    break;
            }

            var proxy = GameObject.CreatePrimitive(primitive);
            proxy.name = "Proxy_" + opt.Slot + "_" + opt.Id;
            proxy.transform.SetParent(mount, false);
            proxy.transform.localPosition = localOffset;
            proxy.transform.localRotation = opt.Slot == AttachmentMountSlot.Barrel
                ? Quaternion.Euler(90f, 0f, 0f)
                : Quaternion.identity;
            proxy.transform.localScale = scale;
            DisableColliders(proxy);

            Shader shader = Shader.Find("Universal Render Pipeline/Unlit")
                ?? Shader.Find("Universal Render Pipeline/Lit")
                ?? Shader.Find("Standard");
            if (shader != null && proxy.TryGetComponent(out Renderer r))
            {
                Color c = new Color(opt.ProxyColorR, opt.ProxyColorG, opt.ProxyColorB, 1f);
                var mat = new Material(shader) { color = c };
                if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", c);
                r.sharedMaterial = mat;
            }

            return proxy;
        }

        private void EnsureUiBuilt()
        {
            if (_built) return;
            _built = true;

            _canvasGo = new GameObject("ArmouryLoadoutCanvas");
            Canvas canvas = _canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 250;
            var scaler = _canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280f, 720f);
            scaler.matchWidthOrHeight = 0.5f;
            _canvasGo.AddComponent<GraphicRaycaster>();

            if (FindFirstObjectByType<EventSystem>() == null)
            {
                var esGo = new GameObject("ArmouryEventSystem");
                esGo.AddComponent<EventSystem>();
                esGo.AddComponent<StandaloneInputModule>();
            }

            _panelRoot = new GameObject("ArmouryLoadoutOverlay");
            _panelRoot.transform.SetParent(canvas.transform, false);
            var bg = _panelRoot.AddComponent<Image>();
            bg.color = new Color(0.04f, 0.07f, 0.11f, 0.94f);
            var rt = bg.rectTransform;
            rt.anchorMin = new Vector2(0.04f, 0.05f);
            rt.anchorMax = new Vector2(0.96f, 0.95f);
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;

            CreateText(_panelRoot.transform, "Title", "ARMOURY GEAR-UP // SELECT LOADOUT & ATTACHMENTS",
                new Vector2(0.5f, 0.93f), new Vector2(960f, 38f), 24, new Color(0.24f, 0.86f, 1f), TextAnchor.MiddleCenter);

            // Left column: Weapons & Equipment
            _primaryLabel = CreateSlotRow(_panelRoot.transform, "PRIMARY", 0.22f, 0.82f, () => CyclePrimary(1));
            _sidearmLabel = CreateSlotRow(_panelRoot.transform, "SIDEARM", 0.22f, 0.74f, () => CycleSidearm(1));
            _meleeLabel = CreateSlotRow(_panelRoot.transform, "MELEE", 0.22f, 0.65f, () => { _meleeIndex = Mod(_meleeIndex + 1, _meleeIds.Count); RefreshLabels(); });
            _meleeStatsLabel = CreateText(_panelRoot.transform, "MeleeStats", "", new Vector2(0.20f, 0.61f), new Vector2(360f, 18f), 11, new Color(0.64f, 0.88f, 0.96f), TextAnchor.MiddleLeft);
            _grenadeLabel = CreateSlotRow(_panelRoot.transform, "GRENADE", 0.22f, 0.54f, () => { _grenadeIndex = Mod(_grenadeIndex + 1, _grenadeIds.Count); RefreshLabels(); });
            _grenadeStatsLabel = CreateText(_panelRoot.transform, "GrenadeStats", "", new Vector2(0.20f, 0.50f), new Vector2(360f, 18f), 11, new Color(1.0f, 0.80f, 0.45f), TextAnchor.MiddleLeft);
            _tacticalLabel = CreateSlotRow(_panelRoot.transform, "TACTICAL", 0.22f, 0.43f, () => { _tacticalIndex = Mod(_tacticalIndex + 1, _tacticalIds.Count); RefreshLabels(); });
            _tacticalStatsLabel = CreateText(_panelRoot.transform, "TacticalStats", "", new Vector2(0.20f, 0.39f), new Vector2(360f, 18f), 11, new Color(0.45f, 0.96f, 0.76f), TextAnchor.MiddleLeft);

            CreateButton(_panelRoot.transform, "PreviewPrimaryBtn", "VIEW PRIMARY", new Vector2(0.14f, 0.31f), new Vector2(150f, 30f), new Color(0.12f, 0.38f, 0.52f), () => SelectPreviewSlot(false));
            CreateButton(_panelRoot.transform, "PreviewSidearmBtn", "VIEW SIDEARM", new Vector2(0.29f, 0.31f), new Vector2(150f, 30f), new Color(0.12f, 0.38f, 0.52f), () => SelectPreviewSlot(true));

            // Live Weapon Stats & Delta panel (bottom-left)
            _weaponStatsLabel = CreateText(_panelRoot.transform, "ActiveWeaponStats", "STATS: N/A",
                new Vector2(0.215f, 0.165f), new Vector2(360f, 150f), 12, new Color(0.88f, 0.95f, 1.0f), TextAnchor.UpperLeft);
            _weaponStatsLabel.supportRichText = true;

            // Center column: Live 3D RenderTexture preview with drag-to-rotate
            _previewHeaderLabel = CreateText(_panelRoot.transform, "PreviewHeader", "3D PREVIEW (DRAG TO ROTATE)",
                new Vector2(0.56f, 0.84f), new Vector2(360f, 26f), 13, new Color(0.70f, 0.88f, 0.98f), TextAnchor.MiddleCenter);

            var previewGo = new GameObject("WeaponPreviewViewport", typeof(RectTransform), typeof(RawImage), typeof(PreviewDragHandler));
            previewGo.transform.SetParent(_panelRoot.transform, false);
            _previewImage = previewGo.GetComponent<RawImage>();
            _previewImage.color = Color.white;
            var pRt = _previewImage.rectTransform;
            pRt.anchorMin = new Vector2(0.41f, 0.26f);
            pRt.anchorMax = new Vector2(0.71f, 0.81f);
            pRt.offsetMin = Vector2.zero;
            pRt.offsetMax = Vector2.zero;

            var drag = previewGo.GetComponent<PreviewDragHandler>();
            drag.OnDraggingChanged = dragging => _isDraggingPreview = dragging;
            drag.OnHorizontalDrag = deltaX => _previewYaw -= deltaX * 0.55f;

            // Right column: Attachment Slots (Optic, Barrel, Grip, Magazine, Stock, Signature)
            float startY = 0.81f;
            float stepY = 0.092f;
            for (int i = 0; i < AllAttachmentSlots.Length; i++)
            {
                AttachmentMountSlot slot = AllAttachmentSlots[i];
                float y = startY - i * stepY;
                string slotName = AttachmentPreviewCatalog.GetSlotLabel(slot);

                Text nameLbl = CreateText(_panelRoot.transform, $"Att_{slot}_Label", slotName,
                    new Vector2(0.845f, y), new Vector2(240f, 24f), 14, Color.white, TextAnchor.MiddleLeft);
                Text deltaLbl = CreateText(_panelRoot.transform, $"Att_{slot}_Delta", "Base spec",
                    new Vector2(0.845f, y - 0.032f), new Vector2(240f, 20f), 11, new Color(0.55f, 0.88f, 0.72f), TextAnchor.MiddleLeft);

                _attachmentLabels[slot] = nameLbl;
                _attachmentDeltaLabels[slot] = deltaLbl;

                CreateButton(_panelRoot.transform, $"Att_{slot}_Prev", "<", new Vector2(0.935f, y - 0.01f), new Vector2(30f, 28f), new Color(0.18f, 0.30f, 0.44f), () => CycleAttachment(slot, -1));
                CreateButton(_panelRoot.transform, $"Att_{slot}_Next", ">", new Vector2(0.968f, y - 0.01f), new Vector2(30f, 28f), new Color(0.18f, 0.30f, 0.44f), () => CycleAttachment(slot, 1));
            }

            CreateButton(_panelRoot.transform, "DeployBtn", "DEPLOY / READY", new Vector2(0.56f, 0.11f), new Vector2(300f, 52f), new Color(0.16f, 0.78f, 0.48f), ConfirmDeploy);
        }

        private void RefreshLabels()
        {
            string primaryId = GetSafe(_primaryIds, _primaryIndex, "wpn_ar9_pulse");
            string sidearmId = GetSafe(_sidearmIds, _sidearmIndex, "wpn_magnum_sidearm");
            string meleeId = GetSafe(_meleeIds, _meleeIndex, "melee_combat_knife");
            string grenadeId = GetSafe(_grenadeIds, _grenadeIndex, "grd_frag");
            string tacticalId = GetSafe(_tacticalIds, _tacticalIndex, "tac_stim");

            if (_primaryLabel != null)
            {
                string name = _catalog != null && _catalog.TryGetWeapon(primaryId, out WeaponDefinition pd) ? pd.DisplayName : primaryId;
                _primaryLabel.text = "PRIMARY: " + name;
            }
            if (_sidearmLabel != null)
            {
                string name = _catalog != null && _catalog.TryGetWeapon(sidearmId, out WeaponDefinition sd) ? sd.DisplayName : sidearmId;
                _sidearmLabel.text = "SIDEARM: " + name;
            }
            if (_meleeLabel != null)
            {
                EquipmentDefinition md = default;
                string name = _catalog != null && _catalog.TryGetEquipment(meleeId, out md) ? md.DisplayName : meleeId;
                _meleeLabel.text = "MELEE: " + name;
                if (_meleeStatsLabel != null) _meleeStatsLabel.text = WeaponStatPanelFormatter.FormatEquipmentStats(md);
            }
            if (_grenadeLabel != null)
            {
                EquipmentDefinition gd = default;
                string name = _catalog != null && _catalog.TryGetEquipment(grenadeId, out gd) ? gd.DisplayName : grenadeId;
                _grenadeLabel.text = "GRENADE: " + name;
                if (_grenadeStatsLabel != null) _grenadeStatsLabel.text = WeaponStatPanelFormatter.FormatEquipmentStats(gd);
            }
            if (_tacticalLabel != null)
            {
                EquipmentDefinition td = default;
                string name = _catalog != null && _catalog.TryGetEquipment(tacticalId, out td) ? td.DisplayName : tacticalId;
                _tacticalLabel.text = "TACTICAL: " + name;
                if (_tacticalStatsLabel != null) _tacticalStatsLabel.text = WeaponStatPanelFormatter.FormatEquipmentStats(td);
            }
            RefreshAttachmentLabels();
        }

        private void RefreshAttachmentLabels()
        {
            for (int i = 0; i < AllAttachmentSlots.Length; i++)
            {
                AttachmentMountSlot slot = AllAttachmentSlots[i];
                AttachmentPreviewOption opt = GetSelectedAttachment(slot);
                if (_attachmentLabels.TryGetValue(slot, out Text lbl) && lbl != null)
                {
                    lbl.text = $"{AttachmentPreviewCatalog.GetSlotLabel(slot)}: {opt.DisplayName}";
                }
                if (_attachmentDeltaLabels.TryGetValue(slot, out Text delta) && delta != null)
                {
                    delta.text = opt.StatDeltaSummary;
                }
            }

            if (_weaponStatsLabel != null)
            {
                if (_catalog != null && _catalog.TryGetWeapon(ActivePreviewWeaponId, out WeaponDefinition baseDef))
                {
                    ResolvedWeaponStats effective = GetEffectivePreviewStats();
                    string header = _previewingSidearm ? "SIDEARM STATS" : "PRIMARY STATS";
                    _weaponStatsLabel.text = $"{header} // {baseDef.DisplayName.ToUpperInvariant()}\n"
                        + WeaponStatPanelFormatter.FormatFullComparisonRichText(baseDef, effective);
                }
                else
                {
                    _weaponStatsLabel.text = "STATS: N/A";
                }
            }
        }

        private static Transform FindChildRecursive(Transform root, string targetName)
        {
            if (root == null) return null;
            if (string.Equals(root.name, targetName, StringComparison.Ordinal)) return root;
            for (int i = 0; i < root.childCount; i++)
            {
                Transform found = FindChildRecursive(root.GetChild(i), targetName);
                if (found != null) return found;
            }
            return null;
        }

        private static void DisableColliders(GameObject go)
        {
            Collider[] cols = go.GetComponentsInChildren<Collider>(true);
            for (int i = 0; i < cols.Length; i++)
            {
                cols[i].enabled = false;
            }
        }

        private static void DestroySafe(UnityEngine.Object obj)
        {
            if (obj == null) return;
            if (Application.isPlaying)
            {
                Destroy(obj);
            }
            else
            {
                DestroyImmediate(obj);
            }
        }

        private static int Mod(int x, int m) => m <= 0 ? 0 : ((x % m) + m) % m;

        private static string GetSafe(List<string> list, int index, string fallback)
        {
            return (list != null && list.Count > 0) ? list[Mod(index, list.Count)] : fallback;
        }

        private static Text CreateSlotRow(Transform parent, string name, float centerX, float anchorY, UnityEngine.Events.UnityAction onCycle)
        {
            Text label = CreateText(parent, name + "Label", name, new Vector2(centerX - 0.04f, anchorY), new Vector2(280f, 34f), 14, Color.white, TextAnchor.MiddleLeft);
            CreateButton(parent, name + "Cycle", "NEXT >", new Vector2(centerX + 0.105f, anchorY), new Vector2(88f, 32f), new Color(0.18f, 0.30f, 0.44f), onCycle);
            return label;
        }

        private static Text CreateText(Transform parent, string name, string content, Vector2 anchor, Vector2 size, int fontSize, Color color, TextAnchor alignment)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var text = go.AddComponent<Text>();
            text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            text.text = content;
            text.fontSize = fontSize;
            text.alignment = alignment;
            text.color = color;
            text.raycastTarget = false;
            var rt = text.rectTransform;
            rt.anchorMin = anchor;
            rt.anchorMax = anchor;
            rt.sizeDelta = size;
            return text;
        }

        private static void CreateButton(Transform parent, string name, string label, Vector2 anchor, Vector2 size, Color bgColor, UnityEngine.Events.UnityAction onClick)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var img = go.AddComponent<Image>();
            img.color = bgColor;
            var btn = go.AddComponent<Button>();
            btn.onClick.AddListener(onClick);
            var rt = img.rectTransform;
            rt.anchorMin = anchor;
            rt.anchorMax = anchor;
            rt.sizeDelta = size;
            CreateText(go.transform, "Label", label, new Vector2(0.5f, 0.5f), size, 13, Color.white, TextAnchor.MiddleCenter);
        }
    }
}
