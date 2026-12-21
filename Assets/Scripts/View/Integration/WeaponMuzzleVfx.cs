using UnityEngine;

namespace VanguardBreach.View.Integration
{
    /// <summary>
    /// Mobile-first muzzle flash and tracer VFX using pooled/reused URP Unlit primitives
    /// (no realtime point lights, zero per-shot allocations).
    /// </summary>
    public sealed class WeaponMuzzleVfx : MonoBehaviour
    {
        private const float FlashDurationSec = 0.045f;
        private const float TracerDurationSec = 0.06f;

        private GameObject _flashObject;
        private LineRenderer _tracerLine;
        private Material _vfxMaterial;
        private float _flashTimer;
        private float _tracerTimer;

        private void Awake()
        {
            EnsurePrimitives();
        }

        public void PlayShot(Vector3 muzzlePosition, Vector3 muzzleForward, Vector3 targetPoint, Color? tracerColor = null)
        {
            EnsurePrimitives();

            if (_flashObject != null)
            {
                _flashObject.transform.position = muzzlePosition;
                if (muzzleForward.sqrMagnitude > 0.0001f)
                {
                    _flashObject.transform.rotation = Quaternion.LookRotation(muzzleForward.normalized);
                }

                _flashObject.SetActive(true);
                _flashTimer = FlashDurationSec;
            }

            if (_tracerLine != null)
            {
                if (tracerColor.HasValue)
                {
                    Color c = tracerColor.Value;
                    _tracerLine.startColor = c;
                    _tracerLine.endColor = new Color(c.r, c.g, c.b, 0.25f);
                    if (_tracerLine.sharedMaterial != null)
                    {
                        _tracerLine.sharedMaterial.color = c;
                        if (_tracerLine.sharedMaterial.HasProperty("_BaseColor"))
                        {
                            _tracerLine.sharedMaterial.SetColor("_BaseColor", c);
                        }
                    }
                }

                _tracerLine.SetPosition(0, muzzlePosition);
                _tracerLine.SetPosition(1, targetPoint);
                _tracerLine.enabled = true;
                _tracerTimer = TracerDurationSec;
            }
        }

        private void Update()
        {
            if (_flashTimer > 0f)
            {
                _flashTimer -= Time.deltaTime;
                if (_flashTimer <= 0f && _flashObject != null)
                {
                    _flashObject.SetActive(false);
                }
            }

            if (_tracerTimer > 0f)
            {
                _tracerTimer -= Time.deltaTime;
                if (_tracerTimer <= 0f && _tracerLine != null)
                {
                    _tracerLine.enabled = false;
                }
            }
        }

        private void OnDestroy()
        {
            if (_flashObject != null)
            {
                if (Application.isPlaying) Destroy(_flashObject);
                else DestroyImmediate(_flashObject);
            }

            if (_tracerLine != null)
            {
                if (Application.isPlaying) Destroy(_tracerLine.gameObject);
                else DestroyImmediate(_tracerLine.gameObject);
            }

            if (_vfxMaterial != null)
            {
                if (Application.isPlaying) Destroy(_vfxMaterial);
                else DestroyImmediate(_vfxMaterial);
            }
        }

        private void EnsurePrimitives()
        {
            if (_vfxMaterial == null)
            {
                Shader shader = Shader.Find("Universal Render Pipeline/Unlit");
                if (shader == null)
                {
                    shader = Shader.Find("Unlit/Color");
                }

                _vfxMaterial = new Material(shader)
                {
                    name = "WeaponMuzzleVfx_Unlit",
                    color = new Color(0.45f, 0.92f, 1.0f, 1f)
                };
            }

            if (_flashObject == null)
            {
                _flashObject = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                _flashObject.name = "MuzzleFlash_Pooled";
                _flashObject.transform.localScale = new Vector3(0.06f, 0.06f, 0.14f);

                Collider col = _flashObject.GetComponent<Collider>();
                if (col != null)
                {
                    if (Application.isPlaying) Destroy(col);
                    else DestroyImmediate(col);
                }

                Renderer rend = _flashObject.GetComponent<Renderer>();
                if (rend != null)
                {
                    rend.sharedMaterial = _vfxMaterial;
                    rend.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                    rend.receiveShadows = false;
                }

                _flashObject.SetActive(false);
            }

            if (_tracerLine == null)
            {
                var tracerGo = new GameObject("MuzzleTracer_Pooled");
                _tracerLine = tracerGo.AddComponent<LineRenderer>();
                _tracerLine.positionCount = 2;
                _tracerLine.startWidth = 0.018f;
                _tracerLine.endWidth = 0.008f;
                _tracerLine.useWorldSpace = true;
                _tracerLine.sharedMaterial = _vfxMaterial;
                _tracerLine.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                _tracerLine.receiveShadows = false;
                _tracerLine.enabled = false;
            }
        }
    }
}
