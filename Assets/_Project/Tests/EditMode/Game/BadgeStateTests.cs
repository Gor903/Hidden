using Hidden.Game;
using NUnit.Framework;

namespace Hidden.Tests.Game
{
    public class BadgeStateTests
    {
        const float Eps = 1e-3f;
        static readonly AnimConfig Config = new AnimConfig();

        [Test]
        public void Badge_PopsOvershootsAndHolds()
        {
            var badge = new BadgeState(Config);

            badge.Tick(BadgeKind.Question, 0f);
            Assert.AreEqual(BadgeKind.Question, badge.Kind, "a new kind shows at once");
            Assert.AreEqual(0f, badge.Scale, Eps);

            badge.Tick(BadgeKind.Question, Config.badgePopSeconds * Config.badgePeakAt);
            Assert.AreEqual(1f + Config.badgeOvershoot, badge.Scale, Eps);

            badge.Tick(BadgeKind.Question, Config.badgePopSeconds * (1f - Config.badgePeakAt));
            Assert.AreEqual(1f, badge.Scale, Eps);

            badge.Tick(BadgeKind.None, Config.badgeHoldSeconds * 0.5f);
            Assert.AreEqual(BadgeKind.Question, badge.Kind, "a flicker must not strobe");
            Assert.AreEqual(1f, badge.Scale, Eps);

            badge.Tick(BadgeKind.None, Config.badgeHoldSeconds * 0.6f);
            Assert.AreEqual(BadgeKind.None, badge.Kind);
            Assert.AreEqual(0f, badge.Scale, Eps);
        }

        [Test]
        public void Badge_ComingBackInsideTheHold_KeepsShowing()
        {
            var badge = new BadgeState(Config);
            badge.Tick(BadgeKind.Alert, Config.badgePopSeconds);
            badge.Tick(BadgeKind.None, Config.badgeHoldSeconds * 0.9f);
            badge.Tick(BadgeKind.Alert, 0.01f);
            badge.Tick(BadgeKind.None, Config.badgeHoldSeconds * 0.9f);

            Assert.AreEqual(BadgeKind.Alert, badge.Kind);
            Assert.AreEqual(1f, badge.Scale, Eps, "it must not pop again");
        }

        [Test]
        public void Badge_AnotherKind_PopsAgain()
        {
            var badge = new BadgeState(Config);
            badge.Tick(BadgeKind.Question, Config.badgePopSeconds);
            badge.Tick(BadgeKind.Alert, 0f);

            Assert.AreEqual(BadgeKind.Alert, badge.Kind);
            Assert.AreEqual(0f, badge.Scale, Eps);
        }
    }
}
