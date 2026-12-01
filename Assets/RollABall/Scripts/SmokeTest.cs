using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;
namespace RollABall
{
    public class SmokeTest : MonoBehaviour
    {
        public static bool Active { get; private set; }
        readonly List<string> results = new List<string>();
        int failures;
        void Start()
        {
            if (Active || Array.IndexOf(Environment.GetCommandLineArgs(),"--smoke-test") < 0) return;
            Active = true;
            var runner = new GameObject("Verification runner").AddComponent<SmokeTest>();
            DontDestroyOnLoad(runner.gameObject); runner.StartCoroutine(runner.Run());
        }
        void Check(bool ok,string description)
        {
            results.Add((ok ? "PASS " : "FAIL ") + description);
            Debug.Log(results[results.Count-1]); if (!ok) failures++;
        }
        IEnumerator Teleport(PlayerController player,Vector3 position)
        {
            player.Stop(); player.Body.position = position; Physics.SyncTransforms();
            yield return new WaitForFixedUpdate(); yield return new WaitForFixedUpdate(); yield return null;
        }
        IEnumerator Run()
        {
            yield return null; yield return null;
            var game = GameManager.Instance; var player = game.player;
            var enemy = game.enemy.GetComponent<EnemyMovement>();
            var agent = enemy.GetComponent<NavMeshAgent>();
            var pickups = FindObjectsByType<AmmoPickup>(FindObjectsSortMode.None);
            Check(game.IsPlaying && game.Collected == 0,"Starts with count zero");
            Check(pickups.Length == 12,"Twelve static PNG pickups");
            foreach (var pickup in pickups) Check(pickup.GetComponentInChildren<SpriteRenderer>().sprite != null,"PNG assigned: " + pickup.name);
            Check(game.victoryClip.name == "Victory_04-07" && Mathf.Abs(game.victoryClip.length-3) < 0.01f,"Winning clip is the three-second 4-7s extract");
            Check(agent.isOnNavMesh,"Enemy on baked NavMesh");
            var enemyStart = enemy.transform.position;
            yield return new WaitForSeconds(0.5f);
            Check(Vector3.Distance(enemyStart,enemy.transform.position) > 0.4f && agent.hasPath,"Enemy follows player");
            foreach (var pickup in pickups)
            {
                var path = new NavMeshPath();
                bool reachable = NavMesh.SamplePosition(pickup.transform.position,out var hit,2,NavMesh.AllAreas)
                    && NavMesh.CalculatePath(enemy.transform.position,hit.position,NavMesh.AllAreas,path)
                    && path.status == NavMeshPathStatus.PathComplete;
                Check(reachable,"Navigation reaches " + pickup.name);
            }
            enemy.enabled = false; agent.ResetPath(); agent.isStopped = true;
            enemy.GetComponentInChildren<Collider>().enabled = false;
            var position = pickups[0].transform.position;
            var rotation = pickups[0].GetComponentInChildren<SpriteRenderer>().transform.rotation;
            player.testInputEnabled = true; player.testInput = Vector2.right;
            var initial = player.transform.position;
            yield return new WaitForSeconds(0.6f);
            Check(player.transform.position.x > initial.x + 1,"Input moves physics ball");
            Check(player.Body.linearVelocity.magnitude <= player.maxSpeed+0.3f,"Speed remains bounded");
            Check(pickups[0].transform.position == position && pickups[0].GetComponentInChildren<SpriteRenderer>().transform.rotation == rotation,"Ammo PNG remains static");
            player.testInput = Vector2.zero;
            yield return Teleport(player,new Vector3(8,0.67f,0));
            player.testInput = Vector2.right; yield return new WaitForSeconds(1);
            Check(player.transform.position.x < 9.3f,"Walls contain player");
            player.testInput = Vector2.zero;
            Rigidbody cargo = null;
            foreach (var obstacle in FindObjectsByType<NavMeshObstacle>(FindObjectsSortMode.None))
                if (obstacle.GetComponent<Rigidbody>() != null) { cargo = obstacle.GetComponent<Rigidbody>(); break; }
            var cargoStart = cargo.position;
            yield return Teleport(player,cargo.position + new Vector3(-1.3f,0.1f,0));
            player.testInput = Vector2.right; yield return new WaitForSeconds(0.6f); player.testInput = Vector2.zero;
            Check(Vector3.Distance(cargoStart,cargo.position) > 0.1f,"Player pushes dynamic obstacle");
            Check(cargo.GetComponent<NavMeshObstacle>().carving,"Dynamic obstacle carves NavMesh");
            Check(NavMesh.SamplePosition(new Vector3(4,0.9f,3.9f),out var rampHit,0.6f,NavMesh.AllAreas),"Ramp platform is navigable");
            foreach (var pickup in pickups)
            {
                if (pickup.Collected) continue;
                int before = game.Collected;
                yield return Teleport(player,pickup.transform.position);
                Check(game.Collected == before+1 && !pickup.gameObject.activeSelf,"Collect once: " + pickup.name);
            }
            Check(game.Collected == 12 && game.countText.text == "Count: 12","Counter reaches twelve");
            Check(!game.IsPlaying && game.winText.gameObject.activeSelf && game.winText.text == "You Win!","Victory displayed");
            Check(game.audioSource.isPlaying,"Winning extract plays");
            Check(enemy == null,"Victory removes enemy");
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
            yield return null; yield return null; yield return null;
            game = GameManager.Instance;
            Check(game.Collected == 0 && game.IsPlaying,"Reload resets game");
            yield return Teleport(game.player,game.enemy.transform.position + Vector3.up*0.6f);
            yield return new WaitForSeconds(0.1f);
            Check(!game.IsPlaying && game.player == null && game.winText.text == "You Lose!" && game.winText.gameObject.activeSelf,"Enemy contact destroys player and displays loss");
            Check(!game.audioSource.isPlaying,"Losing does not play the winning tune");
            results.Add("RESULT: " + (failures == 0 ? "PASS" : "FAIL") + " (" + failures + " failures)");
            Directory.CreateDirectory("Logs"); File.WriteAllLines("Logs/CustomAI-SmokeTest.txt",results);
            Application.Quit(failures == 0 ? 0 : 1);
        }
    }
}
