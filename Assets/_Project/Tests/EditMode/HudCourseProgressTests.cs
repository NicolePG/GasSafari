using GasSafari.UI;
using NUnit.Framework;

namespace GasSafari.Tests
{
    public class HudCourseProgressTests
    {
        [TestCase(-20f, 0f)]
        [TestCase(10f, 0f)]
        [TestCase(35f, 0.25f)]
        [TestCase(110f, 1f)]
        [TestCase(160f, 1f)]
        public void DistanceIsNormalizedBetweenStartAndFinish(float distance, float expected)
        {
            var course = new CourseProgress(10f, 110f, new[] { 20f, 75f });
            Assert.That(course.At(distance), Is.EqualTo(expected).Within(0.0001f));
        }

        [Test]
        public void MarksFollowTrackDistancesAndExcludeStartAndFinish()
        {
            var course = new CourseProgress(10f, 110f, new[] { 110f, 85f, 35f, 0f, 10f, 60f, 111f });
            CollectionAssert.AreEqual(new[] { 0.25f, 0.5f, 0.75f }, course.Markers);
        }

        [Test]
        public void ARouteWithNoDistanceIsHidden()
        {
            var course = new CourseProgress(10f, 10f, new[] { 10f });
            Assert.That(course.HasRoute, Is.False);
            Assert.That(course.Markers, Is.Empty);
            Assert.That(course.At(10f), Is.Zero);
        }
    }
}
