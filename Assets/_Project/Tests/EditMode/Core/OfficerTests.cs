using System;
using System.Collections.Generic;
using Hidden.Core;
using NUnit.Framework;

namespace Hidden.Tests.Core
{
    public class OfficerTests
    {
        const float Dt = 0.02f;
        const float Eps = 1e-3f;

        static readonly StealthConfig Config = new StealthConfig();
        static readonly Vec2 Away = new Vec2(1.5f, 1.5f);

        static readonly GridMap Room = GridMap.Parse(new[]
        {
            "##############",
            "#............#",
            "#............#",
            "#............#",
            "#............#",
            "#............#",
            "#............#",
            "#............#",
            "##############",
        });

        // A wall with one gap at the right-hand end splits the room into two lanes.
        static readonly GridMap Lanes = GridMap.Parse(new[]
        {
            "##############",
            "#............#",
            "#............#",
            "##########...#",
            "#............#",
            "#............#",
            "##############",
        });

        static ViewField Eyes => Config.officer.View();

        static Officer At(float x, float y, float facing, GridMap map = null) =>
            new Officer(map ?? Room, new FixedPose(x, y, facing), Eyes, Config);

        static void Run(Officer officer, Vec2 player, float seconds, float multiplier = 1f)
        {
            int ticks = (int)Math.Round(seconds / Dt);
            for (int i = 0; i < ticks; i++) officer.Tick(player, multiplier, Dt);
        }

        static float RunUntil(Officer officer, Vec2 player, float multiplier, Func<bool> done, float limit = 30f)
        {
            float t = 0f;
            while (!done())
            {
                Assert.Less(t, limit, "never happened; state " + officer.State + " at " + officer.Pose.Position);
                officer.Tick(player, multiplier, Dt);
                t += Dt;
            }
            return t;
        }

        static float Until(Officer officer, OfficerState state, Vec2 player, float multiplier = 1f) =>
            RunUntil(officer, player, multiplier, () => officer.State == state);

        // A look too short for an alert, which leaves the officer wondering what was there.
        static void Glimpse(Officer officer, Vec2 seen)
        {
            Run(officer, seen, 0.14f);
            Until(officer, OfficerState.Suspicious, Away, 0f);
        }

        static void AssertAt(Vec2 expected, Vec2 actual, float tolerance = 0.01f)
        {
            Assert.LessOrEqual(Vec2.Distance(expected, actual), tolerance, "expected " + expected + " but was " + actual);
        }

        // ---- calm ----

        [Test]
        public void Calm_FollowsItsSchedule()
        {
            var patrol = new PatrolSchedule(new[] { new Vec2(5.5f, 5.5f), new Vec2(9.5f, 5.5f) }, 1.5f, 0.5f, 180f, 0.7f);
            var officer = new Officer(Room, patrol, Eyes, Config);
            float time = 0f;
            for (int i = 0; i < 400; i++)
            {
                officer.Tick(Away, 0f, Dt);
                time += Dt;
                Pose expected = patrol.PoseAt(time);
                AssertAt(expected.Position, officer.Pose.Position, Eps);
                Assert.AreEqual(0f, Angles.Delta(expected.Facing, officer.Pose.Facing), 0.05f);
            }
            Assert.AreEqual(OfficerState.Calm, officer.State);
        }

        [Test]
        public void Calm_StartsAtTheScheduleStart()
        {
            var officer = At(4.5f, 4.5f, 30f);
            AssertAt(new Vec2(4.5f, 4.5f), officer.Pose.Position);
            Assert.AreEqual(30f, officer.Pose.Facing, Eps);
            Assert.AreEqual(0f, officer.Suspicion);
        }

        [Test]
        public void Calm_AGlimpse_StaysCalmAndDrains()
        {
            var officer = At(2.5f, 4.5f, 0f);
            Run(officer, new Vec2(5.5f, 4.5f), 0.06f);
            Assert.AreEqual(0.06f / Config.officer.reactionSeconds, officer.Suspicion, 0.01f);
            Run(officer, Away, 1f);
            Assert.AreEqual(OfficerState.Calm, officer.State);
            Assert.AreEqual(0f, officer.Suspicion);
        }

        [Test]
        public void Focus_GoesStraightToAlert_InTheReactionTime()
        {
            var officer = At(2.5f, 4.5f, 0f);
            float t = RunUntil(officer, new Vec2(5.5f, 4.5f), 1f, () => officer.State != OfficerState.Calm);
            Assert.AreEqual(OfficerState.Alert, officer.State, "there is no question on the way");
            Assert.AreEqual(Config.officer.reactionSeconds, t, Dt + Eps);
        }

        [Test]
        public void Focus_ALookTooShortForAnAlert_LeavesHimSuspicious()
        {
            var officer = At(2.5f, 4.5f, 0f);
            var seen = new Vec2(5.5f, 4.5f);
            Run(officer, seen, 0.14f);
            Assert.AreEqual(OfficerState.Calm, officer.State);
            officer.Tick(Away, 0f, Dt);
            Assert.AreEqual(OfficerState.Suspicious, officer.State);
        }

        [Test]
        public void RangeMultiplier_ShortensSight()
        {
            var officer = At(2.5f, 4.5f, 0f);
            Run(officer, new Vec2(5.5f, 4.5f), 1f, 0.5f);
            Assert.AreEqual(OfficerState.Calm, officer.State);
            Assert.AreEqual(0f, officer.Suspicion);
        }

        // ---- suspicious ----

        [Test]
        public void Suspicious_WalksToTheLastSeenPoint_AtInvestigateSpeed()
        {
            var officer = At(2.5f, 4.5f, 0f);
            var seen = new Vec2(5.7f, 4.4f);
            Glimpse(officer, seen);
            Vec2 from = officer.Pose.Position;
            Run(officer, Away, 1f, 0f);
            Assert.AreEqual(Config.officer.investigateSpeed, Vec2.Distance(from, officer.Pose.Position), 0.05f);
            Run(officer, Away, 2f, 0f);
            AssertAt(seen, officer.Pose.Position);
            Assert.AreEqual(OfficerState.Suspicious, officer.State);
        }

        [Test]
        public void Suspicious_LooksBothWaysThenGivesUp()
        {
            var officer = At(2.5f, 4.5f, 0f);
            var seen = new Vec2(4.5f, 4.5f);
            Glimpse(officer, seen);
            RunUntil(officer, Away, 0f, () => Vec2.Distance(officer.Pose.Position, seen) < 1e-4f);
            float min = 0f, max = 0f;
            float t = RunUntil(officer, Away, 0f, () =>
            {
                min = Math.Min(min, officer.Pose.Facing);
                max = Math.Max(max, officer.Pose.Facing);
                return officer.State == OfficerState.Returning;
            });
            Assert.AreEqual(Config.officer.searchSeconds, t, 3 * Dt);
            Assert.AreEqual(Config.officer.lookAroundDegrees, max, 1f);
            Assert.AreEqual(-Config.officer.lookAroundDegrees, min, 1f);
        }

        [Test]
        public void Suspicious_ANewSighting_RestartsTheSearch()
        {
            var officer = At(2.5f, 4.5f, 0f);
            Glimpse(officer, new Vec2(4.5f, 4.5f));
            Run(officer, Away, 3.5f, 0f);
            Assert.AreEqual(OfficerState.Suspicious, officer.State);
            Vec2 pos = officer.Pose.Position;
            Vec2 ahead = pos + Vec2.FromDegrees(officer.Pose.Facing) * 2f;
            officer.Tick(ahead, 1f, Dt);
            Assert.Greater(officer.Suspicion, 0f, "the glimpse was not seen");
            float t = Until(officer, OfficerState.Returning, Away, 0f);
            Assert.Greater(t, Config.officer.searchSeconds, "the search was not restarted");
            AssertAt(ahead, officer.Pose.Position, 0.05f);
        }

        [Test]
        public void Suspicious_SeenInFocus_ReactsSoonerThanWhenCalm()
        {
            var officer = At(6.5f, 4.5f, 0f);
            Until(officer, OfficerState.Suspicious, new Vec2(6.5f, 6f));
            float t = Until(officer, OfficerState.Alert, new Vec2(8.5f, 4.5f));
            Assert.AreEqual((1f - Config.suspicion.suspiciousAt) * Config.officer.reactionSeconds, t, Dt + Eps);
        }

        // On "?" he looks at the player at once, whatever way the path there leads, and only then walks.
        [Test]
        public void Suspicious_TurnsToTheSightingAtOnce_BeforeWalking()
        {
            var at = new Vec2(6.5f, 4.5f);
            foreach (float bearing in new[] { 31f, 45f, 60f, 80f, 90f, 95f, 99f })
            {
                foreach (float side in new[] { 1f, -1f })
                {
                    foreach (float distance in new[] { 0.8f, 1.5f, 2.9f })
                    {
                        string where = bearing * side + " degrees at " + distance;
                        var officer = At(at.X, at.Y, 0f);
                        Until(officer, OfficerState.Suspicious, at + Vec2.FromDegrees(bearing * side) * distance);
                        float left = bearing;
                        while (left > 0.05f)
                        {
                            officer.Tick(Away, 0f, Dt);
                            float now = Math.Abs(Angles.Delta(officer.Pose.Facing, bearing * side));
                            Assert.AreEqual(Math.Max(0f, left - Config.officer.turnSpeed * Dt), now, 0.05f, where);
                            AssertAt(at, officer.Pose.Position, Eps);
                            left = now;
                        }
                        Run(officer, Away, 0.3f, 0f);
                        Assert.Greater(Vec2.Distance(at, officer.Pose.Position), 0.1f, where + ": he never walked over");
                    }
                }
            }
        }

        [Test]
        public void Suspicious_AboutAnUnreachablePoint_StillTurnsToIt()
        {
            var islands = GridMap.Parse(new[] { "######", "#.##.#", "######" });
            var officer = new Officer(islands, new FixedPose(4.5f, 1.5f, 0f), Eyes, Config);
            officer.RaiseAlert(new Vec2(1.5f, 1.5f));
            Until(officer, OfficerState.Suspicious, Away, 0f);
            float t = RunUntil(officer, Away, 0f, () => Math.Abs(Angles.Delta(180f, officer.Pose.Facing)) < 0.1f);
            Assert.AreEqual(180f / Config.officer.turnSpeed, t, 2 * Dt);
        }

        [Test]
        public void UnreachableSighting_StillEndsCalm()
        {
            var islands = GridMap.Parse(new[] { "######", "#.#..#", "######" });
            var officer = new Officer(islands, new FixedPose(4.5f, 1.5f, 180f), Eyes, Config);
            officer.RaiseAlert(new Vec2(1.5f, 1.5f));
            Until(officer, OfficerState.Calm, new Vec2(1.5f, 1.5f), 0f);
            AssertAt(new Vec2(4.5f, 1.5f), officer.Pose.Position, Eps);
        }

        // ---- alert ----

        [Test]
        public void Alert_HoldsTheMeterFull()
        {
            var officer = At(2.5f, 4.5f, 0f);
            Until(officer, OfficerState.Alert, new Vec2(5.5f, 4.5f));
            for (int i = 0; i < 50; i++)
            {
                officer.Tick(Away, 0f, Dt);
                Assert.AreEqual(1f, officer.Suspicion);
                Assert.AreEqual(OfficerState.Alert, officer.State);
            }
        }

        [Test]
        public void Alert_LosesSightAfterTheTimeout_AndDropsToTheSuspiciousThreshold()
        {
            var officer = At(2.5f, 4.5f, 0f);
            Until(officer, OfficerState.Alert, new Vec2(5.5f, 4.5f));
            float t = Until(officer, OfficerState.Suspicious, Away, 0f);
            Assert.AreEqual(Config.officer.loseSightSeconds, t, 2 * Dt);
            Assert.AreEqual(Config.suspicion.suspiciousAt, officer.Suspicion, Eps);
        }

        [Test]
        public void Alert_SeeingThePlayerAgain_RestartsTheTimeout()
        {
            var officer = At(2.5f, 4.5f, 0f);
            var player = new Vec2(5.5f, 4.5f);
            Until(officer, OfficerState.Alert, player);
            Run(officer, player, 2f, 0f);
            AssertAt(player, officer.Pose.Position);
            officer.Tick(player + Vec2.FromDegrees(officer.Pose.Facing) * 3f, 1f, Dt);
            Run(officer, Away, 2f, 0f);
            Assert.AreEqual(OfficerState.Alert, officer.State);
            float t = Until(officer, OfficerState.Suspicious, Away, 0f);
            Assert.AreEqual(Config.officer.loseSightSeconds - 2f, t, 2 * Dt);
        }

        [Test]
        public void Alert_ChasesAtChaseSpeed()
        {
            var officer = At(2.5f, 4.5f, 0f);
            var player = new Vec2(5.9f, 4.5f);
            officer.RaiseAlert(player);
            float x = officer.Pose.Position.X;
            Run(officer, player, 0.5f, 0f);
            Assert.AreEqual(0.5f * Config.officer.chaseSpeed, officer.Pose.Position.X - x, 0.05f);
        }

        [Test]
        public void Alert_FollowsEachNewAlarm()
        {
            var officer = At(2.5f, 4.5f, 0f);
            var player = new Vec2(5.5f, 4.5f);
            for (int i = 0; i < 100; i++)
            {
                player += new Vec2(Config.move.runSpeed * Dt * 0.5f, 0f);
                officer.RaiseAlert(player);
                officer.Tick(Away, 0f, Dt);
            }
            Assert.Greater(officer.Pose.Position.X, 7.5f);
            Assert.AreEqual(OfficerState.Alert, officer.State);
        }

        [Test]
        public void Alert_LostPlayer_GoesToTheLastSeenPoint_AroundTheWall()
        {
            var officer = At(11.5f, 1.5f, 180f, Lanes);
            var heard = new Vec2(2.5f, 4.5f);
            officer.RaiseAlert(heard);
            RunUntil(officer, Away, 0f, () =>
            {
                Assert.IsFalse(Lanes.IsBlocked(Cell.Of(officer.Pose.Position)), "in a wall at " + officer.Pose.Position);
                return Vec2.Distance(officer.Pose.Position, heard) < 0.01f;
            });
        }

        [Test]
        public void RaiseAlert_AlertsACalmOfficer_AndRepeatsHarmlessly()
        {
            var officer = At(2.5f, 4.5f, 180f);
            for (int i = 0; i < 100; i++)
            {
                officer.RaiseAlert(new Vec2(10.5f, 4.5f));
                officer.Tick(Away, 0f, Dt);
                Assert.AreEqual(OfficerState.Alert, officer.State);
                Assert.AreEqual(1f, officer.Suspicion);
            }
            Assert.Greater(officer.Pose.Position.X, 5f);
        }

        [Test]
        public void RaiseAlert_RestartsTheTimeout()
        {
            var officer = At(2.5f, 4.5f, 0f);
            officer.RaiseAlert(new Vec2(6.5f, 4.5f));
            Run(officer, Away, 2f, 0f);
            officer.RaiseAlert(new Vec2(6.5f, 4.5f));
            Run(officer, Away, 2f, 0f);
            Assert.AreEqual(OfficerState.Alert, officer.State);
        }

        // ---- returning ----

        [Test]
        public void Returning_ResumesTheScheduleWhereItStopped()
        {
            var patrol = new PatrolSchedule(new[] { new Vec2(2.5f, 5.5f), new Vec2(11.5f, 5.5f) }, 1.5f, 0.5f, 180f, 0f);
            var officer = new Officer(Room, patrol, Eyes, Config);
            Run(officer, Away, 1f, 0f);
            Glimpse(officer, new Vec2(6.5f, 5.5f));
            float calmTime = 1f + 0.14f + Dt;
            Pose stopped = patrol.PoseAt(calmTime);
            Run(officer, Away, 2f, 0f);
            Assert.Greater(Vec2.Distance(stopped.Position, officer.Pose.Position), 1f);

            Until(officer, OfficerState.Calm, Away, 0f);
            AssertAt(stopped.Position, officer.Pose.Position, 0.05f);
            Assert.AreEqual(0f, Angles.Delta(stopped.Facing, officer.Pose.Facing), Eps);

            Run(officer, Away, 1f, 0f);
            AssertAt(patrol.PoseAt(calmTime + 1f).Position, officer.Pose.Position, 0.05f);
        }

        [Test]
        public void Returning_TurnsToItsFacingBeforeCalm()
        {
            var officer = At(2.5f, 4.5f, 0f);
            Glimpse(officer, new Vec2(5.5f, 4.5f));
            Until(officer, OfficerState.Returning, Away, 0f);
            RunUntil(officer, Away, 0f, () => Vec2.Distance(officer.Pose.Position, new Vec2(2.5f, 4.5f)) < 1e-4f);
            Assert.AreEqual(OfficerState.Returning, officer.State);
            float t = Until(officer, OfficerState.Calm, Away, 0f);
            Assert.AreEqual(180f / Config.officer.turnSpeed, t, 3 * Dt);
            Assert.AreEqual(0f, officer.Pose.Facing, Eps);
        }

        [Test]
        public void Returning_ASighting_TurnsSuspiciousAgain()
        {
            var officer = At(2.5f, 4.5f, 0f);
            Glimpse(officer, new Vec2(5.5f, 4.5f));
            Until(officer, OfficerState.Returning, Away, 0f);
            Run(officer, Away, 1f, 0f);
            Assert.AreEqual(OfficerState.Returning, officer.State);
            int ticks = 0;
            while (officer.State == OfficerState.Returning && ticks++ < 100)
                officer.Tick(officer.Pose.Position + Vec2.FromDegrees(officer.Pose.Facing + 60f) * 1.5f, 1f, Dt);
            Assert.AreEqual(OfficerState.Suspicious, officer.State);
        }

        [Test]
        public void SecondDisturbanceAtTheSamePlace_IsInvestigatedAgain()
        {
            var patrol = new PatrolSchedule(new[] { new Vec2(2.5f, 5.5f), new Vec2(6.5f, 5.5f) }, 1.5f, 0.5f, 180f, 0f);
            var officer = new Officer(Room, patrol, Eyes, Config);
            var spot = new Vec2(4.5f, 5.5f);
            for (int round = 0; round < 2; round++)
            {
                officer.RaiseAlert(spot);
                RunUntil(officer, Away, 0f, () => Vec2.Distance(officer.Pose.Position, spot) < 0.01f);
                Until(officer, OfficerState.Calm, Away, 0f);
                Run(officer, Away, 1.3f, 0f);
            }
        }

        [Test]
        public void AnAlarmWhereTheScheduleWasPaused_IsReachedAroundTheWall()
        {
            // The officer returns to its first cell, patrols into the other lane, then is called back to that same cell.
            var home = new Vec2(8.5f, 4.5f);
            var patrol = new PatrolSchedule(new[] { home, new Vec2(11.5f, 4.5f), new Vec2(11.5f, 1.5f), new Vec2(4.5f, 1.5f), new Vec2(11.5f, 1.5f), new Vec2(11.5f, 4.5f) }, 1.5f, 0.5f, 180f, 0f);
            var officer = new Officer(Lanes, patrol, Eyes, Config);
            officer.RaiseAlert(new Vec2(10.5f, 5.5f));
            Until(officer, OfficerState.Calm, Away, 0f);
            RunUntil(officer, Away, 0f, () => Vec2.Distance(officer.Pose.Position, new Vec2(6.5f, 1.5f)) < 0.05f);
            Assert.AreEqual(OfficerState.Calm, officer.State);
            officer.RaiseAlert(home);
            RunUntil(officer, Away, 0f, () =>
            {
                Assert.IsFalse(Lanes.IsBlocked(Cell.Of(officer.Pose.Position)), "in a wall at " + officer.Pose.Position);
                return Vec2.Distance(officer.Pose.Position, home) < 0.01f;
            });
        }

        // ---- contact and catching ----

        [Test]
        public void Contact_FromBehind_AlertsAtOnce_EvenWhenHidden()
        {
            var officer = At(5.5f, 4.5f, 0f);
            officer.Tick(new Vec2(4.95f, 4.5f), 0f, Dt);
            Assert.AreEqual(1f, officer.Suspicion);
            Assert.AreEqual(OfficerState.Alert, officer.State);
        }

        [Test]
        public void JustOutsideContact_FromBehind_IsNotNoticed()
        {
            var officer = At(5.5f, 4.5f, 0f);
            Run(officer, new Vec2(4.85f, 4.5f), 2f);
            Assert.AreEqual(OfficerState.Calm, officer.State);
        }

        [Test]
        public void Contact_DoesNotReachThroughAWall()
        {
            var thin = GridMap.Parse(new[] { "#####", "#...#", "##.##", "#...#", "#####" });
            // Diagonal neighbours around the wall corner at (2,2) are close, but the corner blocks the line.
            var officer = new Officer(thin, new FixedPose(1.7f, 1.95f, 180f), Eyes, Config);
            Run(officer, new Vec2(1.9f, 1.95f + 0.0f), 0.1f, 0f);
            Assert.AreEqual(OfficerState.Alert, officer.State, "clear line should have counted");
            officer = new Officer(thin, new FixedPose(1.8f, 1.9f, 180f), Eyes, Config);
            Run(officer, new Vec2(2.1f, 2.3f), 0.1f, 0f);
            Assert.AreEqual(OfficerState.Calm, officer.State);
        }

        [Test]
        public void Catches_OnlyWhenAlertCloseAndInLine()
        {
            var officer = At(5.5f, 4.5f, 0f);
            Assert.IsFalse(officer.Catches(new Vec2(5.9f, 4.5f)), "calm officers do not catch");
            officer.RaiseAlert(new Vec2(5.5f, 4.5f));
            Assert.IsTrue(officer.Catches(new Vec2(6.15f, 4.5f)));
            Assert.IsFalse(officer.Catches(new Vec2(6.25f, 4.5f)));

            officer = At(1.8f, 2.9f, 0f, Lanes);
            officer.RaiseAlert(new Vec2(1.8f, 2.9f));
            Assert.IsTrue(officer.Catches(new Vec2(1.8f, 2.4f)));
            var thin = GridMap.Parse(new[] { "#####", "#...#", "##.##", "#...#", "#####" });
            officer = At(1.8f, 1.9f, 0f, thin);
            officer.RaiseAlert(new Vec2(1.8f, 1.9f));
            Assert.IsFalse(officer.Catches(new Vec2(2.1f, 2.3f)), "caught around a corner");
        }

        [Test]
        public void AStationaryPlayerInTheCone_IsAlwaysShot()
        {
            for (float distance = 1.2f; distance < Config.officer.range; distance += 0.7f)
            {
                for (float angle = -28f; angle <= 28f; angle += 14f)
                {
                    var officer = At(2.5f, 4.5f, 0f);
                    Vec2 player = new Vec2(2.5f, 4.5f) + Vec2.FromDegrees(angle) * distance;
                    RunUntil(officer, player, 1f, () => officer.Fired, 10f);
                }
            }
        }

        [Test]
        public void AStationaryPlayerInThePeriphery_IsAlwaysShot()
        {
            for (float distance = 0.8f; distance < Config.officer.range; distance += 0.3f)
            {
                foreach (float angle in new[] { -95f, -60f, 60f, 95f })
                {
                    var officer = At(6.5f, 4.5f, 0f);
                    Vec2 player = new Vec2(6.5f, 4.5f) + Vec2.FromDegrees(angle) * distance;
                    RunUntil(officer, player, 1f, () => officer.Fired, 10f);
                }
            }
        }

        // ---- periphery ----

        [Test]
        public void Peripheral_FillsAtItsOwnFraction_ThenTheOfficerTurnsToLook()
        {
            var officer = At(6.5f, 4.5f, 0f);
            var beside = new Vec2(6.5f, 6f);
            float t = Until(officer, OfficerState.Suspicious, beside);
            Assert.AreEqual(Config.suspicion.suspiciousAt * Config.suspicion.fillSeconds / Config.officer.peripheralFill, t, Dt + Eps);
            Run(officer, beside, 0.5f);
            Assert.Less(Math.Abs(Angles.Delta(officer.Pose.Facing, 90f)), Config.officer.focusDegrees / 2f);
        }

        // The player circles with him, so he never gets to look straight at it.
        [Test]
        public void Peripheral_AloneNeverRaisesAnAlert()
        {
            var officer = At(6.5f, 4.5f, 0f);
            for (int i = 0; i < 1000; i++)
            {
                officer.Tick(officer.Pose.Position + Vec2.FromDegrees(officer.Pose.Facing + 60f) * 1f, 1f, Dt);
                Assert.LessOrEqual(officer.Suspicion, Config.suspicion.suspiciousAt);
                Assert.AreNotEqual(OfficerState.Alert, officer.State);
            }
            Assert.AreEqual(OfficerState.Suspicious, officer.State);
        }

        [Test]
        public void Peripheral_StopsAtItsRangeAndAngle()
        {
            // Low in the room so the point just past the range is open floor and not wall.
            var at = new Vec2(6.5f, 2.5f);
            var officer = At(at.X, at.Y, 0f);
            Run(officer, at + new Vec2(0f, Config.officer.range + 0.1f), 1f);
            Assert.AreEqual(0f, officer.Suspicion, "beyond the range");
            Run(officer, at + new Vec2(-1.5f, 0f), 1f);
            Assert.AreEqual(0f, officer.Suspicion, "behind him");
        }

        [Test]
        public void Alert_APeripheralSighting_RestartsTheTimeout()
        {
            var officer = At(6.5f, 4.5f, 0f);
            officer.RaiseAlert(new Vec2(6.5f, 4.5f));
            Run(officer, Away, 2f, 0f);
            officer.Tick(new Vec2(6.5f, 6f), 1f, Dt);
            Run(officer, Away, 2f, 0f);
            Assert.AreEqual(OfficerState.Alert, officer.State);
            float t = Until(officer, OfficerState.Suspicious, Away, 0f);
            Assert.AreEqual(Config.officer.loseSightSeconds - 2f, t, 2 * Dt);
            AssertAt(new Vec2(6.5f, 6f), officer.Pose.Position, 0.05f);
        }

        // ---- shooting ----

        [Test]
        public void Alert_StandsAndFires_AfterTheAimTime()
        {
            var officer = At(2.5f, 4.5f, 0f);
            var player = new Vec2(5.5f, 4.5f);
            Until(officer, OfficerState.Alert, player);
            Assert.IsTrue(officer.Aiming);
            Vec2 stand = officer.Pose.Position;
            float t = RunUntil(officer, player, 1f, () => officer.Fired);
            Assert.AreEqual(Config.officer.aimSeconds, t, 2 * Dt);
            AssertAt(stand, officer.Pose.Position, Eps);
        }

        [Test]
        public void Aiming_TurnsAfterThePlayer_AtTheAimTurnSpeed()
        {
            var officer = At(2.5f, 4.5f, 0f);
            Vec2 player = new Vec2(2.5f, 4.5f) + Vec2.FromDegrees(28f) * 2f;
            Until(officer, OfficerState.Alert, player);
            Run(officer, player, 0.4f);
            Assert.AreEqual(0.4f * Config.officer.aimTurnSpeed, officer.Pose.Facing, 0.1f);
        }

        [Test]
        public void LosingThePlayerWhileAiming_CancelsTheShot_AndTheNextAimStartsOver()
        {
            var officer = At(2.5f, 4.5f, 0f);
            var player = new Vec2(5.5f, 4.5f);
            Until(officer, OfficerState.Alert, player);
            Run(officer, player, Config.officer.aimSeconds - 0.1f);
            Assert.IsFalse(officer.Fired);

            officer.Tick(player, 0f, Dt);
            Assert.IsFalse(officer.Aiming);
            Assert.AreEqual(OfficerState.Alert, officer.State);
            Vec2 from = officer.Pose.Position;
            Run(officer, player, 0.2f, 0f);
            Assert.Greater(Vec2.Distance(from, officer.Pose.Position), 0.3f, "he should run on");

            float t = RunUntil(officer, player, 1f, () => officer.Fired);
            Assert.AreEqual(Config.officer.aimSeconds, t, Dt + Eps);
        }

        [Test]
        public void CoverAndDistanceAndTheSides_AreSafeFromTheGun()
        {
            var behind = new Vec2(4.5f, 4.5f);
            var officer = At(4.5f, 1.5f, 90f, Lanes);
            officer.RaiseAlert(new Vec2(4.5f, 1.5f));
            officer.Tick(behind, 1f, Dt);
            Assert.IsFalse(officer.Aiming, "through a wall");

            officer = At(2.5f, 4.5f, 0f);
            officer.RaiseAlert(new Vec2(2.5f, 4.5f));
            officer.Tick(new Vec2(5.5f, 4.5f), Config.visibility.sneak, Dt);
            Assert.IsFalse(officer.Aiming, "sneaking beyond the shortened range");
            officer.Tick(new Vec2(2.5f, 6.5f), 1f, Dt);
            Assert.IsFalse(officer.Aiming, "in the periphery");
            officer.Tick(new Vec2(4.5f, 4.5f), 0f, Dt);
            Assert.IsFalse(officer.Aiming, "hidden");
            officer.Tick(new Vec2(4.5f, 4.5f), 1f, Dt);
            Assert.IsTrue(officer.Aiming);
        }

        [Test]
        public void ARepeatedAlarm_DoesNotSpoilTheAim()
        {
            var officer = At(2.5f, 4.5f, 0f);
            var player = new Vec2(5.5f, 4.5f);
            float t = RunUntil(officer, player, 1f, () =>
            {
                officer.RaiseAlert(player);
                return officer.Fired;
            });
            Assert.AreEqual(Config.officer.aimSeconds, t, 2 * Dt);
        }

        [Test]
        public void AnAlarm_EndsAStandingPlayersRun_FromEveryBearing()
        {
            var at = new Vec2(6.5f, 4.5f);
            for (int bearing = -180; bearing < 180; bearing += 15)
            {
                var officer = At(at.X, at.Y, 0f);
                Vec2 player = at + Vec2.FromDegrees(bearing) * 2.5f;
                officer.RaiseAlert(player);
                RunUntil(officer, player, 1f, () => officer.Fired || officer.Catches(player), 5f);
            }
        }

        // ---- movement in every state ----

        [Test]
        public void NeverJumpsOrEntersAWall_WhateverThePlayerDoes()
        {
            var seenStates = new HashSet<OfficerState>();
            var patrol = new PatrolSchedule(new[] { new Vec2(3.5f, 1.5f), new Vec2(11.5f, 1.5f), new Vec2(11.5f, 5.5f) , new Vec2(11.5f, 1.5f) }, 1.5f, 0.5f, 180f, 0f);
            for (ulong seed = 0; seed < 30; seed++)
            {
                var rng = new Rng(seed);
                var officer = new Officer(Lanes, patrol, Eyes, Config);
                var player = new Vec2(8.5f, 2.5f);
                Vec2 velocity = Vec2.Zero;
                float multiplier = 1f;
                Pose last = officer.Pose;
                for (int i = 0; i < 3000; i++)
                {
                    if (i % 40 == 0)
                    {
                        velocity = Vec2.FromDegrees(rng.Range(0f, 360f)) * rng.Range(0f, Config.move.runSpeed);
                        multiplier = rng.Next(3) == 0 ? 0f : 1f;
                    }
                    player = MoveModel.Slide(Lanes, player, velocity * Dt, Config.move.radius);
                    officer.Tick(player, multiplier, Dt);
                    seenStates.Add(officer.State);
                    Pose now = officer.Pose;
                    Assert.LessOrEqual(Vec2.Distance(last.Position, now.Position), Config.officer.chaseSpeed * Dt + Eps, "jump in " + officer.State);
                    Assert.LessOrEqual(Math.Abs(Angles.Delta(last.Facing, now.Facing)), Config.officer.turnSpeed * Dt + 0.05f, "snap turn in " + officer.State);
                    Assert.IsFalse(Lanes.IsBlocked(Cell.Of(now.Position)), "in a wall at " + now.Position);
                    last = now;
                }
            }
            Assert.AreEqual(4, seenStates.Count, "the walk did not visit every state");
        }

        [Test]
        public void TurnsBeforeWalking()
        {
            var officer = At(5.5f, 4.5f, 180f);
            officer.RaiseAlert(new Vec2(9.5f, 4.5f));
            float t = RunUntil(officer, Away, 0f, () => officer.Pose.Position.X > 5.5f);
            Assert.AreEqual((180f - Config.officer.walkWithinDegrees) / Config.officer.turnSpeed, t, 2 * Dt);
        }

        [Test]
        public void Tick_DoesNotAllocate()
        {
            var officer = At(11.5f, 1.5f, 180f, Lanes);
            var states = new bool[4];
            long bytes = Allocations.During(() =>
            {
                for (int i = 0; i < 4000; i++)
                {
                    // One loud second every 20: the officer then chases, searches, returns and calms down.
                    bool loud = i % 1000 < 50;
                    officer.Tick(loud ? new Vec2(9.5f - i % 1000 * 0.05f, 1.5f) : Away, loud ? 1f : 0f, Dt);
                    states[(int)officer.State] = true;
                }
            });
            Assert.IsTrue(states[0] && states[1] && states[2] && states[3], "the run did not visit every state");
            Assert.AreEqual(0L, bytes);
        }
    }
}
