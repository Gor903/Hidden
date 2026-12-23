using Hidden.Core;
using Hidden.Editor;
using Hidden.Tests.Core;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Hidden.Tests.Game
{
    public class LevelFileTests
    {
        static LevelDef Load()
        {
            var asset = AssetDatabase.LoadAssetAtPath<TextAsset>(LevelBuilder.Level01Path);
            Assert.IsNotNull(asset, "No level at " + LevelBuilder.Level01Path + "; run tools/bootstrap.sh setup.");
            return JsonUtility.FromJson<LevelDef>(asset.text);
        }

        [Test]
        public void Level01_ParsesAndValidates()
        {
            CollectionAssert.IsEmpty(Load().Validate());
        }

        // The solver and generator tests run on LevelOne; the shipped file must be that same level.
        [Test]
        public void Level01_IsTheLevelTheCoreTestsMeasure()
        {
            Assert.AreEqual(JsonUtility.ToJson(LevelOne.Def()), JsonUtility.ToJson(Load()));
        }

        [Test]
        public void Level01_FallbackSeedGeneratesALevel()
        {
            LevelDef def = Load();

            Assert.IsTrue(new LevelGenerator(def, new StealthConfig()).TryGenerate(def.fallbackSeed, out GeneratedLevel level));
            Assert.IsTrue(level.Solution.Solvable);
        }
    }
}
