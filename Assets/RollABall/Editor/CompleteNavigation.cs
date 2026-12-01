using System;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;
using Unity.AI.Navigation;
using Object = UnityEngine.Object;

namespace RollABall.Editor
{
    public static class CompleteNavigation
    {
        public static void ApplyAndBuild()
        {
            // Edit the saved scene in place. Never regenerate the user's character.
            var scene = EditorSceneManager.OpenScene(GameBuilder.ScenePath, OpenSceneMode.Single);
            var game = Object.FindFirstObjectByType<GameManager>();
            string before = VisualSnapshot(game.player.transform);
            var tutorial = EditorSceneManager.OpenScene("Assets/Scenes/RollABallTutorial.unity",OpenSceneMode.Additive);
            SceneManager.SetActiveScene(scene);
            GameObject sourceArea = null, sourceCargo = null, sourceEnemy = null;
            foreach (var root in tutorial.GetRootGameObjects())
            {
                if (root.name == "Play Area") sourceArea = root;
                if (root.name == "Dynamic Obstacles") sourceCargo = root;
                if (root.name == "Enemy") sourceEnemy = root;
            }
            if (sourceArea == null || sourceCargo == null || sourceEnemy == null) throw new Exception("Tutorial navigation objects missing");
            var area = new GameObject("Play Area - Navigation");
            foreach (var root in scene.GetRootGameObjects())
                if (root.name == "Ground" || root.name == "Walls") root.transform.SetParent(area.transform,true);
            foreach (Transform child in sourceArea.transform)
            {
                if (!child.name.StartsWith("Static Obstacle") && !child.name.StartsWith("Ramp")) continue;
                var obstacle = Object.Instantiate(child.gameObject,area.transform);
                obstacle.name = child.name;
            }
            var cargo = Object.Instantiate(sourceCargo); cargo.name = "Dynamic Obstacles";
            SceneManager.MoveGameObjectToScene(cargo,scene);
            var enemy = Object.Instantiate(sourceEnemy); enemy.name = "Enemy";
            SceneManager.MoveGameObjectToScene(enemy,scene);
            Object.DestroyImmediate(enemy.GetComponent<RollABallTutorial.EnemyMovement>());
            enemy.GetComponent<NavMeshAgent>().enabled = false;
            enemy.AddComponent<EnemyMovement>().player = game.player.transform;
            game.enemy = enemy;
            EditorSceneManager.CloseScene(tutorial,true);
            var surface = area.AddComponent<NavMeshSurface>(); surface.collectObjects = CollectObjects.Children;
            surface.useGeometry = NavMeshCollectGeometry.PhysicsColliders;
            surface.BuildNavMesh();
            Directory.CreateDirectory("Assets/RollABall/Navigation"); AssetDatabase.Refresh();
            AssetDatabase.CreateAsset(surface.navMeshData,"Assets/RollABall/Navigation/PlayArea.asset");
            game.victoryClip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/RollABall/Audio/Victory_04-07.wav");
            if (game.victoryClip == null || Mathf.Abs(game.victoryClip.length-3) > 0.01f) throw new Exception("Expected three-second victory clip");
            if (before != VisualSnapshot(game.player.transform)) throw new Exception("Player appearance was changed");
            Directory.CreateDirectory("Logs"); File.WriteAllText("Logs/CustomAI-PreservedPlayer.txt",before);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
            Debug.Log("CUSTOM AI: Player hierarchy preserved; tutorial navigation added; winning audio is exactly 3 seconds.");
            GameBuilder.Build();
        }
        static string VisualSnapshot(Transform root)
        {
            var result = new StringBuilder();
            foreach (var t in root.GetComponentsInChildren<Transform>(true))
            {
                result.AppendLine(t.name + "|" + t.localPosition.ToString("R") + "|" + t.localRotation.ToString("R") + "|" + t.localScale.ToString("R") + "|" + t.gameObject.activeSelf);
                var renderer = t.GetComponent<Renderer>();
                if (renderer != null) foreach (var material in renderer.sharedMaterials) result.AppendLine(AssetDatabase.GetAssetPath(material));
            }
            return result.ToString();
        }
    }
}
