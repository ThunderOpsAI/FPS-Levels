using System;
using UnityEngine;
using UnityEngine.Rendering;

namespace VanguardBreach.View.Integration
{
    public enum MapTimedEventType
    {
        None = 0,
        MonorailCrossing = 1,
        DishRotation = 2,
        CapacitorDischarge = 3,
        AtriumShutters = 4
    }

    public enum MapTimedEventState
    {
        Idle = 0,
        Warning = 1,
        Active = 2
    }

    /// <summary>
    /// Complete visual + audio + timed-event profile for each multiplayer map (MAPS_SPEC Section 5 & Phase 5).
    /// Tuned so every map reads unmistakably differently in a single screenshot while staying within
    /// Section 7 mobile budgets (1 realtime directional sun, linear fog matching 220m far clip).
    /// </summary>
    [Serializable]
    public struct MapAtmosphereProfile
    {
        public string mapId;
        public string moodLabel;
        public Vector3 sunEuler;
        public Color sunColor;
        public float sunIntensity;
        public Color skyColor;
        public Color equatorColor;
        public Color groundColor;
        public Color fogColor;
        public float fogStart;
        public float fogEnd;
        public float cameraFarClip;
        public MapTimedEventType eventType;
        public string eventDisplayName;
        public float eventIntervalSec;
        public float eventWarningSec;
        public float eventActiveSec;
        public float ambientHumHz;
        public float warningToneHz;
    }

    /// <summary>
    /// Runtime Phase 5 controller managing per-map lighting/fog, subtle procedural ambient audio,
    /// and the map-specific timed event state machine with >= 5 s warning and live countdown.
    /// </summary>
    public sealed class MapAtmosphereAndEventController : MonoBehaviour
    {
        public const float DefaultWarningLeadSec = 5.0f;

        [SerializeField] private string mapId = "arena_city_centre";
        [SerializeField] private float cycleTimer;
        [SerializeField] private MapTimedEventState state = MapTimedEventState.Idle;
        [SerializeField] private int eventCount;

        private MapAtmosphereProfile _profile;
        private bool _profileInitialized;
        private Transform _monorailCar;
        private Transform _dishTransform;
        private Transform _shutterSouth;
        private Transform _shutterNorth;
        private Vector3 _shutterSouthOpenPos;
        private Vector3 _shutterNorthOpenPos;
        private float _dishBaseYaw;
        private AudioSource _ambientSource;
        private AudioSource _warningSource;
        private Light _sunLight;
        private float _baseSunIntensity = 1.25f;

        public MapAtmosphereProfile Profile
        {
            get
            {
                EnsureProfile();
                return _profile;
            }
        }

        public MapTimedEventState State => state;
        public int EventCount => eventCount;
        public bool IsTunnelHazardActive => _profile.eventType == MapTimedEventType.CapacitorDischarge && state == MapTimedEventState.Active;

        public float SecondsUntilNextEvent
        {
            get
            {
                EnsureProfile();
                if (state == MapTimedEventState.Active) return 0f;
                return Mathf.Max(0f, _profile.eventIntervalSec - cycleTimer);
            }
        }

        public float WarningSecondsRemaining
        {
            get
            {
                EnsureProfile();
                if (state != MapTimedEventState.Warning) return 0f;
                return Mathf.Max(0f, _profile.eventIntervalSec - cycleTimer);
            }
        }

        public string CurrentEventLabel
        {
            get
            {
                EnsureProfile();
                if (_profile.eventType == MapTimedEventType.None) return string.Empty;
                return state switch
                {
                    MapTimedEventState.Warning => $"{_profile.eventDisplayName} IN {Mathf.CeilToInt(WarningSecondsRemaining)}s!",
                    MapTimedEventState.Active => $"{_profile.eventDisplayName} ACTIVE!",
                    _ => $"{_profile.eventDisplayName}: {Mathf.CeilToInt(SecondsUntilNextEvent)}s"
                };
            }
        }

        public static MapAtmosphereProfile GetProfileForMap(string id)
        {
            switch (id)
            {
                case "arena_relay":
                    // Cold blue hour, snow dust, cyan conduits
                    return new MapAtmosphereProfile
                    {
                        mapId = "arena_relay",
                        moodLabel = "Cold Blue Hour",
                        sunEuler = new Vector3(26f, 140f, 0f),
                        sunColor = new Color(0.68f, 0.82f, 1.00f),
                        sunIntensity = 1.15f,
                        skyColor = new Color(0.24f, 0.36f, 0.56f),
                        equatorColor = new Color(0.32f, 0.44f, 0.60f),
                        groundColor = new Color(0.14f, 0.19f, 0.28f),
                        fogColor = new Color(0.30f, 0.42f, 0.60f),
                        fogStart = 45f,
                        fogEnd = 215f,
                        cameraFarClip = 220f,
                        eventType = MapTimedEventType.DishRotation,
                        eventDisplayName = "DISH ROTATION",
                        eventIntervalSec = 120f,
                        eventWarningSec = 5f,
                        eventActiveSec = 16f,
                        ambientHumHz = 72f,
                        warningToneHz = 520f
                    };

                case "arena_substation":
                    // Rain outside, teal arcs and amber beacons
                    return new MapAtmosphereProfile
                    {
                        mapId = "arena_substation",
                        moodLabel = "Storm Teal & Amber",
                        sunEuler = new Vector3(58f, -52f, 0f),
                        sunColor = new Color(0.62f, 0.86f, 0.84f),
                        sunIntensity = 1.05f,
                        skyColor = new Color(0.10f, 0.22f, 0.24f),
                        equatorColor = new Color(0.14f, 0.24f, 0.26f),
                        groundColor = new Color(0.18f, 0.12f, 0.08f),
                        fogColor = new Color(0.11f, 0.22f, 0.24f),
                        fogStart = 28f,
                        fogEnd = 185f,
                        cameraFarClip = 220f,
                        eventType = MapTimedEventType.CapacitorDischarge,
                        eventDisplayName = "CAPACITOR DISCHARGE",
                        eventIntervalSec = 90f,
                        eventWarningSec = 5f,
                        eventActiveSec = 14f,
                        ambientHumHz = 60f,
                        warningToneHz = 680f
                    };

                case "arena_citadel":
                    // Golden hour, pale concrete, dark titanium, holograms
                    return new MapAtmosphereProfile
                    {
                        mapId = "arena_citadel",
                        moodLabel = "Golden Hour",
                        sunEuler = new Vector3(22f, -125f, 0f),
                        sunColor = new Color(1.00f, 0.80f, 0.54f),
                        sunIntensity = 1.40f,
                        skyColor = new Color(0.84f, 0.64f, 0.42f),
                        equatorColor = new Color(0.62f, 0.50f, 0.38f),
                        groundColor = new Color(0.28f, 0.24f, 0.20f),
                        fogColor = new Color(0.76f, 0.60f, 0.44f),
                        fogStart = 55f,
                        fogEnd = 220f,
                        cameraFarClip = 220f,
                        eventType = MapTimedEventType.AtriumShutters,
                        eventDisplayName = "BLAST SHUTTERS",
                        eventIntervalSec = 90f,
                        eventWarningSec = 5f,
                        eventActiveSec = 20f,
                        ambientHumHz = 55f,
                        warningToneHz = 440f
                    };

                default:
                    // City Centre: overcast late afternoon, wet asphalt and neon
                    return new MapAtmosphereProfile
                    {
                        mapId = "arena_city_centre",
                        moodLabel = "Overcast Late Afternoon",
                        sunEuler = new Vector3(44f, -35f, 0f),
                        sunColor = new Color(0.86f, 0.88f, 0.92f),
                        sunIntensity = 1.20f,
                        skyColor = new Color(0.46f, 0.50f, 0.56f),
                        equatorColor = new Color(0.36f, 0.39f, 0.44f),
                        groundColor = new Color(0.18f, 0.20f, 0.24f),
                        fogColor = new Color(0.46f, 0.50f, 0.56f),
                        fogStart = 42f,
                        fogEnd = 210f,
                        cameraFarClip = 220f,
                        eventType = MapTimedEventType.MonorailCrossing,
                        eventDisplayName = "MONORAIL",
                        eventIntervalSec = 90f,
                        eventWarningSec = 5f,
                        eventActiveSec = 12f,
                        ambientHumHz = 65f,
                        warningToneHz = 580f
                    };
            }
        }

        public void Initialize(string id, bool applySceneAtmosphere = true)
        {
            mapId = string.IsNullOrEmpty(id) ? "arena_city_centre" : id;
            _profile = GetProfileForMap(mapId);
            _profileInitialized = true;
            cycleTimer = 0f;
            state = MapTimedEventState.Idle;
            eventCount = 0;

            CacheEventProps();
            if (applySceneAtmosphere)
            {
                ApplyAtmosphereToActiveScene(_profile);
            }
        }

        public static void ApplyAtmosphereToActiveScene(MapAtmosphereProfile profile)
        {
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = profile.skyColor;
            RenderSettings.ambientEquatorColor = profile.equatorColor;
            RenderSettings.ambientGroundColor = profile.groundColor;

            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = profile.fogColor;
            RenderSettings.fogStartDistance = profile.fogStart;
            RenderSettings.fogEndDistance = profile.fogEnd;

            Light[] lights = FindObjectsByType<Light>(FindObjectsSortMode.None);
            for (int i = 0; i < lights.Length; i++)
            {
                if (lights[i] != null && lights[i].type == LightType.Directional)
                {
                    lights[i].transform.rotation = Quaternion.Euler(profile.sunEuler);
                    lights[i].color = profile.sunColor;
                    lights[i].intensity = profile.sunIntensity;
                    lights[i].shadows = LightShadows.Soft;
                    break;
                }
            }

            Camera mainCam = Camera.main;
            if (mainCam != null)
            {
                mainCam.farClipPlane = profile.cameraFarClip;
                mainCam.backgroundColor = profile.fogColor;
                mainCam.clearFlags = CameraClearFlags.SolidColor;
            }
        }

        private void Awake()
        {
            EnsureProfile();
            CacheEventProps();
            ApplyAtmosphereToActiveScene(_profile);
            SetupAudioSources();
        }

        private void Update()
        {
            Tick(Time.deltaTime);
        }

        /// <summary>
        /// Advances the timed event state machine by <paramref name="dt"/> seconds.
        /// Public for deterministic EditMode unit testing.
        /// </summary>
        public void Tick(float dt)
        {
            if (dt <= 0f) return;
            EnsureProfile();
            if (_profile.eventType == MapTimedEventType.None) return;

            cycleTimer += dt;
            float warnStart = Mathf.Max(0f, _profile.eventIntervalSec - Mathf.Max(DefaultWarningLeadSec, _profile.eventWarningSec));
            float activeEnd = _profile.eventIntervalSec + _profile.eventActiveSec;

            MapTimedEventState nextState;
            if (cycleTimer < warnStart) nextState = MapTimedEventState.Idle;
            else if (cycleTimer < _profile.eventIntervalSec) nextState = MapTimedEventState.Warning;
            else if (cycleTimer < activeEnd) nextState = MapTimedEventState.Active;
            else
            {
                cycleTimer -= activeEnd;
                nextState = MapTimedEventState.Idle;
            }

            if (nextState != state)
            {
                state = nextState;
                if (state == MapTimedEventState.Warning && _warningSource != null && !_warningSource.isPlaying)
                {
                    _warningSource.Play();
                }
                else if (state == MapTimedEventState.Active)
                {
                    eventCount++;
                }
            }

            UpdateEventVisuals();
        }

        private void UpdateEventVisuals()
        {
            float activeProgress = state == MapTimedEventState.Active
                ? Mathf.Clamp01((cycleTimer - _profile.eventIntervalSec) / Mathf.Max(0.1f, _profile.eventActiveSec))
                : 0f;

            // Subtle warning pulse on directional sun for Substation/Citadel without adding extra realtime lights
            if (_sunLight != null)
            {
                if (state == MapTimedEventState.Warning)
                {
                    float pulse = 0.85f + 0.15f * Mathf.Sin(Time.time * 10f);
                    _sunLight.intensity = _baseSunIntensity * pulse;
                }
                else
                {
                    _sunLight.intensity = _baseSunIntensity;
                }
            }

            if (_profile.eventType == MapTimedEventType.MonorailCrossing && _monorailCar != null)
            {
                float x = state == MapTimedEventState.Active ? Mathf.Lerp(-96f, 96f, activeProgress) : -18f;
                _monorailCar.position = new Vector3(x, 8.15f, 10f);
            }
            else if (_profile.eventType == MapTimedEventType.DishRotation && _dishTransform != null)
            {
                float yaw = _dishBaseYaw + (state == MapTimedEventState.Active ? activeProgress * 90f : 0f);
                _dishTransform.rotation = Quaternion.Euler(0f, yaw, 0f);
            }
            else if (_profile.eventType == MapTimedEventType.AtriumShutters)
            {
                float drop = state == MapTimedEventState.Active ? -3.4f : 0f;
                if (_shutterSouth != null) _shutterSouth.position = _shutterSouthOpenPos + Vector3.up * drop;
                if (_shutterNorth != null) _shutterNorth.position = _shutterNorthOpenPos + Vector3.up * drop;
            }
        }

        private void CacheEventProps()
        {
            _sunLight = null;
            Light[] lights = FindObjectsByType<Light>(FindObjectsSortMode.None);
            for (int i = 0; i < lights.Length; i++)
            {
                if (lights[i] != null && lights[i].type == LightType.Directional)
                {
                    _sunLight = lights[i];
                    _baseSunIntensity = _profile.sunIntensity;
                    break;
                }
            }

            GameObject mono = GameObject.Find("Hero_MonorailCar");
            _monorailCar = mono != null ? mono.transform : null;

            GameObject dish = GameObject.Find("Hero_Dish48m");
            if (dish != null)
            {
                _dishTransform = dish.transform;
                _dishBaseYaw = _dishTransform.eulerAngles.y;
            }

            GameObject shS = GameObject.Find("Cit_Shutter_S");
            if (shS != null) { _shutterSouth = shS.transform; _shutterSouthOpenPos = _shutterSouth.position; }
            GameObject shN = GameObject.Find("Cit_Shutter_N");
            if (shN != null) { _shutterNorth = shN.transform; _shutterNorthOpenPos = _shutterNorth.position; }
        }

        private void SetupAudioSources()
        {
            if (_ambientSource == null)
            {
                _ambientSource = gameObject.AddComponent<AudioSource>();
                _ambientSource.loop = true;
                _ambientSource.playOnAwake = false;
                _ambientSource.spatialBlend = 0f;
                _ambientSource.volume = 0.08f;
                _ambientSource.clip = CreateToneClip("AmbientBed", _profile.ambientHumHz, 1.0f, 0.25f);
                _ambientSource.Play();
            }

            if (_warningSource == null)
            {
                _warningSource = gameObject.AddComponent<AudioSource>();
                _warningSource.loop = false;
                _warningSource.playOnAwake = false;
                _warningSource.spatialBlend = 0f;
                _warningSource.volume = 0.22f;
                _warningSource.clip = CreateToneClip("EventWarning", _profile.warningToneHz, 0.65f, 0.8f);
            }
        }

        private static AudioClip CreateToneClip(string name, float freqHz, float durationSec, float amplitude)
        {
            const int sampleRate = 22050;
            int samples = Mathf.Max(256, Mathf.RoundToInt(sampleRate * durationSec));
            var data = new float[samples];
            for (int i = 0; i < samples; i++)
            {
                float t = i / (float)sampleRate;
                float env = Mathf.Sin(Mathf.PI * (i / (float)samples));
                data[i] = Mathf.Sin(2f * Mathf.PI * freqHz * t) * amplitude * env;
            }
            AudioClip clip = AudioClip.Create(name, samples, 1, sampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private void EnsureProfile()
        {
            if (!_profileInitialized)
            {
                _profile = GetProfileForMap(mapId);
                _profileInitialized = true;
            }
        }
    }
}
