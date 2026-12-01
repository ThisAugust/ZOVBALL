using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.UI;
using Unity.AI.Navigation;
using Object = UnityEngine.Object;

namespace RollABallTutorial.Editor
{
    public static class TutorialBuilder
    {
        const string Root = "Assets/Tutorial";
        public const string ScenePath = "Assets/Scenes/RollABallTutorial.unity";

        [MenuItem("Roll-a-Ball Tutorial/Recreate tutorial scene")]
        public static void Generate()
        {
            foreach (var folder in new[] { "Materials", "Prefabs", "Navigation", "Input" })
                Directory.CreateDirectory(Root + "/" + folder);
            AssetDatabase.Refresh();
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            AddTag("PickUp"); AddTag("Enemy");
            var floor = Material("Ground", new Color(0.48f,0.50f,0.54f));
            var walls = Material("Walls", new Color(0.22f,0.25f,0.29f));
            var blue = Material("Player", new Color(0.05f,0.70f,0.9f));
            var yellow = Material("PickUp", new Color(1,0.83f,0.1f));
            var red = Material("Enemy", new Color(0.8f,0.12f,0.1f));
            var obstacleMaterial = Material("Static Obstacle", new Color(0.32f,0.36f,0.42f));
            var dynamicMaterial = Material("Dynamic Obstacle", new Color(0.62f,0.37f,0.17f));

            var ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
            ground.name = "Ground"; ground.transform.localScale = new Vector3(2,1,2);
            ground.GetComponent<Renderer>().sharedMaterial = floor;
            // Children are used for navigation collection, so keep the root scale at one.
            var terrain = new GameObject("Play Area"); ground.transform.SetParent(terrain.transform);
            Box("West Wall", terrain.transform, new Vector3(-10,0.5f,0), new Vector3(0.5f,1,20.5f), walls);
            Box("East Wall", terrain.transform, new Vector3(10,0.5f,0), new Vector3(0.5f,1,20.5f), walls);
            Box("North Wall", terrain.transform, new Vector3(0,0.5f,10), new Vector3(20,1,0.5f), walls);
            Box("South Wall", terrain.transform, new Vector3(0,0.5f,-10), new Vector3(20,1,0.5f), walls);
            Box("Static Obstacle", terrain.transform, new Vector3(-3,0.5f,2), new Vector3(1,1,3.5f), obstacleMaterial);
            Box("Static Obstacle 2", terrain.transform, new Vector3(3,0.5f,-3), new Vector3(3,1,1), obstacleMaterial);
            var ramp = Box("Ramp", terrain.transform, new Vector3(4,0.32f,2), new Vector3(2.5f,0.4f,3), obstacleMaterial);
            ramp.transform.rotation = Quaternion.Euler(-15,0,0);
            Box("Ramp Platform", terrain.transform, new Vector3(4,0.45f,3.9f), new Vector3(2.5f,0.9f,1), obstacleMaterial);
            var surface = terrain.AddComponent<NavMeshSurface>();
            surface.collectObjects = CollectObjects.Children;
            surface.useGeometry = NavMeshCollectGeometry.PhysicsColliders;
            surface.BuildNavMesh();
            SaveAsset(surface.navMeshData, Root + "/Navigation/PlayArea.asset");

            var playerObject = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            playerObject.name = "Player"; playerObject.transform.position = new Vector3(0,0.5f,0);
            playerObject.GetComponent<Renderer>().sharedMaterial = blue;
            var rb = playerObject.AddComponent<Rigidbody>(); rb.interpolation = RigidbodyInterpolation.Interpolate;
            rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            var controller = playerObject.AddComponent<PlayerController>(); controller.speed = 10;
            var actions = ScriptableObject.CreateInstance<InputActionAsset>();
            var map = actions.AddActionMap("Player");
            var move = map.AddAction("Move", InputActionType.Value);
            move.expectedControlType = "Vector2";
            move.AddCompositeBinding("2DVector").With("Up","<Keyboard>/w").With("Down","<Keyboard>/s").With("Left","<Keyboard>/a").With("Right","<Keyboard>/d");
            move.AddCompositeBinding("2DVector").With("Up","<Keyboard>/upArrow").With("Down","<Keyboard>/downArrow").With("Left","<Keyboard>/leftArrow").With("Right","<Keyboard>/rightArrow");
            move.AddBinding("<Gamepad>/leftStick");
            string inputPath = Root + "/Input/PlayerControls.inputactions";
            File.WriteAllText(inputPath, actions.ToJson()); Object.DestroyImmediate(actions);
            AssetDatabase.ImportAsset(inputPath);
            var input = playerObject.AddComponent<PlayerInput>();
            input.actions = AssetDatabase.LoadAssetAtPath<InputActionAsset>(inputPath);
            input.defaultActionMap = "Player";
            input.notificationBehavior = PlayerNotifications.SendMessages;

            var pickupRoot = new GameObject("PickUps");
            var pickup = Box("PickUp", null, Vector3.zero, Vector3.one * 0.5f, yellow);
            pickup.tag = "PickUp"; pickup.GetComponent<BoxCollider>().isTrigger = true;
            pickup.AddComponent<Rotator>();
            var pickupPrefab = PrefabUtility.SaveAsPrefabAsset(pickup, Root + "/Prefabs/PickUp.prefab");
            Object.DestroyImmediate(pickup);
            for (int i = 0; i < 12; i++)
            {
                var instance = (GameObject)PrefabUtility.InstantiatePrefab(pickupPrefab);
                instance.name = "PickUp " + (i+1).ToString("00"); instance.transform.SetParent(pickupRoot.transform);
                float angle = i * Mathf.PI * 2 / 12;
                instance.transform.position = new Vector3(Mathf.Sin(angle)*7.4f,0.6f,Mathf.Cos(angle)*7.4f);
                instance.transform.rotation = Quaternion.Euler(0,45,45);
            }

            var dynamicRoot = new GameObject("Dynamic Obstacles");
            var dynamicBox = Box("DynamicBox", dynamicRoot.transform, new Vector3(-3,0.55f,-3.5f), Vector3.one, dynamicMaterial);
            var dynamicRb = dynamicBox.AddComponent<Rigidbody>(); dynamicRb.mass = 0.1f;
            var carving = dynamicBox.AddComponent<NavMeshObstacle>(); carving.shape = NavMeshObstacleShape.Box;
            carving.size = Vector3.one; carving.carving = true;
            var dynamicPrefab = PrefabUtility.SaveAsPrefabAssetAndConnect(dynamicBox, Root + "/Prefabs/DynamicBox.prefab", InteractionMode.AutomatedAction);
            var secondBox = (GameObject)PrefabUtility.InstantiatePrefab(dynamicPrefab);
            secondBox.transform.SetParent(dynamicRoot.transform); secondBox.transform.position = new Vector3(-4.5f,0.55f,-3.5f);

            var enemy = new GameObject("Enemy"); enemy.tag = "Enemy"; enemy.transform.position = new Vector3(0,0,8);
            var enemyBody = Box("EnemyBody", enemy.transform, new Vector3(0,0.5f,0), new Vector3(0.5f,1,0.5f), red);
            enemyBody.tag = "Enemy";
            var enemyRb = enemy.AddComponent<Rigidbody>(); enemyRb.isKinematic = true; enemyRb.useGravity = false;
            var agent = enemy.AddComponent<NavMeshAgent>(); agent.enabled = false;
            agent.speed = 2.5f; agent.radius = 0.3f; agent.height = 1; agent.angularSpeed = 180;
            enemy.AddComponent<EnemyMovement>().player = playerObject.transform;
            controller.enemy = enemy;

            var cameraObject = new GameObject("Main Camera"); cameraObject.tag = "MainCamera";
            var camera = cameraObject.AddComponent<Camera>(); camera.fieldOfView = 50;
            camera.clearFlags = CameraClearFlags.SolidColor; camera.backgroundColor = new Color(0.39f,0.38f,0.37f);
            camera.transform.position = new Vector3(0,15,-17); camera.transform.LookAt(new Vector3(0,0,1));
            cameraObject.AddComponent<AudioListener>();
            cameraObject.AddComponent<CameraController>().player = playerObject;
            var light = new GameObject("Directional Light").AddComponent<Light>(); light.type = LightType.Directional;
            light.transform.rotation = Quaternion.Euler(50,-30,0); light.intensity = 1.3f; light.shadows = LightShadows.Soft;
            RenderSettings.ambientMode = AmbientMode.Flat; RenderSettings.ambientLight = new Color(0.55f,0.55f,0.55f);
            RenderSettings.skybox = null; RenderSettings.fog = false;
            var canvas = new GameObject("Canvas",typeof(Canvas),typeof(CanvasScaler));
            canvas.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvas.GetComponent<CanvasScaler>(); scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280,720); scaler.matchWidthOrHeight = 0.5f;
            controller.countText = Text("Count Text",canvas.transform,"Count: 0",28);
            var countRect = controller.countText.rectTransform;
            countRect.anchorMin = countRect.anchorMax = countRect.pivot = new Vector2(0,1);
            countRect.anchoredPosition = new Vector2(12,-10); countRect.sizeDelta = new Vector2(240,50);
            var win = Text("Win Text",canvas.transform,"You Win!",42); win.alignment = TextAnchor.MiddleCenter;
            win.rectTransform.sizeDelta = new Vector2(500,100); controller.winTextObject = win.gameObject;
            win.gameObject.SetActive(false);
            new GameObject("Tutorial verification (command line only)").AddComponent<TutorialSmokeTest>();
            PlayerSettings.productName = "Roll-a-Ball Tutorial";
            PlayerSettings.defaultScreenWidth = 1280; PlayerSettings.defaultScreenHeight = 800;
            PlayerSettings.fullScreenMode = FullScreenMode.Windowed; PlayerSettings.runInBackground = true;
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Standalone,ScriptingImplementation.Mono2x);
            EditorSceneManager.SaveScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene(),ScenePath);
            EditorBuildSettings.scenes = new[] {new EditorBuildSettingsScene(ScenePath,true)};
            AssetDatabase.SaveAssets();
            Debug.Log("TUTORIAL SCENE GENERATED");
        }

        static Material Material(string name, Color color)
        {
            var material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            material.name = name; material.color = color; material.SetFloat("_Smoothness",0.3f);
            SaveAsset(material, Root + "/Materials/" + name + ".mat"); return material;
        }
        static GameObject Box(string name, Transform parent, Vector3 position, Vector3 scale, Material material)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube); go.name = name;
            go.transform.SetParent(parent); go.transform.localPosition = position; go.transform.localScale = scale;
            go.GetComponent<Renderer>().sharedMaterial = material; return go;
        }
        static Text Text(string name, Transform parent, string value, int size)
        {
            var go = new GameObject(name,typeof(RectTransform),typeof(Text)); go.transform.SetParent(parent,false);
            var text = go.GetComponent<Text>(); text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            text.fontSize = size; text.color = Color.white; text.text = value; text.raycastTarget = false; return text;
        }
        static void SaveAsset(Object asset, string path)
        {
            if (AssetDatabase.LoadAssetAtPath<Object>(path) != null) AssetDatabase.DeleteAsset(path);
            AssetDatabase.CreateAsset(asset,path);
        }
        static void AddTag(string tag)
        {
            var settings = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]);
            var tags = settings.FindProperty("tags");
            for (int i = 0; i < tags.arraySize; i++) if (tags.GetArrayElementAtIndex(i).stringValue == tag) return;
            tags.InsertArrayElementAtIndex(tags.arraySize); tags.GetArrayElementAtIndex(tags.arraySize-1).stringValue = tag;
            settings.ApplyModifiedProperties();
        }
        [MenuItem("Roll-a-Ball Tutorial/Build Windows")]
        public static void Build()
        {
            Directory.CreateDirectory("Builds/Tutorial");
            var result = BuildPipeline.BuildPlayer(new BuildPlayerOptions { scenes = new[] {ScenePath},
                locationPathName = "Builds/Tutorial/RollABall.exe", target = BuildTarget.StandaloneWindows64, options = BuildOptions.None });
            if (result.summary.result != BuildResult.Succeeded) throw new Exception("Tutorial build failed");
            Debug.Log("TUTORIAL BUILD SUCCEEDED");
        }
        public static void GenerateAndBuild() { Generate(); Build(); }
    }
}
