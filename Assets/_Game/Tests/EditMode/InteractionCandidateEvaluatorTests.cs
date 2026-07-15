using AfterClosing.Gameplay.Interaction;
using NUnit.Framework;
using UnityEngine;

namespace AfterClosing.Tests.EditMode
{
    public sealed class InteractionCandidateEvaluatorTests
    {
        [Test]
        public void IsWithinDistance_IncludesBoundaryAndRejectsNegativeRange()
        {
            Assert.That(
                InteractionCandidateEvaluator.IsWithinDistance(
                    Vector3.zero,
                    new Vector3(0f, 0f, 2.5f),
                    2.5f),
                Is.True);
            Assert.That(
                InteractionCandidateEvaluator.IsWithinDistance(
                    Vector3.zero,
                    Vector3.zero,
                    -0.1f),
                Is.False);
        }

        [Test]
        public void CalculateScore_RejectsTargetOutsideRange()
        {
            float score = InteractionCandidateEvaluator.CalculateScore(
                Vector3.zero,
                Vector3.forward,
                new Vector3(0f, 0f, 3f),
                2.5f,
                0.45f);

            Assert.That(score, Is.EqualTo(InteractionCandidateEvaluator.InvalidScore));
        }

        [Test]
        public void CalculateScore_RejectsTargetOutsideForwardCone()
        {
            float score = InteractionCandidateEvaluator.CalculateScore(
                Vector3.zero,
                Vector3.forward,
                Vector3.right,
                2.5f,
                0.45f);

            Assert.That(score, Is.EqualTo(InteractionCandidateEvaluator.InvalidScore));
        }

        [Test]
        public void CalculateScore_PrefersCenteredTargetAtSameDistance()
        {
            float centered = InteractionCandidateEvaluator.CalculateScore(
                Vector3.zero,
                Vector3.forward,
                new Vector3(0f, 0f, 2f),
                3f,
                0.2f);
            float offCenter = InteractionCandidateEvaluator.CalculateScore(
                Vector3.zero,
                Vector3.forward,
                new Vector3(1f, 0f, Mathf.Sqrt(3f)),
                3f,
                0.2f);

            Assert.That(centered, Is.GreaterThan(offCenter));
        }
    }
}
