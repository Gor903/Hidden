using Hidden.Core;
using Hidden.Game;
using NUnit.Framework;

namespace Hidden.Tests.Game
{
    public class ClipPickerTests
    {
        static readonly AnimConfig Config = new AnimConfig();
        const float Moving = 2f;

        static FigureClip Officer(OfficerState state, float speed = 0f, float turn = 0f, float alertSeconds = 5f,
            Outcome outcome = Outcome.Playing, bool catching = false, bool aiming = false) =>
            ClipPicker.Officer(outcome, state, catching, aiming, speed, turn, alertSeconds, Config);

        [Test]
        public void AFrozenGuard_IsShocked_WhateverElseIsGoingOn()
        {
            Assert.AreEqual(FigureClip.Shocked, Officer(OfficerState.Frozen));
            Assert.AreEqual(FigureClip.Shocked, Officer(OfficerState.Frozen, outcome: Outcome.Caught));
        }

        [Test]
        public void Officer_StartsChase_StartlesThenRuns()
        {
            Assert.AreEqual(FigureClip.Startle, Officer(OfficerState.Alert, Moving, alertSeconds: 0.1f));
            Assert.AreEqual(FigureClip.Startle, Officer(OfficerState.Alert, 0f, alertSeconds: 0f));
            Assert.AreEqual(FigureClip.Run, Officer(OfficerState.Alert, Moving, alertSeconds: Config.startleSeconds + 0.01f));
        }

        [Test]
        public void Officer_PatrolsSearchesAndTurns()
        {
            Assert.AreEqual(FigureClip.Walk, Officer(OfficerState.Calm, Moving));
            Assert.AreEqual(FigureClip.Walk, Officer(OfficerState.Suspicious, Moving));
            Assert.AreEqual(FigureClip.Walk, Officer(OfficerState.Returning, Moving));
            Assert.AreEqual(FigureClip.Idle, Officer(OfficerState.Calm));
            Assert.AreEqual(FigureClip.Turn, Officer(OfficerState.Calm, 0f, Config.turningDegreesPerSecond + 1f));
            Assert.AreEqual(FigureClip.Look, Officer(OfficerState.Suspicious));
            Assert.AreEqual(FigureClip.Look, Officer(OfficerState.Suspicious, 0f, Config.turningDegreesPerSecond + 1f));
            Assert.AreEqual(FigureClip.Look, Officer(OfficerState.Alert));
        }

        [Test]
        public void Officer_AfterTheOutcome_StandsUnlessCatching()
        {
            Assert.AreEqual(FigureClip.Idle, Officer(OfficerState.Alert, Moving, outcome: Outcome.Won));
            Assert.AreEqual(FigureClip.Idle, Officer(OfficerState.Alert, Moving, outcome: Outcome.Caught));
            Assert.AreEqual(FigureClip.Catch, Officer(OfficerState.Alert, 0f, outcome: Outcome.Caught, catching: true));
            Assert.AreEqual(FigureClip.Catch, Officer(OfficerState.Alert, Moving, catching: true));
        }

        [Test]
        public void Officer_Aiming_BeatsTheStartle_AndHoldsThroughTheShot()
        {
            Assert.AreEqual(FigureClip.Aim, Officer(OfficerState.Alert, alertSeconds: 0f, aiming: true));
            Assert.AreEqual(FigureClip.Aim, Officer(OfficerState.Alert, outcome: Outcome.Shot, aiming: true));
            Assert.AreEqual(FigureClip.Idle, Officer(OfficerState.Alert, outcome: Outcome.Shot));
            Assert.AreEqual(FigureClip.Idle, Officer(OfficerState.Alert, outcome: Outcome.Won, aiming: true));
            Assert.AreEqual(FigureClip.Catch, Officer(OfficerState.Alert, outcome: Outcome.Caught, catching: true, aiming: true));
        }

        [Test]
        public void AShockedPlayer_Convulses_AndAShotOneFalls()
        {
            Assert.AreEqual(FigureClip.Shocked, ClipPicker.Player(Outcome.Shot, Weapon.Taser, Stance.Run, true, Moving, Config));
            Assert.AreEqual(FigureClip.Down, ClipPicker.Player(Outcome.Shot, Weapon.Gun, Stance.Run, true, Moving, Config));
            Assert.AreEqual(FigureClip.Caught, ClipPicker.Player(Outcome.Caught, Weapon.Taser, Stance.Run, true, Moving, Config));
        }

        [Test]
        public void Player_PicksTheStanceClip()
        {
            Assert.AreEqual(FigureClip.Sneak, ClipPicker.Player(Outcome.Playing, Weapon.Gun, Stance.Sneak, false, Moving, Config));
            Assert.AreEqual(FigureClip.Walk, ClipPicker.Player(Outcome.Playing, Weapon.Gun, Stance.Walk, false, Moving, Config));
            Assert.AreEqual(FigureClip.Run, ClipPicker.Player(Outcome.Playing, Weapon.Gun, Stance.Run, false, Moving, Config));
            Assert.AreEqual(FigureClip.Idle, ClipPicker.Player(Outcome.Playing, Weapon.Gun, Stance.Still, false, Moving, Config));
        }

        [Test]
        public void Player_PushingAWall_Idles()
        {
            Assert.AreEqual(FigureClip.Idle, ClipPicker.Player(Outcome.Playing, Weapon.Gun, Stance.Run, false, 0f, Config));
            Assert.AreEqual(FigureClip.Idle, ClipPicker.Player(Outcome.Playing, Weapon.Gun, Stance.Walk, false, Config.movingSpeed * 0.5f, Config));
        }

        [Test]
        public void Hidden_BeatsStance()
        {
            Assert.AreEqual(FigureClip.Hide, ClipPicker.Player(Outcome.Playing, Weapon.Gun, Stance.Still, true, 0f, Config));
            Assert.AreEqual(FigureClip.Hide, ClipPicker.Player(Outcome.Playing, Weapon.Gun, Stance.Sneak, true, Moving, Config));
        }

        [Test]
        public void Outcome_BeatsHidden()
        {
            Assert.AreEqual(FigureClip.Escaped, ClipPicker.Player(Outcome.Won, Weapon.Gun, Stance.Walk, true, Moving, Config));
            Assert.AreEqual(FigureClip.Caught, ClipPicker.Player(Outcome.Caught, Weapon.Gun, Stance.Run, true, Moving, Config));
            Assert.AreEqual(FigureClip.Down, ClipPicker.Player(Outcome.Shot, Weapon.Gun, Stance.Run, true, Moving, Config));
        }

        [Test]
        public void AHeldGuard_PutsHisHandsUp_AndADownOneLies()
        {
            foreach (Outcome outcome in new[] { Outcome.Playing, Outcome.Caught, Outcome.Won })
            {
                Assert.AreEqual(FigureClip.HandsUp, Officer(OfficerState.Held, outcome: outcome));
                Assert.AreEqual(FigureClip.Fallen, Officer(OfficerState.Down, outcome: outcome));
            }
        }
    }
}
