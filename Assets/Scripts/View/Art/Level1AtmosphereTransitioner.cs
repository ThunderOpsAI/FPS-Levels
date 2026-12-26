using UnityEngine;
using UnityEngine.Rendering;

namespace VanguardBreach.View.Art
{
    /// <summary>
    /// Smoothly lerps RenderSettings ambient Trilight colors, fog color/density, and
    /// directional light color/intensity over 1.5s as Level 1 sectors advance.
    /// </summary>
    public sealed class Level1AtmosphereTransitioner : MonoBehaviour
    {
        public const float DefaultTransitionDurationSec = 1.5f;

        private Light _directionalLight;
        private SectorLightingPreset _fromPreset;
        private SectorLightingPreset _targetPreset;
        private float _elapsed;
        private float _duration = DefaultTransitionDurationSec;
        private bool _isTransitioning;

        public Level1Sector ActiveSector { get; private set; } = Level1Sector.EntryTrench;
        public bool IsTransitioning => _isTransitioning;

        public void Initialize(Light directionalLight, Level1Sector initialSector = Level1Sector.EntryTrench)
        {
            _directionalLight = directionalLight;
            ActiveSector = initialSector;
            _fromPreset = TacticalArenaLightingHelper.GetLevel1SectorPreset(initialSector);
            _targetPreset = _fromPreset;
            _isTransitioning = false;
            ApplyInterpolated(_targetPreset, _targetPreset, 1f);
        }

        public void TransitionToSector(Level1Sector sector, float durationSec = DefaultTransitionDurationSec)
        {
            if (_directionalLight == null)
            {
                _directionalLight = FindFirstObjectByType<Light>();
            }

            ActiveSector = sector;
            _targetPreset = TacticalArenaLightingHelper.GetLevel1SectorPreset(sector);

            if (!Application.isPlaying || durationSec <= 0.01f)
            {
                _fromPreset = _targetPreset;
                _isTransitioning = false;
                ApplyInterpolated(_targetPreset, _targetPreset, 1f);
                return;
            }

            _fromPreset = new SectorLightingPreset(
                ActiveSector,
                RenderSettings.ambientSkyColor,
                RenderSettings.ambientEquatorColor,
                RenderSettings.ambientGroundColor,
                RenderSettings.fogColor,
                RenderSettings.fogDensity,
                _directionalLight != null ? _directionalLight.color : _targetPreset.DirectionalLightColor,
                _directionalLight != null ? _directionalLight.intensity : _targetPreset.DirectionalLightIntensity);

            _duration = durationSec;
            _elapsed = 0f;
            _isTransitioning = true;
        }

        private void Update()
        {
            if (!_isTransitioning)
            {
                return;
            }

            _elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(_elapsed / Mathf.Max(0.01f, _duration));
            float smooth = t * t * (3f - 2f * t);
            ApplyInterpolated(_fromPreset, _targetPreset, smooth);

            if (t >= 1f)
            {
                _isTransitioning = false;
            }
        }

        private void ApplyInterpolated(in SectorLightingPreset a, in SectorLightingPreset b, float t)
        {
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = Color.Lerp(a.AmbientSkyColor, b.AmbientSkyColor, t);
            RenderSettings.ambientEquatorColor = Color.Lerp(a.AmbientEquatorColor, b.AmbientEquatorColor, t);
            RenderSettings.ambientGroundColor = Color.Lerp(a.AmbientGroundColor, b.AmbientGroundColor, t);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = Color.Lerp(a.FogColor, b.FogColor, t);
            RenderSettings.fogDensity = Mathf.Lerp(a.FogDensity, b.FogDensity, t);

            if (_directionalLight != null)
            {
                _directionalLight.color = Color.Lerp(a.DirectionalLightColor, b.DirectionalLightColor, t);
                _directionalLight.intensity = Mathf.Lerp(a.DirectionalLightIntensity, b.DirectionalLightIntensity, t);
            }
        }
    }
}
