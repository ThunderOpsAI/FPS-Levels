using FPS.Core.Models;
using TMPro;
using UnityEngine;

namespace VanguardBreach.View.Integration
{
    /// <summary>
    /// World pickup for Story Mode traversal gadgets (Jetpack, JumpPad, GrapplingHook, PhaseBlink).
    /// Uses WebGL-safe Universal Render Pipeline/Unlit material.
    /// </summary>
    public sealed class TraversalGadgetPickup : MonoBehaviour
    {
        private TraversalGadgetType _gadgetType = TraversalGadgetType.None;
        private Transform _ringTransform;
        private bool _collected;

        public TraversalGadgetType GadgetType => _gadgetType;

        public void Initialize(TraversalGadgetType gadgetType)
        {
            _gadgetType = gadgetType;
            BuildVisual();
        }

        private void BuildVisual()
        {
            Color accent = GetAccentColor(_gadgetType);
            GameObject ring = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            ring.name = "GadgetRing";
            ring.transform.SetParent(transform, false);
            ring.transform.localPosition = new Vector3(0f, 0.75f, 0f);
            ring.transform.localScale = new Vector3(0.9f, 0.08f, 0.9f);
            Collider ringCol = ring.GetComponent<Collider>();
            if (ringCol != null)
            {
                Destroy(ringCol);
            }

            Shader unlit = Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Unlit/Color");
            if (unlit != null)
            {
                var mat = new Material(unlit) { name = "Mat_GadgetPickup_" + _gadgetType };
                mat.color = accent;
                if (mat.HasProperty("_BaseColor"))
                {
                    mat.SetColor("_BaseColor", accent);
                }
                ring.GetComponent<Renderer>().sharedMaterial = mat;
            }

            _ringTransform = ring.transform;

            var labelGo = new GameObject("GadgetLabel", typeof(TextMeshPro));
            labelGo.transform.SetParent(transform, false);
            labelGo.transform.localPosition = new Vector3(0f, 1.45f, 0f);
            var tmp = labelGo.GetComponent<TextMeshPro>();
            tmp.text = TraversalGadgetEnvelope.GetBadgeLabel(_gadgetType);
            tmp.fontSize = 3.2f;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.color = accent;
        }

        private void Update()
        {
            if (_collected || _ringTransform == null)
            {
                return;
            }

            _ringTransform.Rotate(0f, 90f * Time.deltaTime, 0f, Space.Self);
            _ringTransform.localPosition = new Vector3(0f, 0.75f + Mathf.Sin(Time.time * 2.5f) * 0.12f, 0f);

            if (ArenaFirstPersonController.ActivePlayerTransform != null)
            {
                float distSq = (ArenaFirstPersonController.ActivePlayerTransform.position - transform.position).sqrMagnitude;
                if (distSq <= 4.0f)
                {
                    TryCollect();
                }
            }
        }

        public void TryCollect()
        {
            if (_collected || _gadgetType == TraversalGadgetType.None)
            {
                return;
            }

            ArenaTraversalController traversal = FindFirstObjectByType<ArenaTraversalController>();
            if (traversal == null || traversal.HasGadget(_gadgetType))
            {
                return;
            }

            if (traversal.TryUnlockStoryGadget(_gadgetType))
            {
                _collected = true;
                gameObject.SetActive(false);
            }
        }

        private static Color GetAccentColor(TraversalGadgetType gadget)
        {
            switch (gadget)
            {
                case TraversalGadgetType.Jetpack: return new Color(0.20f, 0.85f, 1.0f, 1f);
                case TraversalGadgetType.JumpPad: return new Color(0.22f, 0.96f, 0.55f, 1f);
                case TraversalGadgetType.GrapplingHook: return new Color(1.0f, 0.72f, 0.18f, 1f);
                case TraversalGadgetType.PhaseBlink: return new Color(0.76f, 0.36f, 1.0f, 1f);
                default: return Color.white;
            }
        }
    }
}
