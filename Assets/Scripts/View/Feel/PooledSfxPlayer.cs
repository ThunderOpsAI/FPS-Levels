using System.Collections.Generic;
using UnityEngine;

namespace VanguardBreach.View.Feel
{
    /// <summary>
    /// Mobile-first pooled AudioSource player for Assets/Audio/SFX one-shots and loops.
    /// Zero per-shot GameObject allocations. Note: real firearm gunshot SFX are still
    /// PENDING (sfx_fire_temp_*.wav are temporary Kenney sci-fi sounds).
    /// </summary>
    public sealed class PooledSfxPlayer : MonoBehaviour
    {
        public const int MaxAllowedPoolSize = 32;
        public const float MaxPitchJitter = 0.35f;
        public const float MaxVolumeJitter = 0.30f;

        [Range(1, MaxAllowedPoolSize)]
        [SerializeField] private int poolSize = 10;

        [Range(0f, 1f)]
        [SerializeField] private float defaultVolume = 0.85f;

        [Header("3D Spatial Falloff Defaults")]
        [Range(0f, 1f)]
        [SerializeField] private float defaultSpatialBlend = 0.85f;

        [Min(0.1f)]
        [SerializeField] private float defaultMinDistance = 2f;

        [Min(0.5f)]
        [SerializeField] private float defaultMaxDistance = 42f;

        [SerializeField] private AudioRolloffMode defaultRolloffMode = AudioRolloffMode.Linear;

        private readonly List<AudioSource> _sources = new List<AudioSource>(MaxAllowedPoolSize);
        private readonly Dictionary<string, AudioClip> _clips = new Dictionary<string, AudioClip>();
        private int _nextIndex;
        private int _variationCounter;

        public bool RealGunshotSfxAvailable { get; private set; }
        public int PoolSize => _sources.Count;
        public int MaxPoolSize => Mathf.Clamp(poolSize, 1, MaxAllowedPoolSize);
        public float LastPlayedPitch { get; private set; } = 1f;
        public float LastPlayedVolume { get; private set; }
        public int PlayCallCount { get; private set; }

        public int ActiveVoiceCount
        {
            get
            {
                int count = 0;
                for (int i = 0; i < _sources.Count; i++)
                {
                    if (_sources[i] != null && _sources[i].isPlaying)
                    {
                        count++;
                    }
                }

                return count;
            }
        }

        private void Awake()
        {
            EnsurePool();
        }

        public void RegisterClip(string sfxId, AudioClip clip)
        {
            if (string.IsNullOrEmpty(sfxId) || clip == null)
            {
                return;
            }

            _clips[sfxId] = clip;
            if (sfxId.StartsWith("sfx_fire_") && !sfxId.Contains("_temp_"))
            {
                RealGunshotSfxAvailable = true;
            }
        }

        public void UnregisterClip(string sfxId)
        {
            if (string.IsNullOrEmpty(sfxId))
            {
                return;
            }

            _clips.Remove(sfxId);
        }

        public void ClearClips()
        {
            _clips.Clear();
            RealGunshotSfxAvailable = false;
        }

        public bool HasClip(string sfxId) =>
            !string.IsNullOrEmpty(sfxId) && _clips.TryGetValue(sfxId, out AudioClip clip) && clip != null;

        public AudioSource PlayOneShot(string sfxId, Vector3 worldPosition, float volumeScale = 1f, float pitchJitter = 0.04f)
        {
            return PlayOneShotWithVariation(sfxId, worldPosition, volumeScale, pitchJitter, volumeJitter: 0f, variationSeed: -1);
        }

        /// <summary>
        /// Plays a pooled 3D one-shot with subtle deterministic pitch and volume variation
        /// to prevent robotic repetition on rapid shots, impacts, or footsteps.
        /// Pass a non-negative <paramref name="variationSeed"/> for reproducible variation.
        /// </summary>
        public AudioSource PlayOneShotWithVariation(
            string sfxId,
            Vector3 worldPosition,
            float volumeScale = 1f,
            float pitchJitter = 0.04f,
            float volumeJitter = 0.06f,
            int variationSeed = -1)
        {
            if (!TryGetClip(sfxId, out AudioClip clip))
            {
                return null;
            }

            AudioSource src = AcquireVoice();
            if (src == null)
            {
                return null;
            }

            int seed = variationSeed >= 0 ? variationSeed : unchecked(_variationCounter++);
            float safePitchJitter = Mathf.Clamp(SanitizeFinite(pitchJitter, 0f), 0f, MaxPitchJitter);
            float safeVolumeJitter = Mathf.Clamp(SanitizeFinite(volumeJitter, 0f), 0f, MaxVolumeJitter);
            float safeVolumeScale = Mathf.Max(0f, SanitizeFinite(volumeScale, 0f));

            float pitchOffset = EvaluateDeterministicSigned01(seed, 0x9E3779B9u) * safePitchJitter;
            float volumeOffset = EvaluateDeterministicSigned01(seed, 0x85EBCA6Bu) * safeVolumeJitter;

            float finalPitch = Mathf.Clamp(1f + pitchOffset, 0.5f, 2.0f);
            float finalVolume = Mathf.Clamp01(defaultVolume * safeVolumeScale * (1f + volumeOffset));

            ApplySpatialDefaults(src);
            src.transform.position = worldPosition;
            src.loop = false;
            src.clip = clip;
            src.volume = finalVolume;
            src.pitch = finalPitch;
            src.Play();

            LastPlayedPitch = finalPitch;
            LastPlayedVolume = finalVolume;
            PlayCallCount++;
            return src;
        }

        public AudioSource PlayLoop(string sfxId, Vector3 worldPosition, float volumeScale = 0.7f)
        {
            if (!TryGetClip(sfxId, out AudioClip clip))
            {
                return null;
            }

            AudioSource src = AcquireVoice();
            if (src == null)
            {
                return null;
            }

            float finalVolume = Mathf.Clamp01(defaultVolume * Mathf.Max(0f, SanitizeFinite(volumeScale, 0f)));

            ApplySpatialDefaults(src);
            src.transform.position = worldPosition;
            src.loop = true;
            src.clip = clip;
            src.volume = finalVolume;
            src.pitch = 1f;
            src.Play();

            LastPlayedPitch = 1f;
            LastPlayedVolume = finalVolume;
            PlayCallCount++;
            return src;
        }

        public void StopAll()
        {
            for (int i = 0; i < _sources.Count; i++)
            {
                if (_sources[i] != null)
                {
                    _sources[i].Stop();
                    _sources[i].clip = null;
                }
            }
        }

        private bool TryGetClip(string sfxId, out AudioClip clip)
        {
            clip = null;
            if (string.IsNullOrEmpty(sfxId))
            {
                return false;
            }

            return _clips.TryGetValue(sfxId, out clip) && clip != null;
        }

        private AudioSource AcquireVoice()
        {
            EnsurePool();
            if (_sources.Count == 0)
            {
                return null;
            }

            // Prefer an idle voice first to avoid cutting active sounds prematurely.
            int count = _sources.Count;
            for (int offset = 0; offset < count; offset++)
            {
                int idx = (_nextIndex + offset) % count;
                AudioSource candidate = _sources[idx];
                if (candidate != null && !candidate.isPlaying)
                {
                    _nextIndex = (idx + 1) % count;
                    return candidate;
                }
            }

            // All voices busy: strictly reuse oldest round-robin slot (never grow pool).
            AudioSource reused = _sources[_nextIndex];
            _nextIndex = (_nextIndex + 1) % count;
            return reused;
        }

        private void EnsurePool()
        {
            // Prune any externally destroyed references.
            for (int i = _sources.Count - 1; i >= 0; i--)
            {
                if (_sources[i] == null)
                {
                    _sources.RemoveAt(i);
                }
            }

            int cap = MaxPoolSize;
            while (_sources.Count > cap)
            {
                int last = _sources.Count - 1;
                AudioSource extra = _sources[last];
                _sources.RemoveAt(last);
                if (extra != null)
                {
                    if (Application.isPlaying)
                    {
                        Destroy(extra.gameObject);
                    }
                    else
                    {
                        DestroyImmediate(extra.gameObject);
                    }
                }
            }

            if (_nextIndex >= cap)
            {
                _nextIndex = 0;
            }

            int toCreate = cap - _sources.Count;
            for (int i = 0; i < toCreate; i++)
            {
                var go = new GameObject($"PooledSfx_{_sources.Count}");
                go.transform.SetParent(transform, false);
                var src = go.AddComponent<AudioSource>();
                src.playOnAwake = false;
                ApplySpatialDefaults(src);
                _sources.Add(src);
            }
        }

        private void ApplySpatialDefaults(AudioSource src)
        {
            float minDist = Mathf.Max(0.1f, SanitizeFinite(defaultMinDistance, 2f));
            float maxDist = Mathf.Max(minDist + 0.1f, SanitizeFinite(defaultMaxDistance, 42f));
            src.spatialBlend = Mathf.Clamp01(SanitizeFinite(defaultSpatialBlend, 0.85f));
            src.minDistance = minDist;
            src.maxDistance = maxDist;
            src.rolloffMode = defaultRolloffMode;
            src.dopplerLevel = 0f;
        }

        private static float EvaluateDeterministicSigned01(int seed, uint salt)
        {
            unchecked
            {
                uint x = (uint)seed ^ salt;
                x ^= x >> 16;
                x *= 0x7FEB352Du;
                x ^= x >> 15;
                x *= 0x846CA68Bu;
                x ^= x >> 16;
                float unit01 = (x & 0x00FFFFFFu) / 16777215f;
                return unit01 * 2f - 1f;
            }
        }

        private static float SanitizeFinite(float value, float fallback)
        {
            return float.IsNaN(value) || float.IsInfinity(value) ? fallback : value;
        }
    }
}
