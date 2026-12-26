using UnityEngine;

namespace VanguardBreach.View.Integration
{
    /// <summary>
    /// High-visibility testing highlight for active objectives across Level 1 and Level 2:
    /// vertical translucent light pillar + pulsing ground/emissive highlight ring.
    /// Automatically hidden when an objective completes or when EnableTestingHighlights is false.
    /// </summary>
    public sealed class ObjectiveHighlightBeacon : MonoBehaviour
    {
        public static bool EnableTestingHighlights = true;

        private GameObject _pillar;
        private GameObject _ring;
        private Material _mat;
        private Color _baseColor = new Color(0.20f, 0.88f, 1.0f, 0.32f);
        private bool _isObjectiveActive = true;
        private float _pillarHeight = 14f;

        public bool IsHighlightVisible => EnableTestingHighlights && _isObjectiveActive && _pillar != null && _pillar.activeSelf;

        public static ObjectiveHighlightBeacon AttachOrUpdate(
            GameObject target,
            Color color,
            float pillarHeight = 14f)
        {
            if (target == null)
            {
                return null;
            }

            var beacon = target.GetComponent<ObjectiveHighlightBeacon>();
            if (beacon == null)
            {
                beacon = target.AddComponent<ObjectiveHighlightBeacon>();
            }
            beacon.Configure(color, pillarHeight);
            return beacon;
        }

        public void Configure(Color color, float pillarHeight = 14f)
        {
            _baseColor = color;
            _pillarHeight = Mathf.Max(2f, pillarHeight);
            EnsureVisualsBuilt();
            ApplyVisibility();
        }

        public void SetObjectiveActive(bool active)
        {
            _isObjectiveActive = active;
            ApplyVisibility();
        }

        public void MarkCompleted()
        {
            SetObjectiveActive(false);
        }

        private void EnsureVisualsBuilt()
        {
            if (_pillar != null && _ring != null)
            {
                return;
            }

            Shader shader = Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Standard");
            if (shader == null)
            {
                return;
            }

            _mat = new Material(shader) { name = "ObjectiveHighlightBeacon_Mat" };
            SetMaterialColor(new Color(_baseColor.r, _baseColor.g, _baseColor.b, 0.30f));

            // Make translucent when shader supports it
            if (_mat.HasProperty("_Surface")) _mat.SetFloat("_Surface", 1f);
            if (_mat.HasProperty("_Blend")) _mat.SetFloat("_Blend", 0f);
            if (_mat.HasProperty("_SrcBlend")) _mat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
            if (_mat.HasProperty("_DstBlend")) _mat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            if (_mat.HasProperty("_ZWrite")) _mat.SetInt("_ZWrite", 0);
            _mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            _mat.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;

            _pillar = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            _pillar.name = "ObjectiveHighlightPillar";
            _pillar.transform.SetParent(transform, false);
            _pillar.transform.localPosition = new Vector3(0f, _pillarHeight * 0.5f, 0f);
            _pillar.transform.localScale = new Vector3(0.45f, _pillarHeight * 0.5f, 0.45f);
            DisableCollider(_pillar);
            if (_pillar.TryGetComponent(out Renderer pr)) pr.sharedMaterial = _mat;

            _ring = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            _ring.name = "ObjectiveHighlightRing";
            _ring.transform.SetParent(transform, false);
            _ring.transform.localPosition = new Vector3(0f, 0.08f, 0f);
            _ring.transform.localScale = new Vector3(2.8f, 0.04f, 2.8f);
            DisableCollider(_ring);
            if (_ring.TryGetComponent(out Renderer rr)) rr.sharedMaterial = _mat;
        }

        private void Update()
        {
            ApplyVisibility();
            if (!IsHighlightVisible)
            {
                return;
            }

            float pulse = 0.85f + 0.25f * Mathf.Sin(Time.unscaledTime * 3.5f);
            if (_ring != null)
            {
                _ring.transform.localScale = new Vector3(2.8f * pulse, 0.04f, 2.8f * pulse);
            }
            if (_mat != null)
            {
                float alpha = 0.18f + 0.16f * (0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 3.5f));
                SetMaterialColor(new Color(_baseColor.r, _baseColor.g, _baseColor.b, alpha));
            }
        }

        private void ApplyVisibility()
        {
            bool show = EnableTestingHighlights && _isObjectiveActive;
            if (_pillar != null && _pillar.activeSelf != show) _pillar.SetActive(show);
            if (_ring != null && _ring.activeSelf != show) _ring.SetActive(show);
        }

        private void SetMaterialColor(Color c)
        {
            if (_mat == null) return;
            _mat.color = c;
            if (_mat.HasProperty("_BaseColor")) _mat.SetColor("_BaseColor", c);
        }

        private static void DisableCollider(GameObject go)
        {
            if (go != null && go.TryGetComponent(out Collider col))
            {
                col.enabled = false;
            }
        }

        private void OnDestroy()
        {
            if (_mat != null)
            {
                if (Application.isPlaying) Destroy(_mat);
                else DestroyImmediate(_mat);
            }
        }
    }
}
