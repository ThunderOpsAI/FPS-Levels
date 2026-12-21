using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;
using VanguardBreach.View.Art;
using VanguardBreach.View.UI;

namespace VanguardBreach.View.Integration
{
    /// <summary>
    /// Renders a live 3D rotating operator turntable onto a RawImage via an isolated
    /// Layer 31 RenderTexture camera so it never overlaps or clears the main UI/hangar.
    /// </summary>
    [ExecuteAlways]
    public sealed class OperatorShowcasePreview : MonoBehaviour, IDragHandler, IDisposable
    {
        private const int PreviewLayer = 31;
        private static readonly Vector3 StageOrigin = new Vector3(0f, -500f, 0f);

        private RenderTexture _renderTexture;
        private GameObject _stageRoot;
        private Transform _turntable;
        private Light _rimLight;
        private readonly List<Material> _ownedMaterials = new List<Material>();
        private float _yaw = 165f;
        private Color _currentAccentColor = new Color(0.18f, 0.76f, 1f, 1f);

        public Color CurrentAccentColor => _currentAccentColor;
        public RenderTexture PreviewRenderTexture => _renderTexture;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        public static void RegisterLoadingScreenBinder()
        {
            LoadingScreenOverlay.OperatorPreviewBinder = AttachWithAccent;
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
            camGo.transform.localPosition = new Vector3(0f, 1.15f, 3.1f);
            camGo.transform.LookAt(StageOrigin + new Vector3(0f, 0.96f, 0f));

            Camera cam = camGo.GetComponent<Camera>();
            cam.targetTexture = _renderTexture;
            cam.cullingMask = 1 << PreviewLayer;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.02f, 0.04f, 0.07f, 1f);
            cam.fieldOfView = 32f;

            var keyLightGo = new GameObject("ShowcaseKeyLight", typeof(Light));
            keyLightGo.transform.SetParent(_stageRoot.transform, false);
            keyLightGo.transform.rotation = Quaternion.Euler(32f, 145f, 0f);
            Light key = keyLightGo.GetComponent<Light>();
            key.type = LightType.Directional;
            key.cullingMask = 1 << PreviewLayer;
            key.color = new Color(0.85f, 0.92f, 1f, 1f);
            key.intensity = 1.35f;

            var rimLightGo = new GameObject("ShowcaseRimLight", typeof(Light));
            rimLightGo.transform.SetParent(_stageRoot.transform, false);
            rimLightGo.transform.rotation = Quaternion.Euler(15f, -35f, 0f);
            Light rim = rimLightGo.GetComponent<Light>();
            rim.type = LightType.Directional;
            rim.cullingMask = 1 << PreviewLayer;
            rim.color = new Color(0.20f, 0.72f, 1f, 1f);
            rim.intensity = 0.95f;
            _rimLight = rim;

            Shader trimShader = Shader.Find("VanguardBreach/URP/ArenaTrim") ?? Shader.Find("Universal Render Pipeline/Unlit");
            Shader unlitShader = Shader.Find("Universal Render Pipeline/Unlit") ?? trimShader;

            var pedestalMat = new Material(trimShader) { name = "ShowcasePedestalMat" };
            if (pedestalMat.HasProperty(TacticalShaderIds.BaseColor))
            {
                pedestalMat.SetColor(TacticalShaderIds.BaseColor, new Color(0.08f, 0.13f, 0.19f, 1f));
                pedestalMat.SetColor(TacticalShaderIds.GridColor, new Color(0.14f, 0.24f, 0.34f, 1f));
                pedestalMat.SetColor(TacticalShaderIds.TeamColor, new Color(0.18f, 0.76f, 1f, 1f));
            }
            pedestalMat.color = new Color(0.08f, 0.13f, 0.19f, 1f);
            _ownedMaterials.Add(pedestalMat);

            GameObject pedestal = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            pedestal.name = "ShowcasePedestal";
            pedestal.transform.SetParent(_stageRoot.transform, false);
            pedestal.transform.localPosition = new Vector3(0f, -0.08f, 0f);
            pedestal.transform.localScale = new Vector3(1.5f, 0.08f, 1.5f);
            if (pedestal.TryGetComponent(out Collider pCol))
            {
                if (Application.isPlaying) Destroy(pCol);
                else DestroyImmediate(pCol);
            }
            if (pedestal.TryGetComponent(out Renderer pRend))
            {
                pRend.sharedMaterial = pedestalMat;
            }
            SetLayerRecursively(pedestal, PreviewLayer);

            var ringMat = new Material(unlitShader) { name = "ShowcaseRingMat" };
            if (ringMat.HasProperty(TacticalShaderIds.BaseColor))
            {
                ringMat.SetColor(TacticalShaderIds.BaseColor, new Color(0.18f, 0.76f, 1f, 1f));
            }
            ringMat.color = new Color(0.18f, 0.76f, 1f, 1f);
            _ownedMaterials.Add(ringMat);

            GameObject ring = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            ring.name = "ShowcaseRing";
            ring.transform.SetParent(_stageRoot.transform, false);
            ring.transform.localPosition = new Vector3(0f, 0.005f, 0f);
            ring.transform.localScale = new Vector3(1.54f, 0.01f, 1.54f);
            if (ring.TryGetComponent(out Collider rCol))
            {
                if (Application.isPlaying) Destroy(rCol);
                else DestroyImmediate(rCol);
            }
            if (ring.TryGetComponent(out Renderer rRend))
            {
                rRend.sharedMaterial = ringMat;
            }
            SetLayerRecursively(ring, PreviewLayer);

            var turntableGo = new GameObject("OperatorTurntable");
            turntableGo.transform.SetParent(_stageRoot.transform, false);
            turntableGo.transform.localPosition = Vector3.zero;
            _turntable = turntableGo.transform;

            GameObject prefab = Resources.Load<GameObject>("Operators/op_vanguard");
            if (prefab != null)
            {
                GameObject instance = Instantiate(prefab, _turntable);
                instance.transform.localPosition = Vector3.zero;
                instance.transform.localRotation = Quaternion.identity;
                ConvertUrpLitToWebSafe(instance);
                NormalizeAndGroundOnTurntable(instance);
                SetLayerRecursively(instance, PreviewLayer);
            }
        }

        private void ConvertUrpLitToWebSafe(GameObject root)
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
                    webSafeMat.SetColor(TacticalShaderIds.AccentColor, new Color(0.18f, 0.76f, 1f, 1f));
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
                    _ownedMaterials.Add(webSafeMat);
                    changed = true;
                }

                if (changed)
                {
                    renderer.sharedMaterials = mats;
                }
            }
        }

        private void NormalizeAndGroundOnTurntable(GameObject instance)
        {
            Renderer[] renderers = instance.GetComponentsInChildren<Renderer>(true);
            if (renderers.Length == 0)
            {
                return;
            }

            Bounds bounds = renderers[0].bounds;
            for (int i = 1; i < renderers.Length; i++)
            {
                bounds.Encapsulate(renderers[i].bounds);
            }

            if (bounds.size.y > 0.05f)
            {
                float scale = 1.85f / bounds.size.y;
                instance.transform.localScale *= scale;

                bounds = renderers[0].bounds;
                for (int i = 1; i < renderers.Length; i++)
                {
                    bounds.Encapsulate(renderers[i].bounds);
                }

                float floorY = _turntable.position.y;
                instance.transform.position += Vector3.up * (floorY - bounds.min.y);
            }
        }

        private void Update()
        {
            if (!Application.isPlaying || _turntable == null)
            {
                return;
            }

            _yaw += Time.unscaledDeltaTime * 22f;
            _turntable.localRotation = Quaternion.Euler(0f, _yaw, 0f);
        }

        public void OnDrag(PointerEventData eventData)
        {
            _yaw -= eventData.delta.x * 0.45f;
        }

        public void SetOperatorAccent(Color accentColor)
        {
            _currentAccentColor = accentColor;
            if (_rimLight != null)
            {
                _rimLight.color = accentColor;
            }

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

        private static void SetLayerRecursively(GameObject go, int layer)
        {
            go.layer = layer;
            foreach (Transform child in go.transform)
            {
                SetLayerRecursively(child.gameObject, layer);
            }
        }

        private void OnDestroy()
        {
            Dispose();
        }

        public void Dispose()
        {
            for (int i = 0; i < _ownedMaterials.Count; i++)
            {
                if (_ownedMaterials[i] != null)
                {
                    if (Application.isPlaying)
                    {
                        Destroy(_ownedMaterials[i]);
                    }
                    else
                    {
                        DestroyImmediate(_ownedMaterials[i]);
                    }
                }
            }
            _ownedMaterials.Clear();

            if (_stageRoot != null)
            {
                if (Application.isPlaying)
                {
                    Destroy(_stageRoot);
                }
                else
                {
                    DestroyImmediate(_stageRoot);
                }
                _stageRoot = null;
            }
            if (_renderTexture != null)
            {
                _renderTexture.Release();
                if (Application.isPlaying)
                {
                    Destroy(_renderTexture);
                }
                else
                {
                    DestroyImmediate(_renderTexture);
                }
                _renderTexture = null;
            }
        }
    }
}
