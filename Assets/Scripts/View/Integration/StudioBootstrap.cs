using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using FPS.Core.Catalog;
using FPS.Core.Match;
using FPS.Core.Meta;
using FPS.Core.Models;
using FPS.Online.Meta;
using Studio.Core.Ads;
using Studio.Core.Billing;
using Studio.Core.Firebase;
using Studio.Core.Foundation;
using Studio.Core.PlayGames;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using VanguardBreach.View.Art;
using VanguardBreach.View.UI;

namespace VanguardBreach.View.Integration
{
    /// <summary>
    /// Persistent PlayerPrefs-backed ISaveService for Android/Editor runtime play,
    /// mirroring Studio.Core.Foundation.ISaveService without touching package sources.
    /// </summary>
    public sealed class PlayerPrefsSaveService : ISaveService
    {
        public string ServiceName => "PlayerPrefsSaveService";
        public bool IsInitialized { get; private set; }

        public Task<bool> InitializeAsync()
        {
            IsInitialized = true;
            return Task.FromResult(true);
        }

        public void SetString(string key, string value) => PlayerPrefs.SetString(key, value ?? string.Empty);
        public string GetString(string key, string defaultValue = "") => PlayerPrefs.GetString(key, defaultValue);
        public void SetInt(string key, int value) => PlayerPrefs.SetInt(key, value);
        public int GetInt(string key, int defaultValue = 0) => PlayerPrefs.GetInt(key, defaultValue);
        public void SetBool(string key, bool value) => PlayerPrefs.SetInt(key, value ? 1 : 0);
        public bool GetBool(string key, bool defaultValue = false) => PlayerPrefs.GetInt(key, defaultValue ? 1 : 0) != 0;
        public void SetFloat(string key, float value) => PlayerPrefs.SetFloat(key, value);
        public float GetFloat(string key, float defaultValue = 0f) => PlayerPrefs.GetFloat(key, defaultValue);
        public bool HasKey(string key) => PlayerPrefs.HasKey(key);
        public void DeleteKey(string key) => PlayerPrefs.DeleteKey(key);
        public void Save() => PlayerPrefs.Save();
    }

    /// <summary>
    /// Boot.unity entry bootstrapper: registers Studio.Core.* services via ServiceLocator,
    /// runs UMP GDPR consent before ad calls, locks mobile Landscape orientation, and loads initial HUD profile.
    /// </summary>
    public sealed class StudioBootstrap : MonoBehaviour
    {
        [SerializeField] private bool initializeOnAwake = true;
        [SerializeField] private bool autoLoadMainScene = false;
        [SerializeField] private string nextSceneName = "IntroMenu";

        public bool ServicesReady { get; private set; }
        public HudLayoutProfile LoadedHudProfile { get; private set; }
        public PlayerProgressionService ProgressionService { get; private set; }

        public const string SelectedGameModePrefKey = "vanguard_selected_game_mode";
        public const string SelectedStoryMissionIndexPrefKey = "vanguard_selected_story_mission";
        public const string SelectedMapIdPrefKey = "vanguard_selected_map_id";
        public const string SelectedMapLayoutPrefKey = "vanguard_selected_map_layout";
        public const string SelectedOperatorPrefKey = "vanguard_selected_operator";
        public const string SelectedPrimaryWeaponPrefKey = "vanguard_selected_primary_weapon";
        public const string SelectedSidearmPrefKey = "vanguard_selected_sidearm";

        private static bool s_introPlayedThisSession;
        private static readonly Vector3 HangarCamBasePos = new Vector3(-0.35f, 2.25f, -6.4f);
        private static readonly Vector3 HangarCamLookAt = new Vector3(1.15f, 1.35f, 1.8f);
        private Camera _hangarCamera;
        private GameObject _hangarHeroRoot;
        private GameObject _hangarHeroInstance;
        private MainMenuUpgradeController _menuUpgradeController;
        private readonly DefaultCatalogRegistry _catalog = new DefaultCatalogRegistry();

        private async void Awake()
        {
            OperatorShowcasePreview.RegisterLoadingScreenBinder();
            BindBootHubButtonsIfNeeded();

            if (initializeOnAwake)
            {
                await InitializeServicesAsync(useMemorySave: false);
                if (autoLoadMainScene && !string.IsNullOrEmpty(nextSceneName))
                {
                    SceneTransitionDirector.LoadScene(nextSceneName);
                }
            }
        }

        private void Start()
        {
            if (!Application.isPlaying)
            {
                return;
            }

            SetupMainMenuBackdrop();
            ApplyHangarLobbyChrome();
            RefreshHangarHero();

            if (s_introPlayedThisSession)
            {
                return;
            }

            s_introPlayedThisSession = true;
            CutsceneOverlayPlayer.Play(
                "intro.mp4",
                "VANGUARD BREACH",
                "SECTOR 04 DEPLOYMENT  //  2046",
                startMutedForAutoplay: Application.platform == RuntimePlatform.WebGLPlayer,
                onComplete: null);
        }

        private void Update()
        {
            if (!Application.isPlaying || _hangarCamera == null)
            {
                return;
            }

            float t = Time.unscaledTime;
            _hangarCamera.transform.position = HangarCamBasePos + new Vector3(
                Mathf.Sin(t * 0.22f) * 0.65f,
                Mathf.Cos(t * 0.17f) * 0.18f,
                Mathf.Sin(t * 0.13f) * 0.35f);
            _hangarCamera.transform.LookAt(HangarCamLookAt);
        }

        private void SetupMainMenuBackdrop()
        {
            _hangarCamera = Camera.main;
            if (_hangarCamera == null)
            {
                return;
            }

            _hangarCamera.clearFlags = CameraClearFlags.SolidColor;
            _hangarCamera.backgroundColor = new Color(0.012f, 0.022f, 0.036f, 1f);
            _hangarCamera.cullingMask &= ~(1 << 31);
            _hangarCamera.fieldOfView = 52f;
            _hangarCamera.transform.position = HangarCamBasePos;
            _hangarCamera.transform.LookAt(HangarCamLookAt);

            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = new Color(0.012f, 0.022f, 0.036f, 1f);
            RenderSettings.fogStartDistance = 12f;
            RenderSettings.fogEndDistance = 42f;

            if (GameObject.Find("HangarBackdrop") != null)
            {
                return;
            }

            var root = new GameObject("HangarBackdrop");
            Shader trimShader = Shader.Find("VanguardBreach/URP/ArenaTrim") ?? Shader.Find("Universal Render Pipeline/Unlit");
            Shader unlitShader = Shader.Find("Universal Render Pipeline/Unlit") ?? trimShader;

            var floorMat = CreateHangarMaterial(trimShader, new Color(0.06f, 0.09f, 0.13f, 1f), new Color(0.10f, 0.18f, 0.26f, 1f), new Color(0.15f, 0.78f, 1f, 1f), 0.12f);
            var wallMat = CreateHangarMaterial(trimShader, new Color(0.09f, 0.13f, 0.18f, 1f), new Color(0.14f, 0.22f, 0.30f, 1f), new Color(0.18f, 0.65f, 0.95f, 1f), 0.18f);
            var cyanGlowMat = CreateHangarMaterial(unlitShader, new Color(0.15f, 0.78f, 1f, 1f), Color.black, Color.black, 0f);
            var amberGlowMat = CreateHangarMaterial(unlitShader, new Color(1f, 0.62f, 0.18f, 1f), Color.black, Color.black, 0f);

            CreateHangarBlock(root.transform, "HangarFloor", new Vector3(0f, -0.5f, 8f), new Vector3(36f, 1f, 44f), floorMat);
            CreateHangarBlock(root.transform, "RunwayStripLeft", new Vector3(-3.2f, 0.02f, 8f), new Vector3(0.16f, 0.04f, 36f), cyanGlowMat);
            CreateHangarBlock(root.transform, "RunwayStripRight", new Vector3(3.2f, 0.02f, 8f), new Vector3(0.16f, 0.04f, 36f), cyanGlowMat);

            for (int i = 0; i < 4; i++)
            {
                float z = -2f + i * 7.5f;
                CreateHangarBlock(root.transform, $"PillarL_{i}", new Vector3(-8.5f, 4f, z), new Vector3(1.6f, 8f, 1.6f), wallMat);
                CreateHangarBlock(root.transform, $"PillarR_{i}", new Vector3(8.5f, 4f, z), new Vector3(1.6f, 8f, 1.6f), wallMat);
                CreateHangarBlock(root.transform, $"Beam_{i}", new Vector3(0f, 8.2f, z), new Vector3(18.6f, 0.8f, 1.2f), wallMat);
                CreateHangarBlock(root.transform, $"BeaconL_{i}", new Vector3(-7.65f, 3.2f, z), new Vector3(0.1f, 1.6f, 0.18f), i == 3 ? amberGlowMat : cyanGlowMat);
                CreateHangarBlock(root.transform, $"BeaconR_{i}", new Vector3(7.65f, 3.2f, z), new Vector3(0.1f, 1.6f, 0.18f), i == 3 ? amberGlowMat : cyanGlowMat);
            }

            CreateHangarBlock(root.transform, "CoverCrateA", new Vector3(-4.2f, 0.7f, 3.5f), new Vector3(2.2f, 1.4f, 1.6f), wallMat);
            CreateHangarBlock(root.transform, "CoverCrateB", new Vector3(4.5f, 0.9f, 7.5f), new Vector3(2.6f, 1.8f, 1.8f), wallMat);
            CreateHangarBlock(root.transform, "ReactorCore", new Vector3(0f, 2.8f, 24f), new Vector3(4.4f, 5.6f, 1.2f), cyanGlowMat);

            // Illuminated Hero Deployment Pad (right-center so left playlist stack stays unobstructed)
            var padPos = new Vector3(1.55f, 0f, 0.8f);
            GameObject pad = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            pad.name = "HeroDeploymentPad";
            pad.transform.SetParent(root.transform, false);
            pad.transform.position = padPos + new Vector3(0f, 0.06f, 0f);
            pad.transform.localScale = new Vector3(2.35f, 0.06f, 2.35f);
            if (pad.TryGetComponent(out Collider pCol)) Destroy(pCol);
            if (pad.TryGetComponent(out Renderer pRend)) pRend.sharedMaterial = wallMat;

            GameObject padRing = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            padRing.name = "HeroDeploymentRing";
            padRing.transform.SetParent(root.transform, false);
            padRing.transform.position = padPos + new Vector3(0f, 0.125f, 0f);
            padRing.transform.localScale = new Vector3(2.42f, 0.012f, 2.42f);
            if (padRing.TryGetComponent(out Collider rCol)) Destroy(rCol);
            if (padRing.TryGetComponent(out Renderer rRend)) rRend.sharedMaterial = cyanGlowMat;

            var keyLightGo = new GameObject("HangarKeyLight", typeof(Light));
            keyLightGo.transform.SetParent(root.transform, false);
            keyLightGo.transform.rotation = Quaternion.Euler(38f, -28f, 0f);
            Light keyLight = keyLightGo.GetComponent<Light>();
            keyLight.type = LightType.Directional;
            keyLight.color = new Color(0.75f, 0.88f, 1f, 1f);
            keyLight.intensity = 1.2f;

            var rimLightGo = new GameObject("HangarRimLight", typeof(Light));
            rimLightGo.transform.SetParent(root.transform, false);
            rimLightGo.transform.rotation = Quaternion.Euler(18f, 155f, 0f);
            Light rimLight = rimLightGo.GetComponent<Light>();
            rimLight.type = LightType.Directional;
            rimLight.color = new Color(0.18f, 0.65f, 0.95f, 1f);
            rimLight.intensity = 0.95f;

            _hangarHeroRoot = new GameObject("HangarHeroOperator");
            _hangarHeroRoot.transform.SetParent(root.transform, false);
            _hangarHeroRoot.transform.position = padPos + new Vector3(0f, 0.12f, 0f);
            _hangarHeroRoot.transform.rotation = Quaternion.Euler(0f, 158f, 0f);
        }

        public static void RefreshHangarHeroIfPresent()
        {
            StudioBootstrap bootstrap = FindFirstObjectByType<StudioBootstrap>();
            if (bootstrap != null)
            {
                bootstrap.RefreshHangarHero();
                bootstrap.RefreshMenuBadges();
            }
        }

        public void RefreshHangarHero()
        {
            if (_hangarHeroRoot == null)
            {
                GameObject existing = GameObject.Find("HangarHeroOperator");
                if (existing == null)
                {
                    return;
                }
                _hangarHeroRoot = existing;
            }

            if (_hangarHeroInstance != null)
            {
                if (Application.isPlaying) Destroy(_hangarHeroInstance);
                else DestroyImmediate(_hangarHeroInstance);
                _hangarHeroInstance = null;
            }

            PlayerProfileRecord profile = PlayerProfileStore.Load();
            string opId = !string.IsNullOrEmpty(profile.EquippedOperatorId) ? profile.EquippedOperatorId : "op_vanguard";
            string wpnId = !string.IsNullOrEmpty(profile.EquippedPrimaryWeaponId) ? profile.EquippedPrimaryWeaponId : "wpn_ar9_pulse";

            GameObject opPrefab = OperatorShowcasePreview.ResolveOperatorPrefab(opId, out _);
            if (opPrefab != null)
            {
                _hangarHeroInstance = new GameObject("HangarHeroVisual");
                _hangarHeroInstance.transform.SetParent(_hangarHeroRoot.transform, false);

                GameObject body = Instantiate(opPrefab, _hangarHeroInstance.transform, false);
                body.transform.localPosition = Vector3.zero;
                body.transform.localRotation = Quaternion.identity;

                Collider[] bodyCols = body.GetComponentsInChildren<Collider>(true);
                for (int i = 0; i < bodyCols.Length; i++)
                {
                    if (Application.isPlaying) Destroy(bodyCols[i]);
                    else DestroyImmediate(bodyCols[i]);
                }

                Color opAccent = new Color(0.18f, 0.78f, 1f, 1f);
                if (_catalog.TryGetOperator(opId, out OperatorDefinition opDef)
                    && ColorUtility.TryParseHtmlString(opDef.AccentColorHex, out Color parsedAccent))
                {
                    opAccent = parsedAccent;
                }

                Renderer[] rends = body.GetComponentsInChildren<Renderer>(true);
                if (rends.Length > 0)
                {
                    Bounds b = rends[0].bounds;
                    for (int i = 1; i < rends.Length; i++) b.Encapsulate(rends[i].bounds);
                    if (b.size.y > 0.05f)
                    {
                        float scale = 1.85f / b.size.y;
                        body.transform.localScale *= scale;
                        b = rends[0].bounds;
                        for (int i = 1; i < rends.Length; i++) b.Encapsulate(rends[i].bounds);
                        body.transform.position += Vector3.up * (_hangarHeroRoot.transform.position.y - b.min.y);
                    }
                }

                OperatorShowcasePreview.ApplyOperatorAccentAndWebSafeMaterials(body, opAccent);

                GameObject wpnPrefab = Resources.Load<GameObject>("Weapons/" + wpnId);
                if (wpnPrefab != null)
                {
                    ArenaRuntimeBootstrap.BotWeaponGripSpec grip = ArenaRuntimeBootstrap.GetBotWeaponGripSpec(wpnId);
                    var mount = new GameObject("HangarWeaponMount");
                    mount.transform.SetParent(_hangarHeroInstance.transform, false);
                    mount.transform.localPosition = grip.MountLocalPos;
                    mount.transform.localRotation = Quaternion.Euler(grip.LocalEuler);
                    GameObject wpn = Instantiate(wpnPrefab, mount.transform, false);
                    wpn.transform.localPosition = Vector3.zero;
                    wpn.transform.localRotation = Quaternion.identity;
                    Collider[] wCols = wpn.GetComponentsInChildren<Collider>(true);
                    for (int i = 0; i < wCols.Length; i++)
                    {
                        if (Application.isPlaying) Destroy(wCols[i]);
                        else DestroyImmediate(wCols[i]);
                    }
                    OperatorShowcasePreview.ApplyOperatorAccentAndWebSafeMaterials(wpn, opAccent);
                }
            }

            RefreshMenuBadges();
        }

        private void ApplyHangarLobbyChrome()
        {
            GameObject canvasGo = GameObject.Find("BootHubCanvas");
            if (canvasGo == null)
            {
                return;
            }

            _menuUpgradeController = canvasGo.GetComponent<MainMenuUpgradeController>();
            if (_menuUpgradeController == null)
            {
                _menuUpgradeController = canvasGo.AddComponent<MainMenuUpgradeController>();
                _menuUpgradeController.Initialize(canvasGo.transform);
                _menuUpgradeController.OnPrivacySettingsRequested += () =>
                {
                    bool current = PlayerPrefs.GetInt("vb_ad_consent", 1) == 1;
                    PlayerPrefs.SetInt("vb_ad_consent", current ? 0 : 1);
                    Debug.Log($"[StudioBootstrap] Privacy consent toggled to {!current}");
                };
            }

            _menuUpgradeController.ApplyLobbyLayoutStyle(canvasGo.transform);
            RefreshMenuBadges();
        }

        public void RefreshMenuBadges()
        {
            if (_menuUpgradeController == null)
            {
                return;
            }

            int xp = ProgressionService != null ? ProgressionService.AccountXp : PlayerPrefs.GetInt("player_xp", 0);
            int scrap = ProgressionService != null ? ProgressionService.ScrapBalance : PlayerPrefs.GetInt("player_scrap", 0);
            int rank = ProgressionService != null ? ProgressionService.AccountLevel : PlayerProgressionService.ComputeLevelFromXp(xp);
            _menuUpgradeController.UpdateProfileBadge(rank, xp, scrap);

            PlayerProfileRecord profile = PlayerProfileStore.Load();
            string opId = !string.IsNullOrEmpty(profile.EquippedOperatorId) ? profile.EquippedOperatorId : "op_vanguard";
            string wpnId = !string.IsNullOrEmpty(profile.EquippedPrimaryWeaponId) ? profile.EquippedPrimaryWeaponId : "wpn_ar9_pulse";

            string opName = opId;
            string role = "OPERATOR";
            Color accent = new Color(0.18f, 0.78f, 1f, 1f);
            if (_catalog.TryGetOperator(opId, out OperatorDefinition opDef))
            {
                opName = opDef.DisplayName;
                role = opDef.Role.ToString();
                if (ColorUtility.TryParseHtmlString(opDef.AccentColorHex, out Color parsed)) accent = parsed;
            }

            string wpnName = _catalog.TryGetWeapon(wpnId, out WeaponDefinition wpnDef) ? wpnDef.DisplayName : wpnId;
            _menuUpgradeController.UpdateLoadoutBadge(opName, role, wpnName, accent);
        }

        private static Material CreateHangarMaterial(Shader shader, Color baseColor, Color gridColor, Color trimColor, float trimIntensity)
        {
            var mat = new Material(shader);
            if (mat.HasProperty(TacticalShaderIds.BaseColor))
            {
                mat.SetColor(TacticalShaderIds.BaseColor, baseColor);
            }
            if (mat.HasProperty(TacticalShaderIds.GridColor))
            {
                mat.SetColor(TacticalShaderIds.GridColor, gridColor);
            }
            if (mat.HasProperty(TacticalShaderIds.TeamColor))
            {
                mat.SetColor(TacticalShaderIds.TeamColor, trimColor);
            }
            if (mat.HasProperty(TacticalShaderIds.TrimIntensity))
            {
                mat.SetFloat(TacticalShaderIds.TrimIntensity, trimIntensity);
            }
            mat.color = baseColor;
            return mat;
        }

        private static void CreateHangarBlock(Transform parent, string name, Vector3 pos, Vector3 scale, Material mat)
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            go.transform.localScale = scale;
            if (go.TryGetComponent(out Collider col))
            {
                Destroy(col);
            }
            if (go.TryGetComponent(out Renderer rend) && mat != null)
            {
                rend.sharedMaterial = mat;
            }
        }

        public void BindBootHubButtonsIfNeeded()
        {
            EnsureSoloStoryButtonOnBootCanvas();
            BindSceneButton("Btn_PlaySoloStory", LaunchStoryMode);
            BindSceneButton("Btn_PlayBotTdm", LaunchBotTdmArena);
            BindSceneButton("Btn_PlayBotFFA", LaunchBotFreeForAllArena);
            BindSceneButton("Btn_PlayBotDomination", LaunchBotDominationArena);
            BindSceneButton("Btn_PrivacyOptions", OpenPrivacyOptionsForm);
        }

        private void EnsureSoloStoryButtonOnBootCanvas()
        {
            if (GameObject.Find("Btn_PlaySoloStory") != null)
            {
                return;
            }

            GameObject canvasGo = GameObject.Find("BootHubCanvas");
            if (canvasGo == null)
            {
                return;
            }

            if (canvasGo.GetComponent<MainMenuUpgradeController>() == null)
            {
                var menuUpgrade = canvasGo.AddComponent<MainMenuUpgradeController>();
                menuUpgrade.Initialize(canvasGo.transform);
                menuUpgrade.OnPrivacySettingsRequested += () =>
                {
                    bool current = PlayerPrefs.GetInt("vb_ad_consent", 1) == 1;
                    PlayerPrefs.SetInt("vb_ad_consent", current ? 0 : 1);
                    Debug.Log($"[StudioBootstrap] Privacy consent toggled to {!current}");
                };
            }

            if (canvasGo.GetComponent<LoadingScreenOverlay>() == null)
            {
                canvasGo.AddComponent<LoadingScreenOverlay>();
            }

            var btnGo = new GameObject("Btn_PlaySoloStory", typeof(RectTransform), typeof(Image), typeof(Button));
            btnGo.transform.SetParent(canvasGo.transform, false);
            RectTransform rt = btnGo.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = new Vector2(0f, 150f);
            rt.sizeDelta = new Vector2(360f, 68f);

            Image img = btnGo.GetComponent<Image>();
            img.color = new Color(0.14f, 0.42f, 0.68f, 0.95f);

            Button btn = btnGo.GetComponent<Button>();
            btn.targetGraphic = img;
            btn.onClick.AddListener(LaunchStoryMode);

            var labelGo = new GameObject("Label", typeof(RectTransform), typeof(TextMeshProUGUI));
            labelGo.transform.SetParent(btnGo.transform, false);
            RectTransform lrt = labelGo.GetComponent<RectTransform>();
            lrt.anchorMin = Vector2.zero;
            lrt.anchorMax = Vector2.one;
            lrt.offsetMin = Vector2.zero;
            lrt.offsetMax = Vector2.zero;

            TMP_Text tmp = labelGo.GetComponent<TextMeshProUGUI>();
            tmp.text = "PLAY SOLO / STORY";
            tmp.fontSize = 24f;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.color = Color.white;
            tmp.raycastTarget = false;

            GameObject titleGo = GameObject.Find("TitleText");
            if (titleGo != null && titleGo.TryGetComponent(out RectTransform titleRt) && titleRt.anchoredPosition.y < 195f)
            {
                titleRt.anchoredPosition = new Vector2(0f, 220f);
            }
        }

        private static void BindSceneButton(string buttonObjectName, UnityAction action)
        {
            GameObject buttonGo = GameObject.Find(buttonObjectName);
            if (buttonGo == null)
            {
                return;
            }

            Button button = buttonGo.GetComponent<Button>();
            if (button == null || button.onClick.GetPersistentEventCount() > 0)
            {
                return;
            }

            button.onClick.RemoveAllListeners();
            button.onClick.AddListener(action);
        }

        public async Task<bool> InitializeServicesAsync(bool useMemorySave)
        {
            ConfigureLandscapeOrientation();

            ISaveService saveService = useMemorySave
                ? new MemorySaveService()
                : new PlayerPrefsSaveService();
            await saveService.InitializeAsync();
            ServiceLocator.Register<ISaveService>(saveService);

            IAudioService audioService = new MockAudioService();
            await audioService.InitializeAsync();
            ServiceLocator.Register<IAudioService>(audioService);

            var billingService = new MockBillingService(saveService);
            billingService.ConfigureProducts(new[]
            {
                new ProductDefinition(PlayerProgressionService.ProductRemoveAds, ProductType.NonConsumable)
                {
                    LocalizedPrice = "$2.99"
                },
                new ProductDefinition(PlayerProgressionService.ProductVanguardCosmeticPack, ProductType.NonConsumable)
                {
                    LocalizedPrice = "$4.99"
                }
            });
            await billingService.InitializeAsync();
            ServiceLocator.Register<IBillingService>(billingService);

            var adsService = new MockAdsService();
            await adsService.InitializeAsync();
            await adsService.GatherConsentAsync();
            adsService.AdsEnabled = !billingService.HasRemoveAds;
            ServiceLocator.Register<IAdsService>(adsService);

            var firebaseService = new MockFirebaseService();
            firebaseService.SetRemoteConfigDefaults(new Dictionary<string, object>
            {
                { "matchmaking_bot_fill_timeout_sec", 10L },
                { "autofire_acquire_delay_ms", 100L },
                { "tdm_score_limit", 40L }
            });
            await firebaseService.InitializeAsync();
            await firebaseService.FetchAndActivateRemoteConfigAsync();
            ServiceLocator.Register<IFirebaseService>(firebaseService);

            var playGamesService = new MockPlayGamesService();
            await playGamesService.InitializeAsync();
            await playGamesService.AuthenticateAsync();
            ServiceLocator.Register<IPlayGamesService>(playGamesService);

            LoadedHudProfile = HudLayoutValidator.LoadProfile(saveService);
            ProgressionService = new PlayerProgressionService(
                initialScrap: saveService.GetInt("player_scrap", 0),
                initialXp: saveService.GetInt("player_xp", 0));

            ServicesReady = true;
            return true;
        }

        public void OpenPrivacyOptionsForm()
        {
            if (ServiceLocator.TryGet<IAdsService>(out IAdsService adsService))
            {
                adsService.ShowPrivacyOptionsForm();
            }
        }

        public void LaunchBotTdmArena()
        {
            CharacterLoadoutSelectionScreen.Open(GameMode.TeamDeathmatch);
        }

        public void LaunchBotFreeForAllArena()
        {
            CharacterLoadoutSelectionScreen.Open(GameMode.FreeForAll);
        }

        public void LaunchBotDominationArena()
        {
            CharacterLoadoutSelectionScreen.Open(GameMode.Domination);
        }

        public void LaunchStoryMode()
        {
            CharacterLoadoutSelectionScreen.Open(GameMode.Story);
        }

        private static void ConfigureLandscapeOrientation()
        {
            if (Application.platform == RuntimePlatform.WebGLPlayer)
            {
                return;
            }

            if (Application.isMobilePlatform)
            {
                Screen.autorotateToPortrait = false;
                Screen.autorotateToPortraitUpsideDown = false;
                Screen.autorotateToLandscapeLeft = true;
                Screen.autorotateToLandscapeRight = true;
                Screen.orientation = ScreenOrientation.AutoRotation;
            }
        }
    }
}
