using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Labyrinth.Editor
{
    public static partial class LabyrinthSetup
    {
        const string Root = "Assets/Labyrinth";

        [MenuItem("Labyrinth/Create Starter Course")]
        public static void CreateCourse()
        {
            BuildCourse(false);
        }

        [MenuItem("Labyrinth/Create Maze Layout")]
        public static void CreateMaze()
        {
            BuildCourse(true);
        }

        [MenuItem("Labyrinth/Remove Laser Text and Dead-End Torches")]
        public static void CleanMazeScene()
        {
            if (EditorApplication.isPlaying) return;
            var scene = SceneManager.GetActiveScene();
            if (!scene.IsValid() || !Object.FindAnyObjectByType<LabyrinthGame>()) return;
            foreach (var name in new[] { "LaserInstructions", "Torch_F8", "Torch_H4" })
            {
                var item = GameObject.Find(name);
                if (item) Object.DestroyImmediate(item);
            }
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log("Removed laser text and dead-end torches from " + scene.path);
        }

        static void BuildCourse(bool maze)
        {
            if (EditorApplication.isPlaying) return;
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            Directory.CreateDirectory(Root + "/Scenes");
            Directory.CreateDirectory(Root + "/Materials");
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var wallMat = Material("Stone", new Color(0.25f, 0.29f, 0.34f));
            var floorMat = Material("Floor", new Color(0.13f, 0.16f, 0.19f));
            var beamMat = Material("Beam", new Color(1, 0.55f, 0.08f));
            var laserMat = Material("Laser", Color.red, true);
            var exitMat = Material("Exit", Color.green, true);
            var game = new GameObject("GameManager").AddComponent<LabyrinthGame>();
            var environment = new GameObject("Environment - edit layout here").transform;
            Box("Floor", environment, new Vector3(0, -0.15f, 10), new Vector3(6.6f, 0.3f, 24), floorMat);
            Box("LeftWall", environment, new Vector3(-3.15f, 1.75f, 10), new Vector3(0.3f, 3.5f, 24), wallMat);
            Box("RightWall", environment, new Vector3(3.15f, 1.75f, 10), new Vector3(0.3f, 3.5f, 24), wallMat);
            Box("BackWall", environment, new Vector3(0, 1.75f, -2), new Vector3(6, 3.5f, 0.3f), wallMat);
            Box("EndWall", environment, new Vector3(0, 1.75f, 22), new Vector3(6, 3.5f, 0.3f), wallMat);
            // Narrow beam corridor; the laser room widens to six meters.
            Box("BeamLaneLeft", environment, new Vector3(-2.25f, 1.5f, 6), new Vector3(1.5f, 3, 6), wallMat);
            Box("BeamLaneRight", environment, new Vector3(2.25f, 1.5f, 6), new Vector3(1.5f, 3, 6), wallMat);
            var spawn = new GameObject("PlayerSpawn").transform;
            spawn.position = Vector3.zero;
            game.spawn = spawn;

            var player = new GameObject("DesktopPreviewPlayer - disable when adding XR rig");
            player.AddComponent<CharacterController>().radius = 0.2f;
            var cameraObject = new GameObject("PreviewCamera");
            cameraObject.tag = "MainCamera";
            cameraObject.transform.SetParent(player.transform, false);
            cameraObject.transform.localPosition = new Vector3(0, 1.7f, 0);
            var camera = cameraObject.AddComponent<Camera>();
            camera.nearClipPlane = 0.05f;
            cameraObject.AddComponent<AudioListener>();
            var preview = player.AddComponent<DesktopPreviewPlayer>();
            preview.head = camera.transform; preview.game = game;
            game.playerRoot = player.transform; game.head = camera.transform;
            game.locomotion = new Behaviour[] { preview };
            AddHitbox(camera.transform, game);

            var obstacles = new GameObject("Obstacles").transform;
            var beamRoot = new GameObject("DuckingBeam").transform;
            beamRoot.SetParent(obstacles);
            var a = new GameObject("PointA").transform;
            var b = new GameObject("PointB").transform;
            a.SetParent(beamRoot); b.SetParent(beamRoot);
            a.position = new Vector3(0, 1.55f, 4); b.position = new Vector3(0, 1.55f, 8);
            var beamObject = Box("MovingBeam", beamRoot, a.position, new Vector3(2.9f, 0.15f, 0.18f), beamMat);
            beamObject.GetComponent<BoxCollider>().isTrigger = true;
            beamObject.AddComponent<HazardTrigger>();
            var body = beamObject.AddComponent<Rigidbody>(); body.isKinematic = true; body.useGravity = false;
            var beam = beamObject.AddComponent<MovingBeam>();
            beam.game = game; beam.pointA = a; beam.pointB = b;
            game.movingBeams = new[] { beam };

            var lasers = new GameObject("LaserMaze - move rotate or duplicate beams").transform;
            lasers.SetParent(obstacles);
            Laser("Laser01 - pass right", lasers, new Vector3(-3, 1.2f, 12), new Vector3(0.6f, 1.8f, 12), laserMat);
            Laser("Laser02 - pass left", lasers, new Vector3(-0.6f, 1.8f, 15), new Vector3(3, 1.2f, 15), laserMat);
            Laser("Laser03 - duck", lasers, new Vector3(-3, 1.4f, 18), new Vector3(3, 1.4f, 18), laserMat);
            var exit = Box("ExitTrigger", null, new Vector3(0, 1.5f, 21), new Vector3(5.8f, 3, 0.1f), exitMat);
            exit.GetComponent<BoxCollider>().isTrigger = true;
            exit.AddComponent<ExitTrigger>();
            Label("StartInstructions", new Vector3(0, 2.5f, 2), "LABYRINTH\nDuck under orange beam\nNavigate red lasers\nReach green exit");
            Label("LaserInstructions", new Vector3(0, 2.8f, 10), "LASER MAZE\nPass right, then left, then duck");
            var light = new GameObject("Directional Light").AddComponent<Light>();
            light.type = LightType.Directional; light.intensity = 1.3f;
            light.transform.rotation = Quaternion.Euler(50, -30, 0);
            RenderSettings.ambientLight = new Color(0.45f, 0.45f, 0.45f);
            var hud = game.gameObject.AddComponent<PrototypeHUD>(); hud.game = game;
            var text = Label("PrototypeHUD", Vector3.zero, "");
            text.transform.SetParent(camera.transform, false);
            text.transform.localPosition = new Vector3(0, -0.35f, 1.5f);
            text.characterSize = 0.014f;
            hud.worldText = text;
            if (maze) BuildMazeLayout(game, environment, obstacles, exit, wallMat, floorMat, beamMat, laserMat, exitMat);
            string path = AssetDatabase.GenerateUniqueAssetPath(Root + (maze ? "/Scenes/LabyrinthMaze.unity" : "/Scenes/LabyrinthStarter.unity"));
            EditorSceneManager.SaveScene(scene, path);
            Selection.activeGameObject = game.gameObject;
            Debug.Log("Created " + path + ". Press Play and Enter. This is a desktop preview; see Assets/Labyrinth/SETUP.md for Quest setup.");
        }

        [MenuItem("Labyrinth/Add Head Hitbox to Selected Camera")]
        public static void AttachHeadHitbox()
        {
            var selected = Selection.activeGameObject;
            var game = Object.FindAnyObjectByType<LabyrinthGame>();
            if (!selected || !selected.GetComponent<Camera>() || !game)
            { Debug.LogError("Select the XR rig's tracked Camera in a scene containing LabyrinthGame."); return; }
            if (!selected.GetComponentInChildren<PlayerHitbox>()) AddHitbox(selected.transform, game);
            Undo.RecordObject(game, "Assign tracked head");
            game.head = selected.transform;
            var hitboxes = game.GetComponent<BodyHitboxes>();
            if (hitboxes)
            {
                Undo.RecordObject(hitboxes, "Assign tracked body head");
                hitboxes.head = selected.transform;
                hitboxes.floorOrigin = null;
                hitboxes.leftHand = null;
                hitboxes.rightHand = null;
            }
            EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
            Debug.Log("Head hitbox added. Assign the XR rig root and locomotion providers on GameManager, and wire a world-space Start button to StartGame().");
        }

        static void AddHitbox(Transform camera, LabyrinthGame game)
        {
            var hit = new GameObject("HeadHitbox"); hit.transform.SetParent(camera, false);
            var collider = hit.AddComponent<SphereCollider>(); collider.radius = 0.13f; collider.isTrigger = true;
            var body = hit.AddComponent<Rigidbody>(); body.isKinematic = true; body.useGravity = false;
            hit.AddComponent<PlayerHitbox>().game = game;
        }
        static GameObject Box(string name, Transform parent, Vector3 position, Vector3 scale, Material material)
        {
            var obj = GameObject.CreatePrimitive(PrimitiveType.Cube); obj.name = name;
            obj.transform.SetParent(parent); obj.transform.position = position; obj.transform.localScale = scale;
            obj.GetComponent<Renderer>().sharedMaterial = material; return obj;
        }
        static void Laser(string name, Transform parent, Vector3 a, Vector3 b, Material material)
        {
            var obj = Box(name, parent, (a + b) * 0.5f, new Vector3(0.07f, 0.07f, Vector3.Distance(a, b)), material);
            obj.transform.rotation = Quaternion.LookRotation(b - a);
            obj.GetComponent<BoxCollider>().isTrigger = true;
            obj.AddComponent<HazardTrigger>().acceptedParts = PlayerHitbox.BodyPart.All;
        }
        static TextMesh Label(string name, Vector3 position, string text)
        {
            var obj = new GameObject(name); obj.transform.position = position;
            var mesh = obj.AddComponent<TextMesh>(); mesh.text = text; mesh.fontSize = 64;
            mesh.characterSize = 0.035f; mesh.anchor = TextAnchor.MiddleCenter; mesh.alignment = TextAlignment.Center;
            return mesh;
        }
        static Material Material(string name, Color color, bool emission = false)
        {
            string path = Root + "/Materials/" + name + ".mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material) return material;
            material = new Material(Shader.Find("Universal Render Pipeline/Lit")); material.color = color;
            if (emission) { material.EnableKeyword("_EMISSION"); material.SetColor("_EmissionColor", color * 2); }
            AssetDatabase.CreateAsset(material, path); return material;
        }
    }
}
