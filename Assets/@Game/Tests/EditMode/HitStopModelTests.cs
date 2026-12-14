using NUnit.Framework;
using ProjectTA.Module.GameFlow;

namespace ProjectTA.Tests.EditMode
{
    /// <summary>
    /// Kill freeze: unscaled countdown, longest request wins, and the ending is reported exactly once.
    /// </summary>
    public class HitStopModelTests
    {
        private HitStopModel _model;

        [SetUp]
        public void SetUp()
        {
            _model = new HitStopModel();
        }

        [Test]
        public void FreshModel_IsNotActive()
        {
            Assert.That(_model.IsActive, Is.False);
            Assert.That(_model.Tick(1f), Is.False);
        }

        [Test]
        public void Request_StartsTheFreezeForTheAskedDuration()
        {
            _model.Request(0.06f);

            Assert.That(_model.IsActive, Is.True);
            _model.Tick(0.03f);
            Assert.That(_model.Remaining, Is.EqualTo(0.03f).Within(1e-5f));
        }

        [Test]
        public void OverlappingRequests_KeepTheLongerFreeze()
        {
            _model.Request(0.2f);
            _model.Request(0.05f);

            Assert.That(_model.Remaining, Is.EqualTo(0.2f).Within(1e-5f));
        }

        [Test]
        public void Tick_ReportsTheEndOnlyOnTheTickItRunsOut()
        {
            _model.Request(0.06f);

            Assert.That(_model.Tick(0.05f), Is.False);
            Assert.That(_model.IsActive, Is.True);

            Assert.That(_model.Tick(0.05f), Is.True);
            Assert.That(_model.IsActive, Is.False);
            Assert.That(_model.Tick(0.05f), Is.False);
        }

        [Test]
        public void Clear_DropsTheFreezeWithoutReportingIt()
        {
            _model.Request(0.2f);

            _model.Clear();

            Assert.That(_model.IsActive, Is.False);
            Assert.That(_model.Tick(0.01f), Is.False);
        }
    }
}
