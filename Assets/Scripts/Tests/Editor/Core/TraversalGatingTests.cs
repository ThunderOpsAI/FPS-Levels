using FPS.Core.Catalog;
using FPS.Core.Models;
using FPS.Core.Story;
using NUnit.Framework;

namespace FPS.Tests.Core.Editor
{
    public sealed class TraversalGatingTests
    {
        [Test]
        public void OperatorToTraversalGadget_MapsOneToOne()
        {
            Assert.AreEqual(TraversalGadgetType.Jetpack, OperatorRegistry.GetSignatureGadget("op_vanguard"));
            Assert.AreEqual(TraversalGadgetType.GrapplingHook, OperatorRegistry.GetSignatureGadget("op_phantom"));
            Assert.AreEqual(TraversalGadgetType.JumpPad, OperatorRegistry.GetSignatureGadget("op_aegis"));
            Assert.AreEqual(TraversalGadgetType.PhaseBlink, OperatorRegistry.GetSignatureGadget("op_pulse"));
            Assert.AreEqual(TraversalGadgetType.None, OperatorRegistry.GetSignatureGadget("op_marksman"));
        }

        [Test]
        public void TraversalEnvelope_JetpackLiftIsLessThanJumpPadLift()
        {
            Assert.Less(
                TraversalGadgetEnvelope.JetpackMaxVerticalLiftMeters,
                TraversalGadgetEnvelope.JumpPadVerticalLiftMeters);
        }

        [Test]
        public void LevelOneLayoutBlueprint_ValidateTraversalReachability_Passes()
        {
            bool ok = LevelOneLayoutBlueprint.ValidateTraversalReachability(out string failingId);
            Assert.IsTrue(ok, "Expected all Level 1 obstacles to be within traversal gadget envelopes, but failed on: " + failingId);
            Assert.IsNull(failingId);
        }
    }
}
