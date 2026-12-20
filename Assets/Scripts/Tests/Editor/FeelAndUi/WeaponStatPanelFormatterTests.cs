using FPS.Core.Catalog;
using FPS.Core.Models;
using NUnit.Framework;
using VanguardBreach.View.UI;

namespace FPS.Tests.FeelAndUi.Editor
{
    public sealed class WeaponStatPanelFormatterTests
    {
        [Test]
        public void Format_NullDefinition_ReturnsNotAvailableForAllStats()
        {
            WeaponStatReadout readout = WeaponStatPanelFormatter.Format(null);

            Assert.That(readout.RofText, Is.EqualTo(WeaponStatPanelFormatter.NotAvailable));
            Assert.That(readout.DamageText, Is.EqualTo(WeaponStatPanelFormatter.NotAvailable));
            Assert.That(readout.RangeText, Is.EqualTo(WeaponStatPanelFormatter.NotAvailable));
            Assert.That(readout.AccuracyText, Is.EqualTo(WeaponStatPanelFormatter.NotAvailable));
            Assert.That(readout.RecoilText, Is.EqualTo(WeaponStatPanelFormatter.NotAvailable));
            Assert.That(readout.MagazineSizeText, Is.EqualTo(WeaponStatPanelFormatter.NotAvailable));
        }

        [Test]
        public void Format_Ar9PulseRifle_FormatsReadOnlyCatalogStats()
        {
            var catalog = new DefaultCatalogRegistry();
            Assert.That(catalog.TryGetWeapon("wpn_ar9_pulse", out WeaponDefinition ar9), Is.True);

            WeaponStatReadout readout = WeaponStatPanelFormatter.Format(ar9);

            Assert.That(readout.RofText, Does.EndWith("RPM"));
            Assert.That(readout.DamageText, Is.Not.EqualTo(WeaponStatPanelFormatter.NotAvailable));
            Assert.That(readout.MagazineSizeText, Is.EqualTo(ar9.ClipSize.ToString()));
        }
    }
}
