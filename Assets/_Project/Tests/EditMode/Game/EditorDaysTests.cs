using Hidden.Game;
using NUnit.Framework;
using UnityEngine;

namespace Hidden.Tests.Game
{
    // The editor's stand-in for the trusted day: the menu can hide it and move it while play mode runs.
    public class EditorDaysTests
    {
        bool hadDay, hadOffline;
        int day, offline;

        [SetUp]
        public void Save()
        {
            hadDay = PlayerPrefs.HasKey(EditorDays.Key);
            day = PlayerPrefs.GetInt(EditorDays.Key);
            hadOffline = PlayerPrefs.HasKey(EditorDays.OfflineKey);
            offline = PlayerPrefs.GetInt(EditorDays.OfflineKey);
            PlayerPrefs.DeleteKey(EditorDays.Key);
            PlayerPrefs.DeleteKey(EditorDays.OfflineKey);
        }

        [TearDown]
        public void Restore()
        {
            if (hadDay) PlayerPrefs.SetInt(EditorDays.Key, day);
            else PlayerPrefs.DeleteKey(EditorDays.Key);
            if (hadOffline) PlayerPrefs.SetInt(EditorDays.OfflineKey, offline);
            else PlayerPrefs.DeleteKey(EditorDays.OfflineKey);
        }

        [Test]
        public void NoInternet_HidesTheDay_AndComingBackShowsIt()
        {
            EditorDays days = new EditorDays();
            Assert.AreEqual(1, days.Today);

            EditorDays.Offline = true;
            Assert.IsNull(days.Today);

            EditorDays.Offline = false;
            Assert.AreEqual(1, days.Today);
        }

        [Test]
        public void NextDay_IsSeenByARunningSource()
        {
            EditorDays days = new EditorDays();
            Assert.AreEqual(1, days.Today);

            EditorDays.Next();

            Assert.AreEqual(2, days.Today);
        }
    }
}
