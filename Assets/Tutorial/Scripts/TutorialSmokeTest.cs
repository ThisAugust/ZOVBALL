using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace RollABallTutorial
{
    // Opt-in verification of the built player; never runs during ordinary gameplay.
    public class TutorialSmokeTest : MonoBehaviour
    {
        static bool running;
        readonly List<string> checks = new List<string>();
        int failures;
        void Check(bool passed, string description)
        {
            string result = (passed ? "PASS " : "FAIL ") + description;
            checks.Add(result); Debug.Log(result); if (!passed) failures++;
        }
        IEnumerator Teleport(Rigidbody body, Vector3 position)
        {
            body.linearVelocity = body.angularVelocity = Vector3.zero;
            body.position = position; Physics.SyncTransforms();
            yield return new WaitForFixedUpdate(); yield return new WaitForFixedUpdate(); yield return null;
        }
        IEnumerator Start()
        {
            if (running || Array.IndexOf(Environment.GetCommandLineArgs(), "--smoke-test") < 0) yield break;
            running = true; DontDestroyOnLoad(gameObject);
            // Hidden automated players have no focused window; keep the test keyboard enabled.
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            yield return null; yield return null;
            var keyboard = Keyboard.current ?? InputSystem.AddDevice<Keyboard>();
            InputSystem.EnableDevice(keyboard);
            var player = FindFirstObjectByType<PlayerController>();
            var body = player.GetComponent<Rigidbody>();
            var enemy = FindFirstObjectByType<EnemyMovement>();
            var agent = enemy.GetComponent<NavMeshAgent>();
            var pickups = GameObject.FindGameObjectsWithTag("PickUp");
            Check(player.Count == 0 && !player.winTextObject.activeSelf, "Initial count and hidden win text");
            Check(player.GetComponent<MeshRenderer>() != null && player.GetComponent<SphereCollider>() != null, "Plain sphere player");
            Check(pickups.Length == 12 && FindObjectsByType<SpriteRenderer>(FindObjectsSortMode.None).Length == 0, "Twelve cube pickups, no custom PNG sprites");
            Check(FindObjectsByType<AudioSource>(FindObjectsSortMode.None).Length == 0, "No custom winning audio in tutorial baseline");
            var rotation = pickups[0].transform.rotation;
            var start = player.transform.position;
            InputSystem.QueueStateEvent(keyboard,new KeyboardState(Key.D));
            yield return new WaitForSeconds(0.55f);
            InputSystem.QueueStateEvent(keyboard,new KeyboardState());
            Debug.Log("Movement check start=" + start + " end=" + player.transform.position + " input=" + player.GetComponent<PlayerInput>().actions["Move"].ReadValue<Vector2>());
            Check(player.transform.position.x > start.x + 0.6f, "WASD input reaches PlayerInput and moves Rigidbody");
            Check(Quaternion.Angle(rotation,pickups[0].transform.rotation) > 5, "Yellow cube pickups rotate");
            yield return Teleport(body,new Vector3(0,0.5f,0));
            start = player.transform.position;
            InputSystem.QueueStateEvent(keyboard,new KeyboardState(Key.LeftArrow));
            yield return new WaitForSeconds(0.4f);
            InputSystem.QueueStateEvent(keyboard,new KeyboardState());
            Check(player.transform.position.x < start.x - 0.3f, "Arrow-key movement works");
            var camera = Camera.main; Vector3 cameraOffset = camera.transform.position - player.transform.position;
            yield return Teleport(body,new Vector3(1,0.5f,0)); yield return new WaitForEndOfFrame();
            Check(Vector3.Distance(camera.transform.position-player.transform.position,cameraOffset) < 0.15f, "Camera follows with constant offset");
            Check(agent.isOnNavMesh && agent.hasPath, "Enemy is navigating the baked NavMesh");
            foreach (var pickup in pickups)
            {
                var path = new NavMeshPath();
                bool reachable = NavMesh.SamplePosition(pickup.transform.position,out var hit,2,NavMesh.AllAreas)
                    && NavMesh.CalculatePath(enemy.transform.position,hit.position,NavMesh.AllAreas,path)
                    && path.status == NavMeshPathStatus.PathComplete;
                Check(reachable, "NavMesh route to " + pickup.name);
            }
            var enemyStart = enemy.transform.position;
            yield return new WaitForSeconds(0.4f);
            Check(Vector3.Distance(enemyStart,enemy.transform.position) > 0.4f, "Enemy pursues player");
            enemy.enabled = false; agent.ResetPath(); agent.isStopped = true;
            enemy.GetComponentInChildren<Collider>().enabled = false;
            yield return Teleport(body,new Vector3(8,0.5f,0));
            InputSystem.QueueStateEvent(keyboard,new KeyboardState(Key.D));
            yield return new WaitForSeconds(1);
            InputSystem.QueueStateEvent(keyboard,new KeyboardState());
            Check(player.transform.position.x < 9.35f, "Arena walls contain the ball");
            var box = GameObject.Find("DynamicBox").GetComponent<Rigidbody>();
            var boxStart = box.position;
            yield return Teleport(body,box.position + new Vector3(-1.15f,0,0));
            InputSystem.QueueStateEvent(keyboard,new KeyboardState(Key.D));
            yield return new WaitForSeconds(0.7f);
            InputSystem.QueueStateEvent(keyboard,new KeyboardState());
            Check(Vector3.Distance(boxStart,box.position) > 0.1f, "Player can push the dynamic obstacle");
            Check(box.GetComponent<NavMeshObstacle>().carving, "Dynamic obstacle carves the NavMesh");
            Check(NavMesh.SamplePosition(new Vector3(4,0.9f,3.9f),out var rampHit,0.6f,NavMesh.AllAreas), "Ramp platform is on the NavMesh");
            foreach (var pickup in pickups)
            {
                if (!pickup.activeSelf) continue;
                int before = player.Count;
                yield return Teleport(body,pickup.transform.position);
                Check(player.Count == before+1 && !pickup.activeSelf, "Trigger collects " + pickup.name + " once");
            }
            Check(player.Count == 12 && player.countText.text == "Count: 12", "Counter reaches twelve");
            Check(player.HasWon && player.winTextObject.activeSelf && player.winTextObject.GetComponent<Text>().text == "You Win!", "All collectibles produce victory");
            Check(enemy == null, "Winning removes the enemy");
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
            yield return null; yield return null; yield return null;
            player = FindFirstObjectByType<PlayerController>();
            Check(player.Count == 0 && GameObject.FindGameObjectsWithTag("PickUp").Length == 12, "Scene reload resets collectibles");
            enemy = FindFirstObjectByType<EnemyMovement>();
            var winText = player.winTextObject;
            yield return Teleport(player.GetComponent<Rigidbody>(),enemy.transform.position + Vector3.up * 0.5f);
            yield return new WaitForSeconds(0.15f);
            Check(player == null && winText.activeSelf && winText.GetComponent<Text>().text == "You Lose!", "Enemy collision destroys player and displays loss");
            checks.Add("RESULT: " + (failures == 0 ? "PASS" : "FAIL") + " (" + failures + " failures)");
            Directory.CreateDirectory("Logs"); File.WriteAllLines("Logs/Tutorial-SmokeTest.txt",checks);
            Application.Quit(failures == 0 ? 0 : 1);
        }
    }
}
