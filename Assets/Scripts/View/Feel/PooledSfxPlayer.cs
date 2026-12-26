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
        [SerializeField] private int poolSize = 10;
        [SerializeField] private float defaultVolume = 0.85f;

        private readonly List<AudioSource> _sources = new List<AudioSource>();
        private readonly Dictionary<string, AudioClip> _clips = new Dictionary<string, AudioClip>();
        private int _nextIndex;

        public bool RealGunshotSfxAvailable { get; private set; }
        public int PoolSize => _sources.Count;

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

        public bool HasClip(string sfxId) =>
            !string.IsNullOrEmpty(sfxId) && _clips.ContainsKey(sfxId);

        public AudioSource PlayOneShot(string sfxId, Vector3 worldPosition, float volumeScale = 1f, float pitchJitter = 0.04f)
        {
            if (string.IsNullOrEmpty(sfxId) || !_clips.TryGetValue(sfxId, out AudioClip clip) || clip == null)
            {
                return null;
            }

            EnsurePool();
            if (_sources.Count == 0)
            {
                return null;
            }

            AudioSource src = _sources[_nextIndex];
            _nextIndex = (_nextIndex + 1) % _sources.Count;
            src.transform.position = worldPosition;
            src.loop = false;
            src.clip = clip;
            src.volume = Mathf.Clamp01(defaultVolume * volumeScale);
            src.pitch = 1f + Random.Range(-pitchJitter, pitchJitter);
            src.Play();
            return src;
        }

        public AudioSource PlayLoop(string sfxId, Vector3 worldPosition, float volumeScale = 0.7f)
        {
            if (string.IsNullOrEmpty(sfxId) || !_clips.TryGetValue(sfxId, out AudioClip clip) || clip == null)
            {
                return null;
            }

            EnsurePool();
            if (_sources.Count == 0)
            {
                return null;
            }

            AudioSource src = _sources[_nextIndex];
            _nextIndex = (_nextIndex + 1) % _sources.Count;
            src.transform.position = worldPosition;
            src.loop = true;
            src.clip = clip;
            src.volume = Mathf.Clamp01(defaultVolume * volumeScale);
            src.pitch = 1f;
            src.Play();
            return src;
        }

        public void StopAll()
        {
            for (int i = 0; i < _sources.Count; i++)
            {
                if (_sources[i] != null)
                {
                    _sources[i].Stop();
                }
            }
        }

        private void EnsurePool()
        {
            if (_sources.Count >= poolSize)
            {
                return;
            }

            int toCreate = Mathf.Max(1, poolSize) - _sources.Count;
            for (int i = 0; i < toCreate; i++)
            {
                var go = new GameObject($"PooledSfx_{_sources.Count}");
                go.transform.SetParent(transform, false);
                var src = go.AddComponent<AudioSource>();
                src.playOnAwake = false;
                src.spatialBlend = 0.85f;
                src.minDistance = 2f;
                src.maxDistance = 42f;
                src.rolloffMode = AudioRolloffMode.Linear;
                _sources.Add(src);
            }
        }
    }
}
