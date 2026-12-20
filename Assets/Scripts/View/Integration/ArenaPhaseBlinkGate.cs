using FPS.Core.Models;
using UnityEngine;

namespace VanguardBreach.View.Integration
{
    /// <summary>
    /// Laser-barrier flank gate that can be bypassed using PhaseBlink.
    /// </summary>
    public sealed class ArenaPhaseBlinkGate : MonoBehaviour
    {
        private Renderer _barrierRenderer;

        public void Initialize(Renderer barrierRenderer)
        {
            _barrierRenderer = barrierRenderer;
            if (_barrierRenderer != null)
            {
                Shader unlit = Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Unlit/Color");
                if (unlit != null)
                {
                    var mat = new Material(unlit) { name = "Mat_PhaseBlinkGate" };
                    Color c = new Color(0.76f, 0.36f, 1.0f, 0.85f);
                    mat.color = c;
                    if (mat.HasProperty("_BaseColor"))
                    {
                        mat.SetColor("_BaseColor", c);
                    }
                    _barrierRenderer.sharedMaterial = mat;
                }
            }
        }
    }
}
