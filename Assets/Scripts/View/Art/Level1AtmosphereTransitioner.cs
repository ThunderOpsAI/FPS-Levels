using UnityEngine;

namespace VanguardBreach.View.Art
{
    /// <summary>
    /// Smoothly eases RenderSettings ambient Trilight colors, fog color/density, and
    /// directional light color/intensity over 1.5s as Level 1 sectors advance.
    /// Zero GC allocations per frame; supports deterministic progress stepping for tests.
    /// </summary>
    public sealed class Level1AtmosphereTransitioner : MonoBehaviour
    {
        public const float DefaultTransitionDurationSec = 1.5f;
        public const float MinTransitionDurationSec = 0.01f;

        private Light _directionalLight;
        private SectorLightingPreset _fromPreset;
        private SectorLightingPreset _targetPreset;
        private float _elapsed;
        private float _duration = DefaultTransitionDurationSec;
        private bool _isTransitioning;

        public Level1Sector ActiveSector { get; private set; } = Level1Sector.EntryTrench;
        public bool IsTransitioning => _isTransitioning;
        public float TransitionProgress { get; private set; } = 1f;
        public float TransitionDuration => _duration;
        public SectorLightingPreset FromPreset => _fromPreset;
        public SectorLightingPreset TargetPreset => _targetPreset;

        public static float EvaluateEase(float normalizedT)
        {
            float t = float.IsNaN(normalizedT) ? 1f : Mathf.Clamp01(normalizedT);
            return t * t * t * (t * (t * 6f - 15f) + 10f);
        }

        public void Initialize(Light directionalLight, Level1Sector initialSector = Level1Sector.EntryTrench)
        {
            _directionalLight = directionalLight;
            ActiveSector = initialSector;
            _fromPreset = TacticalArenaLightingHelper.GetLevel1SectorPreset(initialSector);
            _targetPreset = _fromPreset;
            _elapsed = _duration;
            TransitionProgress = 1f;
            _isTransitioning = false;
            ApplyInterpolated(_targetPreset, _targetPreset, 1f);
        }

        public void BeginDeterministicTransition(
            Level1Sector fromSector,
            Level1Sector toSector,
            float durationSec = DefaultTransitionDurationSec)
        {
            ActiveSector = toSector;
            _fromPreset = TacticalArenaLightingHelper.GetLevel1SectorPreset(fromSector);
            _targetPreset = TacticalArenaLightingHelper.GetLevel1SectorPreset(toSector);
            _duration = float.IsNaN(durationSec) || float.IsInfinity(durationSec)
                ? DefaultTransitionDurationSec
                : Mathf.Max(MinTransitionDurationSec, durationSec);
            _elapsed = 0f;
            TransitionProgress = 0f;
            _isTransitioning = true;
            ApplyProgress(0f);
        }

        public void TransitionToSector(Level1Sector sector, float durationSec = DefaultTransitionDurationSec)
        {
            if (_directionalLight == null)
            {
                _directionalLight = FindFirstObjectByType<Light>();
            }

            ActiveSector = sector;
            _targetPreset = TacticalArenaLightingHelper.GetLevel1SectorPreset(sector);

            if (!Application.isPlaying || float.IsNaN(durationSec) || durationSec <= MinTransitionDurationSec)
            {
                _fromPreset = _targetPreset;
                _elapsed = _duration;
                TransitionProgress = 1f;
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
                TacticalArenaLightingHelper.ClampFogDensity(RenderSettings.fogDensity),
                _directionalLight != null ? _directionalLight.color : _targetPreset.DirectionalLightColor,
                _directionalLight != null
                    ? TacticalArenaLightingHelper.ClampDirectionalIntensity(_directionalLight.intensity)
                    : _targetPreset.DirectionalLightIntensity);

            _duration = Mathf.Max(MinTransitionDurationSec, durationSec);
            _elapsed = 0f;
            TransitionProgress = 0f;
            _isTransitioning = true;
        }

        public void ApplyProgress(float normalizedT)
        {
            float clamped = float.IsNaN(normalizedT) ? 1f : Mathf.Clamp01(normalizedT);
            TransitionProgress = clamped;
            _elapsed = clamped * _duration;

            float eased = EvaluateEase(clamped);
            ApplyInterpolated(_fromPreset, _targetPreset, eased);

            if (clamped >= 1f)
            {
                _isTransitioning = false;
            }
        }

        private void Update()
        {
            if (!_isTransitioning)
            {
                return;
            }

            _elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(_elapsed / Mathf.Max(MinTransitionDurationSec, _duration));
            ApplyProgress(t);
        }

        private void ApplyInterpolated(in SectorLightingPreset a, in SectorLightingPreset b, float t)
        {
            SectorLightingPreset blended = TacticalArenaLightingHelper.InterpolatePresets(in a, in b, t);
            TacticalArenaLightingHelper.ApplySafeAmbientAndFog(in blended);

            if (_directionalLight != null)
            {
                _directionalLight.color = blended.DirectionalLightColor;
                _directionalLight.intensity = blended.DirectionalLightIntensity;
                TacticalArenaLightingHelper.ApplySafeDirectionalLightSettings(_directionalLight);
            }
        }
    }
}
