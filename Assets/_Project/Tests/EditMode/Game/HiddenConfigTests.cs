using System;
using System.Collections.Generic;
using System.Reflection;
using Hidden.Core;
using Hidden.Editor;
using Hidden.Game;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Hidden.Tests.Game
{
    public class HiddenConfigTests
    {
        // Zero is the rule here: standing still in shadow is invisible.
        static readonly string[] AllowedZeros = { "shadowStill" };

        static HiddenConfig Load()
        {
            var config = AssetDatabase.LoadAssetAtPath<HiddenConfig>(ConfigBuilder.ConfigPath);
            Assert.IsNotNull(config, "No config asset at " + ConfigBuilder.ConfigPath + "; run tools/bootstrap.sh setup.");
            return config;
        }

        [Test]
        public void Asset_EqualsTheDefaults()
        {
            HiddenConfig asset = Load();

            Assert.AreEqual(JsonUtility.ToJson(new StealthConfig()), JsonUtility.ToJson(asset.stealth), "stealth tunables differ from the defaults");
            Assert.AreEqual(JsonUtility.ToJson(new ViewConfig()), JsonUtility.ToJson(asset.view), "view tunables differ from the defaults");
            Assert.AreEqual(JsonUtility.ToJson(new PrisonConfig()), JsonUtility.ToJson(asset.prison), "prison tunables differ from the defaults");
        }

        [Test]
        public void EveryNumber_IsPositive_ExceptTheAllowedZeros()
        {
            HiddenConfig asset = Load();
            var bad = new List<string>();

            Walk(asset.stealth, "stealth", bad);
            Walk(asset.view, "view", bad);
            Walk(asset.prison, "prison", bad);

            CollectionAssert.IsEmpty(bad, "numbers that are zero or negative");
        }

        [Test]
        public void ConeNeedsAtLeastTwoRays()
        {
            Assert.GreaterOrEqual(Load().view.raysPerCone, 2);
        }

        [Test]
        public void ThresholdsAreOrdered()
        {
            SuspicionConfig s = Load().stealth.suspicion;
            Assert.Less(s.suspiciousAt, s.alertAt);

            MoveConfig m = Load().stealth.move;
            Assert.Less(m.deadZone, m.walkFrom);
            Assert.Less(m.walkFrom, m.runFrom);
            Assert.Less(m.sneakSpeed, m.walkSpeed);
            Assert.Less(m.walkSpeed, m.runSpeed);
        }

        static void Walk(object target, string path, List<string> bad)
        {
            foreach (FieldInfo field in target.GetType().GetFields(BindingFlags.Public | BindingFlags.Instance))
            {
                object value = field.GetValue(target);
                string name = path + "." + field.Name;
                if (value is float f)
                {
                    if (f < 0f || (f == 0f && Array.IndexOf(AllowedZeros, field.Name) < 0)) bad.Add(name + " = " + f);
                }
                else if (value is int i)
                {
                    if (i <= 0) bad.Add(name + " = " + i);
                }
                else if (value is Array)
                {
                    // The map is rows of text, and a list of numbers has none here.
                }
                else if (value != null && field.FieldType.IsDefined(typeof(SerializableAttribute), false))
                {
                    Walk(value, name, bad);
                }
            }
        }
    }
}
