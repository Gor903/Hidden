using Hidden.Core;
using Hidden.Game;
using NUnit.Framework;
using UnityEngine;

namespace Hidden.Tests.Game
{
    // The editor's fake store acts out what the menu chose, also while play mode runs.
    public class EditorStoreTests
    {
        bool hadAnswer;
        int answer;

        [SetUp]
        public void Save()
        {
            hadAnswer = PlayerPrefs.HasKey(EditorStore.AnswerKey);
            answer = PlayerPrefs.GetInt(EditorStore.AnswerKey);
            PlayerPrefs.DeleteKey(EditorStore.AnswerKey);
        }

        [TearDown]
        public void Restore()
        {
            if (hadAnswer) PlayerPrefs.SetInt(EditorStore.AnswerKey, answer);
            else PlayerPrefs.DeleteKey(EditorStore.AnswerKey);
        }

        [Test]
        public void TheAnswer_IsPays_UntilTheMenuChangesIt_AndStays()
        {
            Assert.AreEqual(StoreAnswer.Pays, EditorStore.Answer);

            EditorStore.Answer = StoreAnswer.Waits;

            Assert.AreEqual(StoreAnswer.Waits, EditorStore.Answer);
        }

        [Test]
        public void AnUnknownSavedAnswer_ReadsAsPays()
        {
            PlayerPrefs.SetInt(EditorStore.AnswerKey, 99);

            Assert.AreEqual(StoreAnswer.Pays, EditorStore.Answer);
        }

        [Test]
        public void ThePrefsKeys_AreTheOnesTheMenuResets()
        {
            Assert.AreEqual("editor_store", EditorStore.Key);
            Assert.AreEqual("editor_store_answer", EditorStore.AnswerKey);
        }
    }
}
