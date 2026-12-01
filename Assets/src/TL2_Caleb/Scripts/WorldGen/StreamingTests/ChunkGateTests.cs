using System.Collections;
using EscapeThe90s.WorldGen.Demo;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace EscapeThe90s.WorldGen.Tests
{
    public sealed class ChunkGateTests
    {
        [UnityTest]
        public IEnumerator OnlyPlayerContactOpensBoundaryAndRestoreRearmsSwitch()
        {
            var scene = SceneManager.CreateScene("Checkpoint physics",
                new CreateSceneParameters(LocalPhysicsMode.Physics2D));
            var root = new GameObject("Checkpoint test");
            SceneManager.MoveGameObjectToScene(root, scene);
            var settings = ScriptableObject.CreateInstance<WorldGenSettings>();
            try
            {
                var player = CreateBody(root.transform, "Player");
                var stranger = CreateBody(root.transform, "Other");
                var world = root.AddComponent<CoordinateWorldStreamer>();
                world.enabled = false;
                var gate = root.AddComponent<ChunkGate>();
                gate.Initialize(world, player, settings);
                var source = root.GetComponentInChildren<ObjectiveSource>();
                var barrier = root.transform.Find("Chunk boundary").GetComponent<BoxCollider2D>();
                var physics = scene.GetPhysicsScene2D();

                stranger.position = source.transform.position;
                Physics2D.SyncTransforms();
                physics.Simulate(0.02f);
                Assert.That(gate.IsOpen, Is.False);
                Assert.That(barrier.gameObject.activeInHierarchy, Is.True);

                player.position = source.transform.position;
                Physics2D.SyncTransforms();
                physics.Simulate(0.02f);
                Assert.That(gate.IsOpen, Is.True);
                Assert.That(barrier.gameObject.activeInHierarchy, Is.False);

                gate.SetOpen(false);
                Assert.That(source.gameObject.activeSelf, Is.True);
                Assert.That(barrier.gameObject.activeSelf, Is.True);
                gate.SetOpen(true);
                Assert.That(source.gameObject.activeSelf, Is.False);
                Assert.That(barrier.gameObject.activeSelf, Is.False);
            }
            finally
            {
                Object.DestroyImmediate(root);
                Object.DestroyImmediate(settings);
            }
            yield return SceneManager.UnloadSceneAsync(scene);
        }

        private static Rigidbody2D CreateBody(Transform parent, string name)
        {
            var bodyObject = new GameObject(name);
            bodyObject.transform.SetParent(parent, false);
            bodyObject.AddComponent<BoxCollider2D>();
            var body = bodyObject.AddComponent<Rigidbody2D>();
            body.gravityScale = 0f;
            return body;
        }
    }
}
