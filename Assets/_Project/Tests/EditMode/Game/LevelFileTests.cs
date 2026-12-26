using System.IO;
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

        // A prisoner's thing needs a second place besides the envelope's.
        [Test]
        public void EveryLevel_HasTwoPlacesToHideThings()
        {
            string folder = Path.GetDirectoryName(LevelBuilder.Level01Path);
            string[] files = Directory.GetFiles(folder, "*.json");
            Assert.IsNotEmpty(files);
            foreach (string file in files)
            {
                var def = JsonUtility.FromJson<LevelDef>(File.ReadAllText(file));
                Cell[] spots = EnvelopeSpots.In(GridMap.Parse(def.map), new StealthConfig().generation.envelopeStartSteps);
                Assert.GreaterOrEqual(spots.Length, 2, def.id);
            }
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
