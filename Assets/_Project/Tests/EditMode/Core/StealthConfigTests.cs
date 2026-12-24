using System;
using System.Collections.Generic;
using System.Reflection;
using Hidden.Core;
using NUnit.Framework;

namespace Hidden.Tests.Core
{
    public class StealthConfigTests
    {
        static readonly StealthConfig Config = new StealthConfig();

        [Test]
        public void EveryGroupExists()
        {
            Assert.NotNull(Config.move);
            Assert.NotNull(Config.visibility);
            Assert.NotNull(Config.suspicion);
            Assert.NotNull(Config.officer);
            Assert.NotNull(Config.dog);
            Assert.NotNull(Config.camera);
            Assert.NotNull(Config.generation);
            Assert.NotNull(Config.solver);
            Assert.NotNull(Config.stick);
            Assert.NotNull(Config.lives);
        }

        [Test]
        public void Move_MatchesThePlan()
        {
            var c = Config.move;
            Assert.AreEqual(0.12f, c.deadZone);
            Assert.AreEqual(0.32f, c.walkFrom);
            Assert.AreEqual(0.65f, c.runFrom);
            Assert.AreEqual(1.2f, c.sneakSpeed);
            Assert.AreEqual(2.2f, c.walkSpeed);
            Assert.AreEqual(3.6f, c.runSpeed);
            Assert.AreEqual(0.3f, c.radius);
            Assert.AreEqual(0.05f, c.maxTick);
        }

        [Test]
        public void Visibility_MatchesThePlan()
        {
            var c = Config.visibility;
            Assert.AreEqual(0.8f, c.sneak);
            Assert.AreEqual(1f, c.walk);
            Assert.AreEqual(1f, c.run);
            Assert.AreEqual(0.5f, c.shadowMoving);
            Assert.AreEqual(0f, c.shadowStill);
        }

        [Test]
        public void Suspicion_MatchesThePlan()
        {
            var c = Config.suspicion;
            Assert.AreEqual(0.8f, c.fillSeconds);
            Assert.AreEqual(1.5f, c.drainSeconds);
            Assert.AreEqual(0.4f, c.suspiciousAt);
            Assert.AreEqual(1f, c.alertAt);
        }

        [Test]
        public void Officer_MatchesThePlan()
        {
            var c = Config.officer;
            Assert.AreEqual(60f, c.focusDegrees);
            Assert.AreEqual(3.5f, c.range);
            Assert.AreEqual(200f, c.peripheralDegrees);
            Assert.AreEqual(0.5f, c.peripheralFill);
            Assert.AreEqual(0.25f, c.reactionSeconds);
            Assert.AreEqual(0.8f, c.aimSeconds);
            Assert.AreEqual(45f, c.aimTurnSpeed);
            Assert.AreEqual(1.5f, c.patrolSpeed);
            Assert.AreEqual(1.8f, c.investigateSpeed);
            Assert.AreEqual(3f, c.chaseSpeed);
            Assert.AreEqual(180f, c.turnSpeed);
            Assert.AreEqual(45f, c.walkWithinDegrees);
            Assert.AreEqual(3f, c.searchSeconds);
            Assert.AreEqual(3f, c.loseSightSeconds);
            Assert.AreEqual(0.6f, c.contactDistance);
            Assert.AreEqual(0.7f, c.catchDistance);
            Assert.AreEqual(60f, c.lookAroundDegrees);
        }

        [Test]
        public void Camera_MatchesThePlan()
        {
            var c = Config.camera;
            Assert.AreEqual(55f, c.coneDegrees);
            Assert.AreEqual(4.5f, c.range);
            Assert.AreEqual(50f, c.sweepDegrees);
            Assert.AreEqual(6f, c.periodMin);
            Assert.AreEqual(9f, c.periodMax);
            Assert.AreEqual(8f, c.alarmRadius);
        }

        [Test]
        public void Generation_MatchesThePlan()
        {
            var c = Config.generation;
            Assert.AreEqual(0.1f, c.speedJitter);
            Assert.AreEqual(0.4f, c.cornerWaitMin);
            Assert.AreEqual(1f, c.cornerWaitMax);
            Assert.AreEqual(3f, c.enemySpacing);
            Assert.AreEqual(5f, c.startDistance);
            Assert.AreEqual(3f, c.unseenStartSeconds);
            Assert.AreEqual(50, c.maxAttempts);
        }

        [Test]
        public void Solver_MatchesThePlan()
        {
            var c = Config.solver;
            Assert.AreEqual(60f, c.horizonSeconds);
            Assert.AreEqual(4, c.samplesPerCell);
            Assert.AreEqual(0.25f, c.rangePad);
            Assert.AreEqual(3f, c.anglePadDegrees);
            Assert.AreEqual(0.25f, c.contactPad);
        }

        [Test]
        public void Stick_MatchesThePlan()
        {
            Assert.AreEqual(0.18f, Config.stick.radiusScreenWidth);
            Assert.AreEqual(0.5f, Config.stick.thumbZoneFraction);
        }

        [Test]
        public void Lives_MatchesThePlan()
        {
            var c = Config.lives;
            Assert.AreEqual(3, c.count);
            Assert.AreEqual(1.2f, c.shockStunSeconds);
            Assert.AreEqual(0.8f, c.caughtPauseSeconds);
            Assert.IsTrue(c.touchCostsLife);
        }

        [Test]
        public void EveryNumber_IsPositive_ExceptHiddenInShadow()
        {
            var seen = 0;
            foreach (var group in typeof(StealthConfig).GetFields(BindingFlags.Public | BindingFlags.Instance))
            {
                object g = group.GetValue(Config);
                foreach (var f in g.GetType().GetFields(BindingFlags.Public | BindingFlags.Instance))
                {
                    if (f.FieldType != typeof(float) && f.FieldType != typeof(int)) continue;
                    seen++;
                    double v = Convert.ToDouble(f.GetValue(g));
                    if (f.Name == "shadowStill") Assert.AreEqual(0.0, v, group.Name + "." + f.Name);
                    else Assert.Greater(v, 0.0, group.Name + "." + f.Name);
                }
            }
            Assert.Greater(seen, 40);
        }

        [Test]
        public void Dog_MatchesThePlan()
        {
            var c = Config.dog;
            Assert.AreEqual(60f, c.focusDegrees);
            Assert.AreEqual(2.5f, c.range);
            Assert.AreEqual(240f, c.peripheralDegrees);
            Assert.AreEqual(0.75f, c.peripheralFill);
        }

        [Test]
        public void Periphery_IsWiderAndDullerThanTheFocus_AndReachesAsFar()
        {
            foreach (ViewField view in new[] { Config.officer.View(), Config.dog.View() })
            {
                Assert.Greater(view.Peripheral.HalfAngle, view.Focus.HalfAngle);
                Assert.Less(view.Peripheral.HalfAngle, 180f);
                Assert.AreEqual(view.Focus.Range, view.Peripheral.Range);
                Assert.Less(view.PeripheralFill, 1f);
            }
        }

        [Test]
        public void ADog_SeesLessFar_ButWiderAndSooner_ThanAnOfficer()
        {
            Assert.Less(Config.dog.range, Config.officer.range);
            Assert.Greater(Config.dog.peripheralDegrees, Config.officer.peripheralDegrees);
            Assert.Greater(Config.dog.peripheralFill, Config.officer.peripheralFill);
        }

        [Test]
        public void ACamera_HasNoPeriphery()
        {
            Assert.IsFalse(Config.camera.View().HasPeripheral);
        }

        [Test]
        public void AnOfficerAtTheStartDistance_CannotSeeTheStart()
        {
            Assert.Greater(Config.generation.startDistance, Config.officer.range + Config.solver.rangePad);
        }

        [Test]
        public void Orderings_AreSane()
        {
            Assert.Less(Config.move.deadZone, Config.move.walkFrom);
            Assert.Less(Config.move.walkFrom, Config.move.runFrom);
            Assert.Less(Config.move.runFrom, 1f + 1e-6f);
            Assert.Less(Config.move.sneakSpeed, Config.move.walkSpeed);
            Assert.Less(Config.move.walkSpeed, Config.move.runSpeed);
            Assert.Less(Config.suspicion.suspiciousAt, Config.suspicion.alertAt);
            Assert.Less(Config.generation.cornerWaitMin, Config.generation.cornerWaitMax);
            Assert.Less(Config.camera.periodMin, Config.camera.periodMax);
            Assert.Less(Config.officer.contactDistance, Config.officer.catchDistance);
            Assert.Less(Config.officer.patrolSpeed, Config.officer.chaseSpeed);
            Assert.Less(Config.officer.aimTurnSpeed, Config.officer.turnSpeed);
        }

        [Test]
        public void EveryTunable_IsAPublicField_SoItSerializes()
        {
            var types = new List<Type>
            {
                typeof(MoveConfig), typeof(VisibilityConfig), typeof(SuspicionConfig), typeof(OfficerConfig), typeof(DogConfig),
                typeof(CameraConfig), typeof(GenerationConfig), typeof(SolverConfig), typeof(StickConfig), typeof(LivesConfig), typeof(StealthConfig),
            };
            foreach (var t in types)
            {
                Assert.IsTrue(t.IsDefined(typeof(SerializableAttribute), false), t.Name);
                Assert.AreEqual(0, t.GetProperties().Length, t.Name + " has properties");
            }
        }
    }
}
