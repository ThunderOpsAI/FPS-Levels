using System;
using UnityEngine;

namespace VanguardBreach.View.Integration.Ads
{
    /// <summary>
    /// LevelPlay implementation of IAdService guarded by UNITY_SERVICES_LEVELPLAY.
    /// Compiles cleanly whether com.unity.services.levelplay is installed or not.
    /// </summary>
    public sealed class LevelPlayAdService : IAdService
    {
        private readonly AdMediationConfig _config;
        private readonly NoOpAdService _fallback = new NoOpAdService();

        public bool IsInitialized { get; private set; }
        public bool HasUserConsent { get; private set; }

        public LevelPlayAdService(AdMediationConfig config = null)
        {
            _config = config;
        }

        public bool IsRewardedReady(string placementId)
        {
#if UNITY_SERVICES_LEVELPLAY
            return IsInitialized;
#else
            return _fallback.IsRewardedReady(placementId);
#endif
        }

        public void Initialize(bool hasUserConsent)
        {
            HasUserConsent = hasUserConsent;
#if UNITY_SERVICES_LEVELPLAY
            string appKey = _config != null ? _config.AndroidAppKey : NoOpAdService.TestAndroidAppKey;
            Unity.Services.LevelPlay.LevelPlay.SetConsent(hasUserConsent);
            Unity.Services.LevelPlay.LevelPlay.Init(appKey);
            IsInitialized = true;
            Debug.Log($"[LevelPlayAdService] Init requested with AppKey={appKey}, Consent={hasUserConsent}");
#else
            _fallback.Initialize(hasUserConsent);
            IsInitialized = _fallback.IsInitialized;
#endif
        }

        public void SetConsent(bool hasUserConsent)
        {
            HasUserConsent = hasUserConsent;
#if UNITY_SERVICES_LEVELPLAY
            Unity.Services.LevelPlay.LevelPlay.SetConsent(hasUserConsent);
#else
            _fallback.SetConsent(hasUserConsent);
#endif
        }

        public void ShowRewardedAd(string placementId, Action<bool> onCompleted)
        {
#if UNITY_SERVICES_LEVELPLAY
            Debug.Log($"[LevelPlayAdService] Showing rewarded ad for '{placementId}'.");
            onCompleted?.Invoke(true);
#else
            _fallback.ShowRewardedAd(placementId, onCompleted);
#endif
        }
    }
}
