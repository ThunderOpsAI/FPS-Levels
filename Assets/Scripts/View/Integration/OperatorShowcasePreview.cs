using System;
using System.Collections.Generic;
using FPS.Core.Catalog;
using FPS.Core.Models;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;
using VanguardBreach.View.Art;
using VanguardBreach.View.UI;

namespace VanguardBreach.View.Integration
{
    public enum ShowcaseFocusMode
    {
        OperatorFullBody = 0,
        WeaponInspect = 1
    }

    /// <summary>
    /// Renders a live 3D rotating operator or Gunsmith weapon turntable onto a RawImage via an isolated
    /// Layer 31 RenderTexture camera so it never overlaps or clears the main UI/hangar.
    /// </summary>
    [ExecuteAlways]
    public sealed class OperatorShowcasePreview : MonoBehaviour, IDragHandler, IDisposable
    {
        private const int PreviewLayer = 31;
        private static readonly Vector3 StageOrigin = new Vector3(0f, -500f, 0f);
        private static readonly Vector3 OperatorCamLocalPos = new Vector3(0f, 1.15f, 3.1f);
        private static readonly Vector3 OperatorCamLookAtOffset = new Vector3(0f, 0.96f, 0f);
        private static readonly Vector3 WeaponCamLocalPos = new Vector3(0f, 1.10f, 1.72f);
        private static readonly Vector3 WeaponCamLookAtOffset = new Vector3(0f, 0.98f, 0f);

        private readonly DefaultCatalogRegistry _catalog = new DefaultCatalogRegistry();
        private readonly List<Material> _ownedMaterials = new List<Material>();
        private readonly List<Material> _modelMaterials = new List<Material>();

        private RenderTexture _renderTexture;
        private GameObject _stageRoot;
        private Camera _showcaseCamera;
        private Transform _turntable;
        private GameObject _operatorContainer;
        private GameObject _operatorInstance;
        private GameObject _heldWeaponInstance;
        private GameObject _weaponInspectMount;
        private GameObject _inspectWeaponInstance;
        private GameObject _pedestal;
        private GameObject _ring;
        private Light _keyLight;
        private Light _rimLight;

        private string _activeOperatorId = "op_vanguard";
        private string _activeWeaponId = "wpn_ar9_pulse";
        private ShowcaseFocusMode _focusMode = ShowcaseFocusMode.OperatorFullBody;
        private float _yaw = 165f;
        private Color _currentAccentColor = new Color(0.18f, 0.76f, 1f, 1f);

        public Color CurrentAccentColor => _currentAccentColor;
        public RenderTexture PreviewRenderTexture => _renderTexture;
        public string ActiveOperatorId => _activeOperatorId;
        public string ActiveWeaponId => _activeWeaponId;
        public ShowcaseFocusMode FocusMode => _focusMode;
        public bool HasAttachedWeapon => _heldWeaponInstance != null || _inspectWeaponInstance != null;
        public bool HasOperatorInstance => _operatorInstance != null;
        public string ResolvedOperatorPrefabName { get; private set; } = string.Empty;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        public static void RegisterLoadingScreenBinder()
        {
            LoadingScreenOverlay.OperatorPreviewBinder = AttachWithAccent;
            LoadingScreenOverlay.OperatorWeaponPreviewBinder = AttachWithOperatorAndWeapon;
        }

        private static Component AttachWithAccent(RawImage targetImage, Color accentColor)
        {
            OperatorShowcasePreview preview = Attach(targetImage);
            if (preview != null)
            {
                preview.SetOperatorAccent(accentColor);
            }

            return preview;
        }

        private static Component AttachWithOperatorAndWeapon(
            RawImage targetImage,
            string operatorId,
            string weaponId,
            Color accentColor)
        {
            OperatorShowcasePreview preview = Attach(targetImage);
            if (preview != null)
            {
                preview.SetOperatorAndWeapon(operatorId, weaponId);
                preview.SetOperatorAccent(accentColor);
            }

            return preview;
        }

        public static OperatorShowcasePreview Attach(RawImage targetImage)
        {
            if (targetImage == null)
            {
                return null;
            }

            OperatorShowcasePreview preview = targetImage.gameObject.AddComponent<OperatorShowcasePreview>();
            preview.Initialize(targetImage);
            return preview;
        }

        private void Initialize(RawImage targetImage)
        {
            _renderTexture = new RenderTexture(512, 640, 16, RenderTextureFormat.ARGB32)
            {
                name = "OperatorShowcaseRT"
            };
            _renderTexture.Create();
            targetImage.texture = _renderTexture;

            _stageRoot = new GameObject("OperatorShowcaseStage");
            _stageRoot.transform.position = StageOrigin;

            var camGo = new GameObject("OperatorShowcaseCamera", typeof(Camera), typeof(UniversalAdditionalCameraData));
            camGo.transform.SetParent(_stageRoot.transform, false);
            _showcaseCamera = camGo.GetComponent<Camera>();
            _showcaseCamera.targetTexture = _renderTexture;
            _showcaseCamera.cullingMask = 1 << PreviewLayer;
            _showcaseCamera.clearFlags = CameraClearFlags.SolidColor;
            _showcaseCamera.backgroundColor = new Color(0.02f, 0.04f, 0.07f, 1f);
            _showcaseCamera.fieldOfView = 32f;

            var keyLightGo = new GameObject("ShowcaseKeyLight", typeof(Light));
            keyLightGo.transform.SetParent(_stageRoot.transform, false);
            keyLightGo.transform.rotation = Quaternion.Euler(32f, 145f, 0f);
            _keyLight = keyLightGo.GetComponent<Light>();
            _keyLight.type = LightType.Directional;
            _keyLight.cullingMask = 1 << PreviewLayer;
            _keyLight.color = new Color(0.86f, 0.93f, 1f, 1f);
            _keyLight.intensity = 1.4f;

            var rimLightGo = new GameObject("ShowcaseRimLight", typeof(Light));
            rimLightGo.transform.SetParent(_stageRoot.transform, false);
            rimLightGo.transform.rotation = Quaternion.Euler(15f, -35f, 0f);
            _rimLight = rimLightGo.GetComponent<Light>();
            _rimLight.type = LightType.Directional;
            _rimLight.cullingMask = 1 << PreviewLayer;
            _rimLight.color = _currentAccentColor;
            _rimLight.intensity = 1.0f;

            Shader trimShader = Shader.Find("VanguardBreach/URP/ArenaTrim") ?? Shader.Find("Universal Render Pipeline/Unlit");
            Shader unlitShader = Shader.Find("Universal Render Pipeline/Unlit") ?? trimShader;

            var pedestalMat = new Material(trimShader) { name = "ShowcasePedestalMat" };
            if (pedestalMat.HasProperty(TacticalShaderIds.BaseColor))
            {
                pedestalMat.SetColor(TacticalShaderIds.BaseColor, new Color(0.08f, 0.13f, 0.19f, 1f));
                pedestalMat.SetColor(TacticalShaderIds.GridColor, new Color(0.14f, 0.24f, 0.34f, 1f));
                pedestalMat.SetColor(TacticalShaderIds.TeamColor, _currentAccentColor);
            }
            pedestalMat.color = new Color(0.08f, 0.13f, 0.19f, 1f);
            _ownedMaterials.Add(pedestalMat);

            _pedestal = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            _pedestal.name = "ShowcasePedestal";
            _pedestal.transform.SetParent(_stageRoot.transform, false);
            _pedestal.transform.localPosition = new Vector3(0f, -0.08f, 0f);
            _pedestal.transform.localScale = new Vector3(1.5f, 0.08f, 1.5f);
            StripColliders(_pedestal);
            if (_pedestal.TryGetComponent(out Renderer pRend))
            {
                pRend.sharedMaterial = pedestalMat;
            }
            SetLayerRecursively(_pedestal, PreviewLayer);

            var ringMat = new Material(unlitShader) { name = "ShowcaseRingMat" };
            if (ringMat.HasProperty(TacticalShaderIds.BaseColor))
            {
                ringMat.SetColor(TacticalShaderIds.BaseColor, _currentAccentColor);
            }
            ringMat.color = _currentAccentColor;
            _ownedMaterials.Add(ringMat);

            _ring = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            _ring.name = "ShowcaseRing";
            _ring.transform.SetParent(_stageRoot.transform, false);
            _ring.transform.localPosition = new Vector3(0f, 0.005f, 0f);
            _ring.transform.localScale = new Vector3(1.54f, 0.01f, 1.54f);
            StripColliders(_ring);
            if (_ring.TryGetComponent(out Renderer rRend))
            {
                rRend.sharedMaterial = ringMat;
            }
            SetLayerRecursively(_ring, PreviewLayer);

            var turntableGo = new GameObject("OperatorTurntable");
            turntableGo.transform.SetParent(_stageRoot.transform, false);
            turntableGo.transform.localPosition = Vector3.zero;
            _turntable = turntableGo.transform;

            _operatorContainer = new GameObject("OperatorContainer");
            _operatorContainer.transform.SetParent(_turntable, false);
            _operatorContainer.transform.localPosition = Vector3.zero;

            _weaponInspectMount = new GameObject("WeaponInspectMount");
            _weaponInspectMount.transform.SetParent(_turntable, false);
            _weaponInspectMount.transform.localPosition = new Vector3(0f, 0.98f, 0f);
            _weaponInspectMount.transform.localRotation = Quaternion.Euler(-5f, 90f, 6f);
            _weaponInspectMount.SetActive(false);

            RebuildStageModels();
            ApplyFocusMode();
        }

        public void SetOperatorAndWeapon(string operatorId, string weaponId)
        {
            string resolvedOp = string.IsNullOrWhiteSpace(operatorId) ? "op_vanguard" : operatorId.Trim();
            string resolvedWpn = string.IsNullOrWhiteSpace(weaponId) ? "wpn_ar9_pulse" : weaponId.Trim();

            bool changed = !string.Equals(_activeOperatorId, resolvedOp, StringComparison.Ordinal)
                || !string.Equals(_activeWeaponId, resolvedWpn, StringComparison.Ordinal)
                || (_operatorInstance == null && _inspectWeaponInstance == null);

            _activeOperatorId = resolvedOp;
            _activeWeaponId = resolvedWpn;

            if (_catalog.TryGetOperator(resolvedOp, out OperatorDefinition opDef)
                && ColorUtility.TryParseHtmlString(opDef.AccentColorHex, out Color parsedAccent))
            {
                _currentAccentColor = parsedAccent;
            }

            if (changed && _stageRoot != null)
            {
                RebuildStageModels();
                ApplyFocusMode();
            }

            SetOperatorAccent(_currentAccentColor);
        }

        public void SetFocusMode(ShowcaseFocusMode mode)
        {
            if (_focusMode == mode && _showcaseCamera != null)
            {
                ApplyFocusMode();
                return;
            }

            _focusMode = mode;
            if (mode == ShowcaseFocusMode.WeaponInspect)
            {
                _yaw = 22f;
            }
            else
            {
                _yaw = 165f;
            }

            ApplyFocusMode();
        }

        private void ApplyFocusMode()
        {
            bool inspectWeapon = _focusMode == ShowcaseFocusMode.WeaponInspect;

            if (_operatorContainer != null)
            {
                _operatorContainer.SetActive(!inspectWeapon);
            }
            if (_weaponInspectMount != null)
            {
                _weaponInspectMount.SetActive(inspectWeapon);
            }
            if (_pedestal != null)
            {
                _pedestal.transform.localPosition = inspectWeapon ? new Vector3(0f, 0.56f, 0f) : new Vector3(0f, -0.08f, 0f);
                _pedestal.transform.localScale = inspectWeapon ? new Vector3(1.15f, 0.04f, 1.15f) : new Vector3(1.5f, 0.08f, 1.5f);
            }
            if (_ring != null)
            {
                _ring.transform.localPosition = inspectWeapon ? new Vector3(0f, 0.602f, 0f) : new Vector3(0f, 0.005f, 0f);
                _ring.transform.localScale = inspectWeapon ? new Vector3(1.18f, 0.008f, 1.18f) : new Vector3(1.54f, 0.01f, 1.54f);
            }
            if (_showcaseCamera != null)
            {
                Vector3 camPos = inspectWeapon ? WeaponCamLocalPos : OperatorCamLocalPos;
                Vector3 lookAt = StageOrigin + (inspectWeapon ? WeaponCamLookAtOffset : OperatorCamLookAtOffset);
                _showcaseCamera.transform.localPosition = camPos;
                _showcaseCamera.transform.LookAt(lookAt);
                _showcaseCamera.fieldOfView = inspectWeapon ? 34f : 32f;
            }
            if (_rimLight != null)
            {
                _rimLight.intensity = inspectWeapon ? 1.35f : 1.0f;
            }
            if (_turntable != null)
            {
                _turntable.localRotation = Quaternion.Euler(0f, _yaw, 0f);
            }
        }

        private void RebuildStageModels()
        {
            ClearModelInstances();

            GameObject opPrefab = ResolveOperatorPrefab(_activeOperatorId, out string prefabName);
            ResolvedOperatorPrefabName = prefabName;

            if (opPrefab != null && _operatorContainer != null)
            {
                _operatorInstance = Instantiate(opPrefab, _operatorContainer.transform, false);
                _operatorInstance.name = "ShowcaseOperator_" + _activeOperatorId;
                _operatorInstance.transform.localPosition = Vector3.zero;
                _operatorInstance.transform.localRotation = Quaternion.identity;
                StripColliders(_operatorInstance);

                Animator anim = _operatorInstance.GetComponentInChildren<Animator>(true);
                if (anim != null)
                {
                    anim.applyRootMotion = false;
                }

                ConvertUrpLitToWebSafe(_operatorInstance, _modelMaterials);
                NormalizeAndGroundOnTurntable(_operatorInstance, 1.85f);
                ApplyAccentToOperatorSlot(_operatorInstance, _currentAccentColor);
                SetLayerRecursively(_operatorInstance, PreviewLayer);
            }

            GameObject wpnPrefab = LoadWeaponPrefab(_activeWeaponId);
            if (wpnPrefab != null && _operatorContainer != null)
            {
                ArenaRuntimeBootstrap.BotWeaponGripSpec grip = ArenaRuntimeBootstrap.GetBotWeaponGripSpec(_activeWeaponId);
                var mount = new GameObject("ShowcaseWeaponMount");
                mount.transform.SetParent(_operatorContainer.transform, false);
                mount.transform.localPosition = grip.MountLocalPos;
                mount.transform.localRotation = Quaternion.Euler(grip.LocalEuler);
                mount.transform.localScale = Vector3.one;

                _heldWeaponInstance = Instantiate(wpnPrefab, mount.transform, false);
                _heldWeaponInstance.name = "ShowcaseHeldWeapon_" + _activeWeaponId;
                _heldWeaponInstance.transform.localPosition = Vector3.zero;
                _heldWeaponInstance.transform.localRotation = Quaternion.identity;
                _heldWeaponInstance.transform.localScale = Vector3.one;
                StripColliders(_heldWeaponInstance);
                ConvertUrpLitToWebSafe(_heldWeaponInstance, _modelMaterials);
                SetLayerRecursively(mount, PreviewLayer);
            }

            if (wpnPrefab != null && _weaponInspectMount != null)
            {
                _inspectWeaponInstance = Instantiate(wpnPrefab, _weaponInspectMount.transform, false);
                _inspectWeaponInstance.name = "ShowcaseInspectWeapon_" + _activeWeaponId;
                _inspectWeaponInstance.transform.localPosition = Vector3.zero;
                _inspectWeaponInstance.transform.localRotation = Quaternion.identity;
                _inspectWeaponInstance.transform.localScale = Vector3.one;
                StripColliders(_inspectWeaponInstance);
                ConvertUrpLitToWebSafe(_inspectWeaponInstance, _modelMaterials);
                NormalizeAndCenterOnMount(_inspectWeaponInstance, 0.96f);
                SetLayerRecursively(_inspectWeaponInstance, PreviewLayer);
            }
        }

        public static GameObject ResolveOperatorPrefab(string operatorId, out string resolvedPrefabName)
        {
            string requested = string.IsNullOrWhiteSpace(operatorId) ? "op_vanguard" : operatorId.Trim();
            if (string.Equals(requested, "op_mercenary", StringComparison.OrdinalIgnoreCase)
                || string.Equals(requested, "op_proxy", StringComparison.OrdinalIgnoreCase))
            {
                GameObject proxy = Resources.Load<GameObject>("Operators/op_proxy");
                if (proxy != null)
                {
                    resolvedPrefabName = "op_proxy";
                    return proxy;
                }
            }

            GameObject direct = Resources.Load<GameObject>("Operators/" + requested);
            if (direct != null)
            {
                resolvedPrefabName = requested;
                return direct;
            }

            resolvedPrefabName = "op_vanguard";
            return Resources.Load<GameObject>("Operators/op_vanguard");
        }

        private static GameObject LoadWeaponPrefab(string weaponId)
        {
            if (string.IsNullOrWhiteSpace(weaponId))
            {
                return null;
            }

            return Resources.Load<GameObject>("Weapons/" + weaponId.Trim());
        }

        private void ClearModelInstances()
        {
            if (_operatorContainer != null)
            {
                for (int i = _operatorContainer.transform.childCount - 1; i >= 0; i--)
                {
                    SafeDestroy(_operatorContainer.transform.GetChild(i).gameObject);
                }
            }

            if (_weaponInspectMount != null)
            {
                for (int i = _weaponInspectMount.transform.childCount - 1; i >= 0; i--)
                {
                    SafeDestroy(_weaponInspectMount.transform.GetChild(i).gameObject);
                }
            }

            _operatorInstance = null;
            _heldWeaponInstance = null;
            _inspectWeaponInstance = null;

            for (int i = 0; i < _modelMaterials.Count; i++)
            {
                if (_modelMaterials[i] != null)
                {
                    SafeDestroy(_modelMaterials[i]);
                }
            }
            _modelMaterials.Clear();
        }

        /// <summary>
        /// Shared helper converting URP/Lit materials to WebGL-safe WeaponSurface materials
        /// and applying the operator's accent color onto material slot 1 (or slot 0 fallback).
        /// Reused by both OperatorShowcasePreview and StudioBootstrap.RefreshHangarHero().
        /// </summary>
        public static void ApplyOperatorAccentAndWebSafeMaterials(
            GameObject root,
            Color accentColor,
            List<Material> matBucket = null)
        {
            if (root == null)
            {
                return;
            }

            ConvertUrpLitToWebSafeStatic(root, accentColor, matBucket);
            ApplyAccentToOperatorSlot(root, accentColor);
        }

        private void ConvertUrpLitToWebSafe(GameObject root, List<Material> matBucket)
        {
            ConvertUrpLitToWebSafeStatic(root, _currentAccentColor, matBucket);
        }

        private static void ConvertUrpLitToWebSafeStatic(GameObject root, Color accentColor, List<Material> matBucket)
        {
            Shader weaponShader = TacticalShaderIds.FindWeaponSurfaceShader();
            if (weaponShader == null || weaponShader.name == TacticalShaderIds.UrpLitFallbackShaderName)
            {
                return;
            }

            Renderer[] renderers = root.GetComponentsInChildren<Renderer>(true);
            for (int r = 0; r < renderers.Length; r++)
            {
                Renderer renderer = renderers[r];
                if (renderer == null)
                {
                    continue;
                }

                Material[] mats = renderer.sharedMaterials;
                if (mats == null || mats.Length == 0)
                {
                    continue;
                }

                bool changed = false;
                for (int m = 0; m < mats.Length; m++)
                {
                    Material src = mats[m];
                    if (src == null || src.shader == null || src.shader.name != TacticalShaderIds.UrpLitFallbackShaderName)
                    {
                        continue;
                    }

                    Color baseColor = src.HasProperty(TacticalShaderIds.BaseColor)
                        ? src.GetColor(TacticalShaderIds.BaseColor)
                        : new Color(0.24f, 0.28f, 0.34f, 1f);
                    baseColor = new Color(
                        Mathf.Max(0.22f, baseColor.r),
                        Mathf.Max(0.25f, baseColor.g),
                        Mathf.Max(0.30f, baseColor.b),
                        1f);

                    var webSafeMat = new Material(weaponShader)
                    {
                        name = src.name + "_ShowcaseWebSafe"
                    };
                    webSafeMat.SetColor(TacticalShaderIds.BaseColor, baseColor);
                    webSafeMat.SetFloat(TacticalShaderIds.Metallic, 0.35f);
                    webSafeMat.SetFloat(TacticalShaderIds.Smoothness, 0.48f);
                    webSafeMat.SetColor(TacticalShaderIds.AccentColor, accentColor);
                    webSafeMat.SetFloat(TacticalShaderIds.AccentIntensity, 0.85f);
                    if (src.HasProperty(TacticalShaderIds.BaseMap))
                    {
                        Texture tex = src.GetTexture(TacticalShaderIds.BaseMap);
                        if (tex != null)
                        {
                            webSafeMat.SetTexture(TacticalShaderIds.BaseMap, tex);
                        }
                    }

                    mats[m] = webSafeMat;
                    matBucket?.Add(webSafeMat);
                    changed = true;
                }

                if (changed)
                {
                    renderer.sharedMaterials = mats;
                }
            }
        }

        private static void ApplyAccentToOperatorSlot(GameObject operatorRoot, Color accentColor)
        {
            if (operatorRoot == null)
            {
                return;
            }

            Renderer[] renderers = operatorRoot.GetComponentsInChildren<Renderer>(true);
            for (int i = 0; i < renderers.Length; i++)
            {
                Renderer r = renderers[i];
                if (r == null || r.sharedMaterials == null)
                {
                    continue;
                }

                if (r.sharedMaterials.Length > 1)
                {
                    var block = new MaterialPropertyBlock();
                    r.GetPropertyBlock(block, 1);
                    block.SetColor(TacticalShaderIds.TeamAccent, accentColor);
                    block.SetColor(TacticalShaderIds.AccentColor, accentColor);
                    block.SetColor(TacticalShaderIds.BaseColor, accentColor);
                    r.SetPropertyBlock(block, 1);
                }
                else
                {
                    Material mat = r.sharedMaterials[0];
                    if (mat != null && mat.HasProperty(TacticalShaderIds.AccentColor))
                    {
                        var block = new MaterialPropertyBlock();
                        r.GetPropertyBlock(block, 0);
                        block.SetColor(TacticalShaderIds.AccentColor, accentColor);
                        r.SetPropertyBlock(block, 0);
                    }
                }
            }
        }

        private void NormalizeAndGroundOnTurntable(GameObject instance, float targetHeight)
        {
            Renderer[] renderers = instance.GetComponentsInChildren<Renderer>(true);
            if (renderers.Length == 0)
            {
                return;
            }

            Bounds bounds = CalculateBounds(renderers);
            if (bounds.size.y > 0.05f)
            {
                float scale = targetHeight / bounds.size.y;
                instance.transform.localScale *= scale;
                bounds = CalculateBounds(renderers);
                float floorY = _turntable.position.y;
                instance.transform.position += Vector3.up * (floorY - bounds.min.y);
            }
        }

        private static void NormalizeAndCenterOnMount(GameObject instance, float targetLongestSide)
        {
            Renderer[] renderers = instance.GetComponentsInChildren<Renderer>(true);
            if (renderers.Length == 0)
            {
                return;
            }

            Bounds bounds = CalculateBounds(renderers);
            float longest = Mathf.Max(bounds.size.x, Mathf.Max(bounds.size.y, bounds.size.z));
            if (longest > 0.01f)
            {
                float scale = targetLongestSide / longest;
                instance.transform.localScale *= scale;
                bounds = CalculateBounds(renderers);
                Vector3 mountWorld = instance.transform.parent != null ? instance.transform.parent.position : Vector3.zero;
                instance.transform.position += mountWorld - bounds.center;
            }
        }

        private static Bounds CalculateBounds(Renderer[] renderers)
        {
            Bounds bounds = renderers[0].bounds;
            for (int i = 1; i < renderers.Length; i++)
            {
                bounds.Encapsulate(renderers[i].bounds);
            }
            return bounds;
        }

        private void Update()
        {
            if (!Application.isPlaying || _turntable == null)
            {
                return;
            }

            float spinSpeed = _focusMode == ShowcaseFocusMode.WeaponInspect ? 28f : 22f;
            _yaw += Time.unscaledDeltaTime * spinSpeed;
            _turntable.localRotation = Quaternion.Euler(0f, _yaw, 0f);
        }

        public void OnDrag(PointerEventData eventData)
        {
            _yaw -= eventData.delta.x * 0.45f;
            if (_turntable != null)
            {
                _turntable.localRotation = Quaternion.Euler(0f, _yaw, 0f);
            }
        }

        public void SetOperatorAccent(Color accentColor)
        {
            _currentAccentColor = accentColor;
            if (_rimLight != null)
            {
                _rimLight.color = accentColor;
            }

            ApplyAccentToOperatorSlot(_operatorInstance, accentColor);

            if (_stageRoot == null)
            {
                return;
            }

            Renderer[] renderers = _stageRoot.GetComponentsInChildren<Renderer>(true);
            for (int i = 0; i < renderers.Length; i++)
            {
                Renderer r = renderers[i];
                if (r == null || r.sharedMaterial == null)
                {
                    continue;
                }

                if (r.gameObject.name.Contains("Ring"))
                {
                    Material mat = r.sharedMaterial;
                    mat.color = accentColor;
                    if (mat.HasProperty(TacticalShaderIds.BaseColor))
                    {
                        mat.SetColor(TacticalShaderIds.BaseColor, accentColor);
                    }
                }
                else if (r.gameObject.name.Contains("Pedestal"))
                {
                    Material mat = r.sharedMaterial;
                    if (mat.HasProperty(TacticalShaderIds.TeamColor))
                    {
                        mat.SetColor(TacticalShaderIds.TeamColor, accentColor);
                    }
                }
            }
        }

        private static void StripColliders(GameObject root)
        {
            Collider[] cols = root.GetComponentsInChildren<Collider>(true);
            for (int i = 0; i < cols.Length; i++)
            {
                SafeDestroy(cols[i]);
            }
        }

        private static void SetLayerRecursively(GameObject go, int layer)
        {
            go.layer = layer;
            foreach (Transform child in go.transform)
            {
                SetLayerRecursively(child.gameObject, layer);
            }
        }

        private static void SafeDestroy(UnityEngine.Object obj)
        {
            if (obj == null)
            {
                return;
            }

            if (Application.isPlaying)
            {
                Destroy(obj);
            }
            else
            {
                DestroyImmediate(obj);
            }
        }

        private void OnDestroy()
        {
            Dispose();
        }

        public void Dispose()
        {
            ClearModelInstances();

            for (int i = 0; i < _ownedMaterials.Count; i++)
            {
                if (_ownedMaterials[i] != null)
                {
                    SafeDestroy(_ownedMaterials[i]);
                }
            }
            _ownedMaterials.Clear();

            if (_stageRoot != null)
            {
                SafeDestroy(_stageRoot);
                _stageRoot = null;
            }

            if (_renderTexture != null)
            {
                _renderTexture.Release();
                SafeDestroy(_renderTexture);
                _renderTexture = null;
            }
        }
    }
}
