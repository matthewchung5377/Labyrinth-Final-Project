using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Labyrinth.Editor
{
    public static class LabyrinthQuestSetup
    {
        [MenuItem("Labyrinth/Connect Quest Rig and VR Menu")]
        public static void Connect()
        {
            if (EditorApplication.isPlaying) return;
            var scene = SceneManager.GetActiveScene();
            var game = Object.FindAnyObjectByType<LabyrinthGame>();
            if (!scene.IsValid() || !game || !game.spawn)
            {
                Debug.LogError("Open the LabyrinthMaze scene before connecting the Quest rig.");
                return;
            }
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Packages/com.meta.xr.sdk.core/Prefabs/OVRCameraRig.prefab");
            if (!prefab)
            {
                Debug.LogError("Meta OVRCameraRig prefab was not found. Install Meta XR SDK and try again.");
                return;
            }
            var existing = GameObject.Find("OVRCameraRig");
            var rig = existing ? existing : (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
            rig.name = "OVRCameraRig";
            rig.transform.position = game.spawn.position;
            rig.transform.rotation = game.spawn.rotation;
            var head = Find(rig.transform, "CenterEyeAnchor");
            var left = Find(rig.transform, "LeftHandAnchor");
            var right = Find(rig.transform, "RightHandAnchor");
            var leftController = Find(rig.transform, "LeftControllerAnchor");
            var rightController = Find(rig.transform, "RightControllerAnchor");
            if (!head || !leftController || !rightController)
            {
                Debug.LogError("Meta rig anchors are missing; no GameManager references were changed.");
                return;
            }
            var manager = rig.GetComponent<OVRManager>();
            if (manager) manager.trackingOriginType = OVRManager.TrackingOrigin.FloorLevel;
            var move = rig.GetComponent<QuestMazeLocomotion>();
            if (!move) move = rig.AddComponent<QuestMazeLocomotion>();
            move.head = head;
            move.speed = 1.5f;
            move.snapDegrees = 30f;
            var hit = head.GetComponentInChildren<PlayerHitbox>();
            if (!hit)
            {
                var child = new GameObject("HeadHitbox");
                child.transform.SetParent(head, false);
                var trigger = child.AddComponent<SphereCollider>();
                trigger.radius = 0.13f; trigger.isTrigger = true;
                var rb = child.AddComponent<Rigidbody>(); rb.isKinematic = true; rb.useGravity = false;
                hit = child.AddComponent<PlayerHitbox>();
            }
            hit.game = game;
            game.playerRoot = rig.transform;
            game.head = head;
            game.locomotion = new Behaviour[] { move };
            var body = game.GetComponent<BodyHitboxes>();
            if (!body) body = game.gameObject.AddComponent<BodyHitboxes>();
            body.game = game; body.head = head; body.floorOrigin = rig.transform;
            body.leftHand = left; body.rightHand = right;
            body.requireTrackedControllers = true;
            var menu = game.GetComponent<QuestMazeMenu>();
            if (!menu) menu = game.gameObject.AddComponent<QuestMazeMenu>();
            menu.game = game; menu.head = head;
            menu.leftController = leftController; menu.rightController = rightController;

            // Remove the preview camera and its fake hands to leave one tracked camera.
            var preview = GameObject.Find("DesktopPreviewPlayer - disable when adding XR rig");
            if (preview) Object.DestroyImmediate(preview);
            var hud = game.GetComponent<PrototypeHUD>();
            if (hud) Object.DestroyImmediate(hud);
            foreach (var root in scene.GetRootGameObjects())
                if (root.name == "PrototypeHUD") Object.DestroyImmediate(root);

            var scenes = EditorBuildSettings.scenes;
            bool found = false;
            foreach (var item in scenes) if (item.path == scene.path) found = true;
            if (!found && !string.IsNullOrEmpty(scene.path))
            {
                var updated = new EditorBuildSettingsScene[scenes.Length + 1];
                updated[0] = new EditorBuildSettingsScene(scene.path, true);
                System.Array.Copy(scenes, 0, updated, 1, scenes.Length);
                EditorBuildSettings.scenes = updated;
            }
            EditorUtility.SetDirty(game);
            EditorUtility.SetDirty(body);
            EditorUtility.SetDirty(menu);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log("Quest rig, tracked hitboxes, movement, VR menu and build scene connected: " + scene.path);
        }

        static Transform Find(Transform parent, string name)
        {
            foreach (var child in parent.GetComponentsInChildren<Transform>(true))
                if (child.name == name) return child;
            return null;
        }
    }
}
