using UnityEngine;

namespace VanguardBreach.View.Integration.Ads
{
    /// <summary>
    /// Configuration ScriptableObject for LevelPlay test/production app keys and placements.
    /// </summary>
    [CreateAssetMenu(fileName = "AdMediationConfig", menuName = "VanguardBreach/Ads/Ad Mediation Config")]
    public sealed class AdMediationConfig : ScriptableObject
    {
        [Header("LevelPlay Test Keys (UNVERIFIED until tested in Unity)")]
        [SerializeField] private string _androidAppKey = "85460dcd";
        [SerializeField] private string _rewardedPlacementId = "loadout_supply_drop";

        public string AndroidAppKey => _androidAppKey;
        public string RewardedPlacementId => _rewardedPlacementId;
    }
}
