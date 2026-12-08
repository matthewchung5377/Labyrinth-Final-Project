using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.XR;

namespace Labyrinth
{
    // Physical world-space buttons are selected with a controller ray and trigger.
    [DefaultExecutionOrder(1000)]
    public class QuestMazeMenu : MonoBehaviour
    {
        public LabyrinthGame game;
        public Transform head;
        public Transform leftController;
        public Transform rightController;
        public float distance = 0.95f;
        Transform panel;
        TextMesh heading, details, hud;
        Collider mainButton, restartButton;
        LineRenderer pointer;
        bool leftTriggerHeld, rightTriggerHeld, pauseHeld;
        float desktopPitch;

        void Start()
        {
            panel = new GameObject("VR Menu Panel").transform;
            panel.SetParent(transform, false);
            var background = GameObject.CreatePrimitive(PrimitiveType.Cube);
            background.name = "Menu background";
            background.transform.SetParent(panel, false);
            background.transform.localScale = new Vector3(0.72f, 0.52f, 0.012f);
            Destroy(background.GetComponent<Collider>());
            var renderer = background.GetComponent<Renderer>();
            renderer.material = PanelMaterial(new Color(0.09f, 0.11f, 0.15f));
            heading = Label("Title", 0.18f, 0.012f);
            details = Label("Lives and time", 0.035f, 0.007f);
            mainButton = Button("Start / Resume", -0.09f);
            restartButton = Button("Restart", -0.19f);
            hud = new GameObject("VR Lives HUD").AddComponent<TextMesh>();
            hud.transform.SetParent(head, false);
            hud.transform.localPosition = new Vector3(0, -0.28f, 0.9f);
            hud.fontSize = 48; hud.characterSize = 0.0035f;
            hud.anchor = TextAnchor.MiddleCenter; hud.alignment = TextAlignment.Center;
            pointer = new GameObject("Controller menu pointer").AddComponent<LineRenderer>();
            pointer.transform.SetParent(transform, false);
            pointer.positionCount = 2; pointer.startWidth = 0.004f; pointer.endWidth = 0.002f;
            pointer.material = new Material(Shader.Find("Sprites/Default"));
            pointer.startColor = pointer.endColor = new Color(1, 0.7f, 0.3f);
        }

        TextMesh Label(string name, float y, float size)
        {
            var label = new GameObject(name).AddComponent<TextMesh>();
            label.transform.SetParent(panel, false);
            label.transform.localPosition = new Vector3(0, y, -0.012f);
            label.anchor = TextAnchor.MiddleCenter; label.alignment = TextAlignment.Center;
            label.fontSize = 64; label.characterSize = size;
            label.color = Color.white;
            return label;
        }

        Collider Button(string title, float y)
        {
            var button = GameObject.CreatePrimitive(PrimitiveType.Cube);
            button.name = title;
            button.transform.SetParent(panel, false);
            button.transform.localPosition = new Vector3(0, y, -0.023f);
            button.transform.localScale = new Vector3(0.5f, 0.075f, 0.025f);
            button.GetComponent<Renderer>().material = PanelMaterial(new Color(0.30f, 0.43f, 0.48f));
            var text = new GameObject("Label").AddComponent<TextMesh>();
            text.transform.SetParent(button.transform, false);
            text.transform.localPosition = new Vector3(0, 0, -0.6f);
            text.transform.localScale = new Vector3(2, 13, 1);
            text.anchor = TextAnchor.MiddleCenter; text.alignment = TextAlignment.Center;
            text.fontSize = 64; text.characterSize = 0.006f; text.text = title;
            return button.GetComponent<Collider>();
        }

        static Material PanelMaterial(Color color)
        {
            var shader = Shader.Find("Universal Render Pipeline/Unlit");
            if (!shader) shader = Shader.Find("Unlit/Color");
            var material = new Material(shader);
            material.color = color;
            return material;
        }

        void Update()
        {
            if (!game || !head || !panel) return;
            var state = game.State;
            bool visible = state != LabyrinthGame.RunState.Playing;
            panel.gameObject.SetActive(visible);
            hud.gameObject.SetActive(!visible);
            if (visible)
            {
                var forward = Vector3.ProjectOnPlane(head.forward, Vector3.up).normalized;
                if (forward.sqrMagnitude < 0.1f) forward = Vector3.forward;
                panel.position = head.position + forward * distance;
                panel.rotation = Quaternion.LookRotation(forward);
                heading.text = state == LabyrinthGame.RunState.Ready ? "LABYRINTH" : state == LabyrinthGame.RunState.Paused ? "PAUSED" : state == LabyrinthGame.RunState.Won ? "ESCAPED!" : "GAME OVER";
                details.text = $"Lives {game.Lives}/{game.startingLives}     Time {game.Elapsed:0.0}s";
                mainButton.gameObject.SetActive(state == LabyrinthGame.RunState.Ready || state == LabyrinthGame.RunState.Paused);
                restartButton.gameObject.SetActive(state != LabyrinthGame.RunState.Ready);
                RayMenu(leftController, XRNode.LeftHand, ref leftTriggerHeld);
                RayMenu(rightController, XRNode.RightHand, ref rightTriggerHeld);
                if (!XRSettings.isDeviceActive && Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame)
                {
                    var camera = head.GetComponent<Camera>();
                    if (camera && Physics.Raycast(camera.ScreenPointToRay(Mouse.current.position.ReadValue()), out var click, 3f))
                    {
                        if (click.collider == restartButton) game.StartGame();
                        else if (click.collider == mainButton)
                        {
                            if (state == LabyrinthGame.RunState.Ready) game.StartGame();
                            else if (state == LabyrinthGame.RunState.Paused) game.TogglePause();
                        }
                    }
                }
            }
            else hud.text = $"Lives {game.Lives}/{game.startingLives}   {game.Elapsed:0.0}s   {(XRSettings.isDeviceActive ? "X" : "Esc")}: Pause";
            pointer.enabled = visible && XRSettings.isDeviceActive;

            // X on the left controller opens and closes pause even when the panel is hidden.
            var left = InputDevices.GetDeviceAtXRNode(XRNode.LeftHand);
            left.TryGetFeatureValue(UnityEngine.XR.CommonUsages.primaryButton, out bool pause);
            if (pause && !pauseHeld && (state == LabyrinthGame.RunState.Playing || state == LabyrinthGame.RunState.Paused)) game.TogglePause();
            pauseHeld = pause;

            if (!XRSettings.isDeviceActive && Keyboard.current != null)
            {
                var keys = Keyboard.current;
                if (keys.enterKey.wasPressedThisFrame && (state == LabyrinthGame.RunState.Ready || state == LabyrinthGame.RunState.Won || state == LabyrinthGame.RunState.Lost)) game.StartGame();
                if (keys.escapeKey.wasPressedThisFrame && (state == LabyrinthGame.RunState.Playing || state == LabyrinthGame.RunState.Paused)) game.TogglePause();
                if (keys.rKey.wasPressedThisFrame && state != LabyrinthGame.RunState.Playing) game.StartGame();
            }
        }

        void LateUpdate()
        {
            if (!head || XRSettings.isDeviceActive) return;
            var keys = Keyboard.current;
            bool ducking = keys != null && (keys.leftCtrlKey.isPressed || keys.rightCtrlKey.isPressed);
            head.localPosition = new Vector3(0, ducking ? 0.95f : 1.65f, 0);
            if (Mouse.current != null && Mouse.current.rightButton.isPressed)
                desktopPitch = Mathf.Clamp(desktopPitch - Mouse.current.delta.ReadValue().y * 0.15f, -75f, 75f);
            head.localRotation = Quaternion.Euler(desktopPitch, 0, 0);
        }

        void RayMenu(Transform controller, XRNode node, ref bool held)
        {
            if (!controller || !controller.gameObject.activeInHierarchy) return;
            var device = InputDevices.GetDeviceAtXRNode(node);
            device.TryGetFeatureValue(UnityEngine.XR.CommonUsages.triggerButton, out bool pressed);
            var ray = new Ray(controller.position, controller.forward);
            if (node == XRNode.RightHand)
            {
                pointer.SetPosition(0, ray.origin);
                pointer.SetPosition(1, ray.origin + ray.direction * 3f);
            }
            if (Physics.Raycast(ray, out var hit, 3f) && (hit.collider == mainButton || hit.collider == restartButton))
            {
                if (node == XRNode.RightHand) pointer.SetPosition(1, hit.point);
                if (pressed && !held)
                {
                    if (hit.collider == restartButton || game.State == LabyrinthGame.RunState.Ready) game.StartGame();
                    else game.TogglePause();
                }
            }
            held = pressed;
        }
    }
}
