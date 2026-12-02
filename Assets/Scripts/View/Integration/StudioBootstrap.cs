using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using FPS.Online.Meta;
using FPS.Core.Match;
using Studio.Core.Ads;
using Studio.Core.Billing;
using Studio.Core.Firebase;
using Studio.Core.Foundation;
using Studio.Core.PlayGames;
using UnityEngine;
using UnityEngine.SceneManagement;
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
        public const string SelectedOperatorPrefKey = "vanguard_selected_operator";
        public const string SelectedPrimaryWeaponPrefKey = "vanguard_selected_primary_weapon";
        public const string SelectedSidearmPrefKey = "vanguard_selected_sidearm";

        private async void Awake()
        {
            if (initializeOnAwake)
            {
                await InitializeServicesAsync(useMemorySave: false);
                if (autoLoadMainScene && !string.IsNullOrEmpty(nextSceneName))
                {
                    SceneManager.LoadScene(nextSceneName);
                }
            }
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
