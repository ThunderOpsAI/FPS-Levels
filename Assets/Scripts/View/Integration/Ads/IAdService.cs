using System;

namespace VanguardBreach.View.Integration.Ads
{
    /// <summary>
    /// Abstraction for LevelPlay / Ads Mediation with consent and rewarded placement support.
    /// </summary>
    public interface IAdService
    {
        bool IsInitialized { get; }
        bool HasUserConsent { get; }
        bool IsRewardedReady(string placementId);
        void Initialize(bool hasUserConsent);
        void SetConsent(bool hasUserConsent);
        void ShowRewardedAd(string placementId, Action<bool> onCompleted);
    }
}
