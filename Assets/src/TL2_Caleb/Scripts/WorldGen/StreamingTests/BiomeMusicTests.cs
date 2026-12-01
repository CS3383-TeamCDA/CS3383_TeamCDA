#if UNITY_EDITOR
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace EscapeThe90s.WorldGen.Tests
{
    public sealed class BiomeMusicTests
    {
        [TestCase("Default")]
        [TestCase("WorldGenSettings")]
        public void PlayableSettingsRotateImportedTracksByBiomeAndTime(string settingsName)
        {
            var settings = AssetDatabase.LoadAssetAtPath<WorldGenSettings>(
                "Assets/src/TL2_Caleb/" + settingsName + ".asset");
            Assert.That(settings, Is.Not.Null);
            BiomeMusic music = settings.Music;
            Assert.That(music, Is.Not.Null);

            var distinct = new System.Collections.Generic.HashSet<AudioClip>();
            for (int biome = 0; biome < 5; biome++)
            {
                AudioClip opening = music.Select(biome, 0);
                Assert.That(opening, Is.Not.Null);
                Assert.That(opening.length, Is.GreaterThan(0f));
                Assert.That(distinct.Add(opening), Is.True);
                Assert.That(music.Select(biome, 34.9), Is.SameAs(opening));
                Assert.That(music.Select(biome, 35), Is.SameAs(music.Select(biome + 1, 0)));
            }
        }
    }
}
#endif
