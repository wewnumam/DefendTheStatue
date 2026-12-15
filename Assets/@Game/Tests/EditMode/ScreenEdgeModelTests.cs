using NUnit.Framework;
using ProjectTA.Module.GameFlow;
using UnityEngine;

namespace ProjectTA.Tests.EditMode
{
    /// <summary>
    /// Spawn telegraph placement: a marker off screen has to land on the border in the direction it
    /// came from, and an on-screen one must not be dragged anywhere.
    /// </summary>
    public class ScreenEdgeModelTests
    {
        [Test]
        public void PointInsideTheView_IsUnchanged()
        {
            var inside = new Vector2(0.5f, 0.65f);

            Vector2 clamped = ScreenEdgeModel.ClampViewport(inside, 0.1f);

            Assert.That(clamped.x, Is.EqualTo(inside.x).Within(1e-5f));
            Assert.That(clamped.y, Is.EqualTo(inside.y).Within(1e-5f));
        }

        [Test]
        public void PointPastTheRightBorder_StopsAtTheInset()
        {
            Vector2 clamped = ScreenEdgeModel.ClampViewport(new Vector2(1.4f, 0.5f), 0.1f);

            Assert.That(clamped.x, Is.EqualTo(0.9f).Within(1e-5f));
            Assert.That(clamped.y, Is.EqualTo(0.5f).Within(1e-5f));
        }

        [Test]
        public void PointPastTwoBorders_LandsInTheCorner()
        {
            Vector2 clamped = ScreenEdgeModel.ClampViewport(new Vector2(-0.3f, 2f), 0.05f);

            Assert.That(clamped.x, Is.EqualTo(0.05f).Within(1e-5f));
            Assert.That(clamped.y, Is.EqualTo(0.95f).Within(1e-5f));
        }

        [Test]
        public void AMarginWiderThanTheScreen_StaysInsideTheUnitSquare()
        {
            Vector2 clamped = ScreenEdgeModel.ClampViewport(new Vector2(0.5f, 0.5f), 5f);

            Assert.That(clamped.x, Is.InRange(0f, 1f));
            Assert.That(clamped.y, Is.InRange(0f, 1f));
        }
    }
}
