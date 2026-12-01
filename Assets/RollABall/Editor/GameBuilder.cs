using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace RollABall.Editor
{
    public static class GameBuilder
    {
        const string Root = "Assets/RollABall";
        public const string ScenePath = "Assets/Scenes/RollABall.unity";
        static Material dark, olive, canvas, gold, white, red, blue, skin, glass;
        static Font font;

        [MenuItem("Roll-a-Ball/Recreate tutorial scene")]
        public static void Generate()
        {
            foreach (var folder in new[] { "Materials", "Prefabs", "Audio", "Art" }) Directory.CreateDirectory(Root + "/" + folder);
            AssetDatabase.Refresh();
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            var ground = Mat("Ground", "80858C");
            var walls = Mat("Walls", "404750");
            dark = Mat("Graphite", "172524"); olive = Mat("Olive", "535E36"); canvas = Mat("Webbing", "7F8860");
            gold = Mat("Safety yellow", "E7BC59"); white = Mat("Off white", "E7E9D8"); red = Mat("Signal red", "E25D48");
            blue = Mat("Flag blue", "305999"); skin = Mat("Face", "D8AC85"); glass = Mat("Goggles", "233C3C");
            var camo = Mat("Camouflage", "FFFFFF");
            camo.mainTexture = AssetDatabase.LoadAssetAtPath<Texture2D>(Root + "/Art/Camouflage.png");
            ConfigureAmmo();
            Box("Ground", null, new Vector3(0,-0.25f,0), new Vector3(20,0.5f,20), ground);
            var boundaries = new GameObject("Walls");
            Box("West Wall", boundaries.transform, new Vector3(-10,0.5f,0), new Vector3(0.5f,1,20.5f), walls);
            Box("East Wall", boundaries.transform, new Vector3(10,0.5f,0), new Vector3(0.5f,1,20.5f), walls);
            Box("North Wall", boundaries.transform, new Vector3(0,0.5f,10), new Vector3(20,1,0.5f), walls);
            Box("South Wall", boundaries.transform, new Vector3(0,0.5f,-10), new Vector3(20,1,0.5f), walls);

            var playerObject = new GameObject("Player"); playerObject.transform.position = new Vector3(0,0.67f,0);
            var collider = playerObject.AddComponent<SphereCollider>(); collider.radius = 0.66f;
            var body = playerObject.AddComponent<Rigidbody>(); body.mass = 1; body.linearDamping = 1.7f;
            body.angularDamping = 0.5f; body.interpolation = RigidbodyInterpolation.Interpolate;
            body.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            var player = playerObject.AddComponent<PlayerController>();
            var visual = CreateSoldier(camo); visual.transform.SetParent(playerObject.transform,false);
            player.soldierVisual = visual.transform;
            PrefabUtility.SaveAsPrefabAsset(playerObject,Root + "/Prefabs/Player.prefab");

            var cameraObject = new GameObject("Main Camera"); cameraObject.tag = "MainCamera";
            var camera = cameraObject.AddComponent<Camera>(); camera.fieldOfView = 50;
            camera.clearFlags = CameraClearFlags.SolidColor; camera.backgroundColor = Hex("64615E");
            camera.transform.position = new Vector3(0,15,-17);
            camera.transform.LookAt(new Vector3(0,0,1));
            cameraObject.AddComponent<AudioListener>(); cameraObject.AddComponent<CameraFollow>().target = player.transform;

            var pickups = new GameObject("PickUps");
            var spriteMaterial = new Material(Shader.Find("Sprites/Default"));
            SaveAsset(spriteMaterial,Root + "/Materials/AmmoPNG.mat");
            for (int i = 0; i < 12; i++)
            {
                float angle = i * Mathf.PI * 2 / 12;
                var pickup = new GameObject("PickUp " + (i+1).ToString("00")); pickup.transform.SetParent(pickups.transform);
                pickup.transform.position = new Vector3(Mathf.Sin(angle)*7.4f,0.65f,Mathf.Cos(angle)*7.4f);
                var trigger = pickup.AddComponent<BoxCollider>(); trigger.size = new Vector3(1.1f,1.2f,1.1f); trigger.isTrigger = true;
                var artwork = new GameObject("Ammo box PNG (static)"); artwork.transform.SetParent(pickup.transform,false);
                artwork.transform.rotation = camera.transform.rotation;
                artwork.transform.localScale = Vector3.one * 1.05f;
                var renderer = artwork.AddComponent<SpriteRenderer>();
                renderer.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(Root + "/Art/ammo-box.png");
                if (renderer.sprite == null) throw new Exception("Ammo PNG must import as a single sprite.");
                renderer.sharedMaterial = spriteMaterial; renderer.color = Hex("E9C85A");
                pickup.AddComponent<AmmoPickup>();
                if (i == 0) PrefabUtility.SaveAsPrefabAsset(pickup,Root + "/Prefabs/AmmoPickup.prefab");
            }
            var sun = new GameObject("Directional Light").AddComponent<Light>(); sun.type = LightType.Directional;
            sun.transform.rotation = Quaternion.Euler(50,-30,0); sun.intensity = 1.3f; sun.shadows = LightShadows.Soft;
            RenderSettings.ambientMode = AmbientMode.Flat; RenderSettings.ambientLight = new Color(0.55f,0.55f,0.55f);
            RenderSettings.skybox = null; RenderSettings.fog = false;
            var game = new GameObject("Game Manager").AddComponent<GameManager>(); game.player = player;
            game.audioSource = game.gameObject.AddComponent<AudioSource>(); game.audioSource.playOnAwake = false;
            game.victoryClip = MakeAudio("Victory_Placeholder",new[] {392f,523.25f,659.25f,784f,659.25f,1046.5f},0.21f);
            var hud = new GameObject("Canvas",typeof(Canvas),typeof(CanvasScaler)); hud.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = hud.GetComponent<CanvasScaler>(); scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280,720); scaler.matchWidthOrHeight = 0.5f;
            game.countText = Label("Count Text",hud.transform,"Count: 0",28);
            var countRect = game.countText.rectTransform; countRect.anchorMin = countRect.anchorMax = new Vector2(0,1);
            countRect.pivot = new Vector2(0,1); countRect.anchoredPosition = new Vector2(12,-10); countRect.sizeDelta = new Vector2(240,50);
            game.winText = Label("Win Text",hud.transform,"You Win!",42); game.winText.alignment = TextAnchor.MiddleCenter;
            var winRect = game.winText.rectTransform; winRect.anchorMin = winRect.anchorMax = new Vector2(0.5f,0.5f);
            winRect.anchoredPosition = Vector2.zero; winRect.sizeDelta = new Vector2(400,80); game.winText.gameObject.SetActive(false);
            game.gameObject.AddComponent<SmokeTest>();
            PlayerSettings.companyName = "Ball Roler"; PlayerSettings.productName = "Roll-a-Ball";
            PlayerSettings.defaultScreenWidth = 1280; PlayerSettings.defaultScreenHeight = 800;
            PlayerSettings.fullScreenMode = FullScreenMode.Windowed; PlayerSettings.runInBackground = true;
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Standalone,ScriptingImplementation.Mono2x);
            EditorSceneManager.SaveScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene(),ScenePath);
            EditorBuildSettings.scenes = new[] {new EditorBuildSettingsScene(ScenePath,true)};
            AssetDatabase.SaveAssets();
            Debug.Log("ROLL-A-BALL: Plain arena, soldier ball, 12 static PNG pickups, count, win text and victory placeholder.");
        }
        static Text Label(string name, Transform parent, string value, int size)
        {
            var go = new GameObject(name,typeof(RectTransform),typeof(Text)); go.transform.SetParent(parent,false);
            var text = go.GetComponent<Text>(); text.font = font; text.fontSize = size; text.color = Color.white; text.text = value;
            text.raycastTarget = false; return text;
        }
        [MenuItem("Roll-a-Ball/Build Windows")]
        public static void Build()
        {
            Directory.CreateDirectory("Builds/RollABall");
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions { scenes = new[] { ScenePath },
                locationPathName = "Builds/RollABall/RollABall.exe",target = BuildTarget.StandaloneWindows64,options = BuildOptions.None });
            if (report.summary.result != BuildResult.Succeeded) throw new Exception("Build failed");
            Debug.Log("ROLL-A-BALL: Windows build succeeded.");
        }
        public static void GenerateAndBuild() { Generate(); Build(); }
static GameObject CreateSoldier(Material camo)
        {
            var root = new GameObject("Soldier ball - helmet goggles and tactical vest");
            Shape("Round camouflage body", root.transform, PrimitiveType.Sphere, Vector3.zero, new Vector3(1.5f,1.45f,1.4f), camo);
            Shape("Tactical vest", root.transform, PrimitiveType.Sphere, new Vector3(0,0,-0.2f), new Vector3(1.4f,1.13f,1.15f), olive);
            Shape("Face", root.transform, PrimitiveType.Sphere, new Vector3(0,0.52f,-0.42f), new Vector3(0.68f,0.58f,0.51f), skin);
            Shape("Helmet", root.transform, PrimitiveType.Sphere, new Vector3(0,0.86f,-0.25f), new Vector3(1.04f,0.62f,0.99f), camo);
            Box("Helmet rim", root.transform, new Vector3(0,0.72f,-0.34f), new Vector3(1.03f,0.1f,0.83f), olive, false);
            Box("Goggle strap", root.transform, new Vector3(0,0.86f,-0.69f), new Vector3(0.82f,0.17f,0.09f), dark, false);
            for (int side = -1; side <= 1; side += 2)
            {
                Box("Goggle lens", root.transform, new Vector3(side * 0.20f,0.88f,-0.75f), new Vector3(0.31f,0.20f,0.09f), glass, false);
                Box("Lens highlight", root.transform, new Vector3(side * 0.2f,0.93f,-0.801f), new Vector3(0.19f,0.025f,0.01f), canvas, false);
                Shape("Eye", root.transform, PrimitiveType.Sphere, new Vector3(side * 0.14f,0.57f,-0.659f), new Vector3(0.065f,0.055f,0.025f), dark);
                Box("Vest shoulder strap", root.transform, new Vector3(side * 0.45f,0.25f,-0.60f), new Vector3(0.17f,0.62f,0.12f), canvas, false);
                Shape("Arm", root.transform, PrimitiveType.Capsule, new Vector3(side * 0.73f,0.03f,-0.1f), new Vector3(0.25f,0.32f,0.28f), camo);
            }
            Box("Smile", root.transform, new Vector3(0,0.39f,-0.66f), new Vector3(0.18f,0.035f,0.015f), dark, false);
            for (int x = -1; x <= 1; x++)
            {
                Box("Ammo vest pouch", root.transform, new Vector3(x * 0.3f,-0.07f,-0.70f), new Vector3(0.25f,0.35f,0.18f), canvas, false);
                Box("Pouch flap", root.transform, new Vector3(x * 0.3f,0.08f,-0.81f), new Vector3(0.27f,0.08f,0.06f), olive, false);
                Box("Webbing stitch", root.transform, new Vector3(x * 0.3f,-0.2f,-0.80f), new Vector3(0.20f,0.035f,0.03f), dark, false);
            }
            Box("Flag patch backing", root.transform, new Vector3(0,0.23f,-0.75f), new Vector3(0.34f,0.22f,0.04f), dark, false);
            var colors = new[] { white, blue, red };
            for (int i = 0; i < 3; i++) Box("Russian tricolor patch", root.transform, new Vector3(0,0.29f-i*0.06f,-0.78f), new Vector3(0.28f,0.06f,0.025f), colors[i], false);
            return root;
        }

static GameObject Box(string name, Transform parent, Vector3 position, Vector3 scale, Material mat, bool collider = true)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube); go.name = name; go.transform.SetParent(parent);
            go.transform.localPosition = position; go.transform.localScale = scale; go.GetComponent<Renderer>().sharedMaterial = mat;
            if (!collider) Object.DestroyImmediate(go.GetComponent<Collider>()); return go;
        }

static GameObject Shape(string name, Transform parent, PrimitiveType type, Vector3 position, Vector3 scale, Material mat)
        {
            var go = GameObject.CreatePrimitive(type); go.name = name; go.transform.SetParent(parent);
            go.transform.localPosition = position; go.transform.localScale = scale;
            go.GetComponent<Renderer>().sharedMaterial = mat; Object.DestroyImmediate(go.GetComponent<Collider>()); return go;
        }

static Color Hex(string hex) { ColorUtility.TryParseHtmlString("#" + hex,out var result); return result; }

static Material Mat(string name, string hex, bool emissive = false)
        {
            var mat = new Material(Shader.Find("Universal Render Pipeline/Lit")); mat.name = name; mat.color = Hex(hex);
            mat.SetFloat("_Smoothness",0.18f);
            if (emissive) { mat.EnableKeyword("_EMISSION"); mat.SetColor("_EmissionColor",Hex(hex)*0.6f); }
            SaveAsset(mat,Root + "/Materials/" + name + ".mat"); return mat;
        }

static void SaveAsset(Object asset, string path)
        {
            var existing = AssetDatabase.LoadAssetAtPath<Object>(path);
            if (existing != null) AssetDatabase.DeleteAsset(path);
            AssetDatabase.CreateAsset(asset,path);
        }

static void ConfigureAmmo()
        {
            string path = Root + "/Art/ammo-box.png";
            AssetDatabase.ImportAsset(path);
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType = TextureImporterType.Sprite; importer.spritePixelsPerUnit = 512;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.alphaIsTransparency = true; importer.mipmapEnabled = false; importer.SaveAndReimport();
        }

static AudioClip MakeAudio(string name, float[] notes, float noteLength)
        {
            const int rate = 44100; int samples = (int)(notes.Length * noteLength * rate);
            string path = Root + "/Audio/" + name + ".wav";
            using (var writer = new BinaryWriter(File.Create(path)))
            {
                writer.Write(System.Text.Encoding.ASCII.GetBytes("RIFF")); writer.Write(36+samples*2);
                writer.Write(System.Text.Encoding.ASCII.GetBytes("WAVEfmt ")); writer.Write(16); writer.Write((short)1); writer.Write((short)1);
                writer.Write(rate); writer.Write(rate*2); writer.Write((short)2); writer.Write((short)16);
                writer.Write(System.Text.Encoding.ASCII.GetBytes("data")); writer.Write(samples*2);
                for (int i = 0; i < samples; i++)
                {
                    float t = (float)i / rate; int note = Mathf.Min((int)(t / noteLength),notes.Length-1);
                    float local = t-note*noteLength; float envelope = Mathf.Min(local*70,1)*Mathf.Pow(1-local/noteLength,1.3f);
                    float value = Mathf.Sin(local*notes[note]*Mathf.PI*2) + 0.2f*Mathf.Sin(local*notes[note]*Mathf.PI*4);
                    writer.Write((short)(value*envelope*9000));
                }
            }
            AssetDatabase.ImportAsset(path); return AssetDatabase.LoadAssetAtPath<AudioClip>(path);
        }
    }
}
