using UnityEngine;

namespace VanguardBreach.View.Integration
{
    /// <summary>
    /// Mobile-first pooled particle/decal player wired to the 4 verified M_vfx_* materials
    /// under Assets/Resources/VFX/ (muzzle flash, smoke puff, spark, scorch decal).
    /// Zero per-shot allocations and zero realtime lights.
    /// </summary>
    public sealed class PooledVfxPlayer : MonoBehaviour
    {
        public const string MuzzleFlashMatPath = "VFX/M_vfx_muzzle_flash";
        public const string SmokePuffMatPath = "VFX/M_vfx_smoke_puff";
        public const string SparkMatPath = "VFX/M_vfx_spark";
        public const string ScorchDecalMatPath = "VFX/M_vfx_scorch_decal";

        private const int ScorchPoolSize = 12;

        private ParticleSystem _muzzleFlashPs;
        private ParticleSystem _smokePuffPs;
        private ParticleSystem _sparkPs;
        private GameObject[] _scorchPool;
        private Material _scorchMat;
        private int _scorchIndex;

        public bool AreMaterialsLoaded { get; private set; }

        private void Awake()
        {
            Initialize();
        }

        public void Initialize()
        {
            if (_muzzleFlashPs != null)
            {
                return;
            }

            Material flashMat = Resources.Load<Material>(MuzzleFlashMatPath);
            Material smokeMat = Resources.Load<Material>(SmokePuffMatPath);
            Material sparkMat = Resources.Load<Material>(SparkMatPath);
            _scorchMat = Resources.Load<Material>(ScorchDecalMatPath);

            AreMaterialsLoaded = flashMat != null && smokeMat != null && sparkMat != null && _scorchMat != null;

            _muzzleFlashPs = CreatePoolEmitter("VfxPool_MuzzleFlash", flashMat, 0.06f, 0.22f, 0.5f, 8);
            _smokePuffPs = CreatePoolEmitter("VfxPool_SmokePuff", smokeMat, 0.65f, 0.45f, 1.4f, 16);
            _sparkPs = CreatePoolEmitter("VfxPool_Spark", sparkMat, 0.22f, 0.09f, 4.5f, 24);

            _scorchPool = new GameObject[ScorchPoolSize];
            for (int i = 0; i < ScorchPoolSize; i++)
            {
                var quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
                quad.name = $"VfxPool_Scorch_{i}";
                quad.transform.SetParent(transform, false);
                quad.transform.localScale = Vector3.one * 0.35f;
                var col = quad.GetComponent<Collider>();
                if (col != null)
                {
                    if (Application.isPlaying) Destroy(col);
                    else DestroyImmediate(col);
                }

                var rend = quad.GetComponent<MeshRenderer>();
                if (rend != null && _scorchMat != null)
                {
                    rend.sharedMaterial = _scorchMat;
                    rend.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                    rend.receiveShadows = false;
                }

                quad.SetActive(false);
                _scorchPool[i] = quad;
            }
        }

        public void EmitMuzzleFlash(Vector3 pos, Vector3 forward)
        {
            Initialize();
            EmitAt(_muzzleFlashPs, pos, forward, 1);
        }

        public void EmitSmokePuff(Vector3 pos, Vector3 normal, int count = 2)
        {
            Initialize();
            EmitAt(_smokePuffPs, pos, normal, count);
        }

        public void EmitSparks(Vector3 pos, Vector3 normal, int count = 6)
        {
            Initialize();
            EmitAt(_sparkPs, pos, normal, count);
        }

        public void PlaceScorchDecal(Vector3 pos, Vector3 normal, float size = 0.35f)
        {
            Initialize();
            if (_scorchPool == null || _scorchPool.Length == 0)
            {
                return;
            }

            GameObject quad = _scorchPool[_scorchIndex];
            _scorchIndex = (_scorchIndex + 1) % _scorchPool.Length;
            quad.transform.position = pos + normal * 0.012f;
            quad.transform.rotation = Quaternion.LookRotation(-normal);
            quad.transform.localScale = Vector3.one * size;
            quad.SetActive(true);
        }

        private static void EmitAt(ParticleSystem ps, Vector3 pos, Vector3 dir, int count)
        {
            if (ps == null)
            {
                return;
            }

            ps.transform.position = pos;
            if (dir.sqrMagnitude > 0.0001f)
            {
                ps.transform.rotation = Quaternion.LookRotation(dir.normalized);
            }

            ps.Emit(count);
        }

        private ParticleSystem CreatePoolEmitter(
            string name,
            Material mat,
            float lifetime,
            float startSize,
            float startSpeed,
            int maxParticles)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            var ps = go.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.playOnAwake = false;
            main.loop = false;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.startLifetime = lifetime;
            main.startSize = startSize;
            main.startSpeed = startSpeed;
            main.maxParticles = maxParticles;

            var emission = ps.emission;
            emission.enabled = false;

            var shape = ps.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 18f;
            shape.radius = 0.02f;

            var rend = go.GetComponent<ParticleSystemRenderer>();
            if (rend != null)
            {
                if (mat != null)
                {
                    rend.sharedMaterial = mat;
                }
                rend.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                rend.receiveShadows = false;
            }

            return ps;
        }
    }
}
