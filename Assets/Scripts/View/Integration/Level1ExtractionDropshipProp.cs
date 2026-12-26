using UnityEngine;
using VanguardBreach.View.Art;

namespace VanguardBreach.View.Integration
{
    /// <summary>
    /// Sector 6 Valkyrie-4 extraction dropship set-piece hovering near (-54, 11, 60).
    /// Non-colliding articulated hull with twin tilt-thrusters, hover bobbing,
    /// navigation strobes, and an emerald landing-beacon finale state.
    /// </summary>
    public sealed class Level1ExtractionDropshipProp : MonoBehaviour
    {
        private Vector3 _basePosition;
        private Material _beaconMat;
        private Material _thrusterMat;
        private bool _finaleActive;
        private GameObject _landingBeam;

        public bool IsFinaleActive => _finaleActive;
        public Vector3 HoverBasePosition => _basePosition;

        public void Build(Vector3 hoverWorldPos)
        {
            _basePosition = hoverWorldPos;
            transform.position = hoverWorldPos;
            transform.rotation = Quaternion.Euler(4f, 145f, 0f);

            Shader litShader = TacticalShaderIds.FindArenaTrimShader();
            Shader unlitShader = TacticalShaderIds.FindUrpUnlitShader();

            var hullMat = new Material(litShader) { name = "Valkyrie4_HullMat" };
            hullMat.color = new Color(0.14f, 0.18f, 0.23f, 1f);
            if (hullMat.HasProperty(TacticalShaderIds.BaseColor))
                hullMat.SetColor(TacticalShaderIds.BaseColor, hullMat.color);
            if (hullMat.HasProperty(TacticalShaderIds.TeamColor))
                hullMat.SetColor(TacticalShaderIds.TeamColor, new Color(0.22f, 0.80f, 1f, 1f));

            _thrusterMat = new Material(unlitShader) { name = "Valkyrie4_ThrusterMat" };
            Color cyan = new Color(0.22f, 0.86f, 1f, 1f);
            _thrusterMat.color = cyan;
            if (_thrusterMat.HasProperty(TacticalShaderIds.BaseColor))
                _thrusterMat.SetColor(TacticalShaderIds.BaseColor, cyan);

            _beaconMat = new Material(unlitShader) { name = "Valkyrie4_BeaconMat" };
            Color amber = new Color(1f, 0.65f, 0.16f, 1f);
            _beaconMat.color = amber;
            if (_beaconMat.HasProperty(TacticalShaderIds.BaseColor))
                _beaconMat.SetColor(TacticalShaderIds.BaseColor, amber);

            // Fuselage & nose cockpit
            CreatePart(PrimitiveType.Cube, "Fuselage", new Vector3(0f, 0f, 0f), new Vector3(4.2f, 2.6f, 11.2f), hullMat);
            CreatePart(PrimitiveType.Cube, "CockpitNose", new Vector3(0f, -0.25f, 6.5f), new Vector3(2.8f, 1.8f, 3.0f), hullMat);
            CreatePart(PrimitiveType.Cube, "CanopyVisor", new Vector3(0f, 0.35f, 6.9f), new Vector3(2.4f, 0.55f, 2.1f), _thrusterMat);

            // Swept wings & twin tilt-thruster nacelles
            CreatePart(PrimitiveType.Cube, "WingPort", new Vector3(-4.6f, 0.45f, -0.5f), new Vector3(5.4f, 0.45f, 3.4f), hullMat);
            CreatePart(PrimitiveType.Cube, "WingStarboard", new Vector3(4.6f, 0.45f, -0.5f), new Vector3(5.4f, 0.45f, 3.4f), hullMat);

            CreatePart(PrimitiveType.Cylinder, "NacellePort", new Vector3(-7.0f, 0.25f, -0.5f), new Vector3(1.8f, 2.2f, 1.8f), hullMat);
            CreatePart(PrimitiveType.Cylinder, "NacelleStarboard", new Vector3(7.0f, 0.25f, -0.5f), new Vector3(1.8f, 2.2f, 1.8f), hullMat);

            // Twin glowing thruster cones
            CreatePart(PrimitiveType.Cylinder, "ThrusterGlowPort", new Vector3(-7.0f, -1.8f, -0.5f), new Vector3(1.25f, 1.6f, 1.25f), _thrusterMat);
            CreatePart(PrimitiveType.Cylinder, "ThrusterGlowStarboard", new Vector3(7.0f, -1.8f, -0.5f), new Vector3(1.25f, 1.6f, 1.25f), _thrusterMat);

            // Tail fins & nav strobes
            CreatePart(PrimitiveType.Cube, "TailFinPort", new Vector3(-2.1f, 2.1f, -4.8f), new Vector3(0.4f, 2.6f, 2.4f), hullMat);
            CreatePart(PrimitiveType.Cube, "TailFinStarboard", new Vector3(2.1f, 2.1f, -4.8f), new Vector3(0.4f, 2.6f, 2.4f), hullMat);
            CreatePart(PrimitiveType.Sphere, "NavStrobePort", new Vector3(-7.8f, 0.8f, 0.6f), Vector3.one * 0.45f, _beaconMat);
            CreatePart(PrimitiveType.Sphere, "NavStrobeStarboard", new Vector3(7.8f, 0.8f, 0.6f), Vector3.one * 0.45f, _beaconMat);

            // Extraction landing beacon ring (hidden/dim until Sector 6 finale activates)
            _landingBeam = CreatePart(PrimitiveType.Cylinder, "ExtractionLandingRing", new Vector3(0f, -8.6f, 0f), new Vector3(8.5f, 0.12f, 8.5f), _beaconMat);
            _landingBeam.SetActive(false);
        }

        public void ActivateExtractionFinale()
        {
            _finaleActive = true;
            Color emerald = new Color(0.18f, 0.98f, 0.56f, 1f);
            if (_beaconMat != null)
            {
                _beaconMat.color = emerald;
                if (_beaconMat.HasProperty(TacticalShaderIds.BaseColor))
                    _beaconMat.SetColor(TacticalShaderIds.BaseColor, emerald);
            }
            if (_thrusterMat != null)
            {
                _thrusterMat.color = new Color(0.35f, 0.98f, 0.72f, 1f);
                if (_thrusterMat.HasProperty(TacticalShaderIds.BaseColor))
                    _thrusterMat.SetColor(TacticalShaderIds.BaseColor, _thrusterMat.color);
            }
            if (_landingBeam != null)
            {
                _landingBeam.SetActive(true);
            }
        }

        private void Update()
        {
            float bob = Mathf.Sin(Time.time * 1.1f) * 0.45f;
            float roll = Mathf.Sin(Time.time * 0.75f) * 1.6f;
            transform.position = _basePosition + new Vector3(0f, bob, 0f);
            transform.rotation = Quaternion.Euler(4f, 145f, roll);

            if (_beaconMat != null && !_finaleActive)
            {
                float strobe = 0.45f + 0.55f * Mathf.Abs(Mathf.Sin(Time.time * 3.4f));
                Color c = new Color(1f, 0.65f * strobe, 0.16f, 1f);
                _beaconMat.color = c;
                if (_beaconMat.HasProperty(TacticalShaderIds.BaseColor))
                    _beaconMat.SetColor(TacticalShaderIds.BaseColor, c);
            }
        }

        private GameObject CreatePart(PrimitiveType type, string name, Vector3 localPos, Vector3 localScale, Material mat)
        {
            GameObject go = GameObject.CreatePrimitive(type);
            go.name = name;
            go.transform.SetParent(transform, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = localScale;
            if (go.TryGetComponent(out Collider col)) col.enabled = false;
            if (go.TryGetComponent(out Renderer r) && mat != null) r.sharedMaterial = mat;
            return go;
        }
    }
}
