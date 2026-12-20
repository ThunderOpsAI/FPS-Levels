using NUnit.Framework;
using UnityEngine;
using VanguardBreach.View.Integration.Ads;

namespace FPS.Tests.Integration.Editor
{
    public sealed class AdsAndConsentTests
    {
        [Test]
        public void NoOpAdService_ShowRewardedAd_ReturnsUnavailableFalse()
        {
            IAdService service = new NoOpAdService();
            service.Initialize(hasUserConsent: true);

            bool? result = null;
            service.ShowRewardedAd(NoOpAdService.TestRewardedPlacementId, rewarded => result = rewarded);

            Assert.That(result, Is.False);
        }

        [Test]
        public void ConsentToggle_PersistsInPlayerPrefs()
        {
            const string key = "vb_ad_consent";
            int previous = PlayerPrefs.GetInt(key, 1);
            try
            {
                PlayerPrefs.SetInt(key, 0);
                Assert.That(PlayerPrefs.GetInt(key, 1), Is.EqualTo(0));

                PlayerPrefs.SetInt(key, 1);
                Assert.That(PlayerPrefs.GetInt(key, 0), Is.EqualTo(1));
            }
            finally
            {
                PlayerPrefs.SetInt(key, previous);
            }
        }
    }
}
