using System;
using UnityEngine;

namespace VanguardBreach.View.Integration.Ads
{
    /// <summary>
    /// No-op fallback implementation of IAdService using LevelPlay TEST IDs.
    /// Used until com.unity.services.levelplay is installed in Unity Package Manager.
    /// </summary>
    public sealed class NoOpAdService : IAdService
    {
        public const string TestAndroidAppKey = "85460dcd";
        public const string TestRewardedPlacementId = "loadout_supply_drop";

        public bool IsInitialized { get; private set; }
        public bool HasUserConsent { get; private set; }

        public bool IsRewardedReady(string placementId) => IsInitialized;

        public void Initialize(bool hasUserConsent)
        {
            HasUserConsent = hasUserConsent;
            IsInitialized = true;
            Debug.Log($"[NoOpAdService] Initialized with TEST AppKey={TestAndroidAppKey}, Consent={hasUserConsent}");
        }

        public void SetConsent(bool hasUserConsent)
        {
            HasUserConsent = hasUserConsent;
            Debug.Log($"[NoOpAdService] Consent updated: {hasUserConsent}");
        }

        public void ShowRewardedAd(string placementId, Action<bool> onCompleted)
        {
            Debug.Log($"[NoOpAdService] Rewarded ad requested for placement '{placementId}' (no-op).");
            onCompleted?.Invoke(false);
        }
    }
}
