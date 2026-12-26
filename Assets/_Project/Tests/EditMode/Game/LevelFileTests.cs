using System.IO;
using Hidden.Core;
using Hidden.Editor;
using Hidden.Game;
using Hidden.Tests.Core;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Hidden.Tests.Game
{
    public class LevelFileTests
    {
        static readonly LevelDef[] Designed = { LevelOne.Def(), LaterLevels.Two(), LaterLevels.Three(), LaterLevels.Four() };

        static LevelDef Load(int index)
        {
            string path = LevelBuilder.PathOf(Designed[index]);
            var asset = AssetDatabase.LoadAssetAtPath<TextAsset>(path);
            Assert.IsNotNull(asset, "No level at " + path + "; run tools/bootstrap.sh setup.");
            return JsonUtility.FromJson<LevelDef>(asset.text);
        }

        [Test]
        public void EveryDesignedLevel_IsBuilt_InOrder()
        {
            CollectionAssert.AreEqual(System.Array.ConvertAll(Designed, d => d.id), System.Array.ConvertAll(LevelBuilder.All(), d => d.id));
        }

        // The solver and generator tests run on the test copies; the shipped files must be those same levels.
        [TestCase(0)]
        [TestCase(1)]
        [TestCase(2)]
        [TestCase(3)]
        public void AShippedLevel_IsTheOneTheCoreTestsMeasure(int index)
        {
            LevelDef shipped = Load(index);
            CollectionAssert.IsEmpty(shipped.Validate());
            Assert.AreEqual(JsonUtility.ToJson(Designed[index]), JsonUtility.ToJson(shipped));
        }

        // The Core proof runs on its own copy of the item numbers; these are the ones in the shop.
        [Test]
        public void EveryLevel_GeneratesWithTheShippedEconomy()
        {
            var economy = JsonUtility.FromJson<EconomyDef>(AssetDatabase.LoadAssetAtPath<TextAsset>(SceneBuilder.EconomyPath).text);
            var config = AssetDatabase.LoadAssetAtPath<HiddenConfig>(ConfigBuilder.ConfigPath).stealth;
            for (int i = 0; i < Designed.Length; i++)
            {
                var generator = new LevelGenerator(Load(i), config, economy);
                Assert.IsTrue(generator.TryGenerate(Designed[i].fallbackSeed, out _), Designed[i].id + " fallback");
                for (ulong seed = 0; seed < 50; seed++) Assert.IsTrue(generator.TryGenerate(seed, out _), Designed[i].id + " seed " + seed);
            }
            EconomyDef measured = FourProof.Economy();
            Assert.AreEqual(measured.bottle.hearCells, economy.bottle.hearCells);
            Assert.AreEqual(measured.bottle.throwCells, economy.bottle.throwCells);
            Assert.AreEqual(measured.bottle.cellsPerSecond, economy.bottle.cellsPerSecond);
            Assert.AreEqual(measured.bottle.minSeconds, economy.bottle.minSeconds);
            Assert.AreEqual(measured.jammer.seconds, economy.jammer.seconds);
            Assert.AreEqual(Designed[3].needs.Length, economy.kindsPerLevel, "a free place on level 4 would let a gun come along");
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
    }
}
