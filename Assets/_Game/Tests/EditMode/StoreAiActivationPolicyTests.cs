using AfterClosing.AI;
using AfterClosing.Core.State;
using NUnit.Framework;

namespace AfterClosing.Tests.EditMode
{
    public sealed class StoreAiActivationPolicyTests
    {
        [TestCase(StorePhase.Open, false)]
        [TestCase(StorePhase.ClosingWarning, false)]
        [TestCase(StorePhase.Closed, true)]
        [TestCase(StorePhase.Settlement, true)]
        [TestCase(StorePhase.MissionComplete, false)]
        [TestCase(StorePhase.MissionFailed, false)]
        public void IsActiveByDefault_MatchesStorePhasePolicy(
            StorePhase phase,
            bool expected)
        {
            Assert.That(
                StoreAiActivationPolicy.IsActiveByDefault(phase),
                Is.EqualTo(expected));
        }
    }
}
