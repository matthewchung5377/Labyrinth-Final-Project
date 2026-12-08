using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.XR;

namespace Labyrinth
{
    [DefaultExecutionOrder(1000)]
    public class QuestMazeMenu : MonoBehaviour
    {
        public LabyrinthGame game;
        public Transform head;
        public Transform leftController;
        public Transform rightController;
        [Min(0.5f)] public float distance = 0.95f;

        LabyrinthDisplay display;
        bool vr;
        bool leftTriggerHeld, rightTriggerHeld, pauseHeld;
        bool placeMenu = true;
        float desktopPitch;

        void Start()
        {
            if (!game || !head)
            {
                Debug.LogError("Labyrinth menu requires the game and head references.", this);
                enabled = false;
                return;
            }
            vr = QuestMazeLocomotion.UsesHeadset;
            if (!vr)
            {
                var cameraRig = head.GetComponentInParent<OVRCameraRig>();
                if (cameraRig) cameraRig.enabled = false;
                SetDesktopPose(false);
            }
            display = gameObject.AddComponent<LabyrinthDisplay>();
            display.Initialize(game, head, vr, distance);
        }

        void LateUpdate()
        {
            if (!display) return;
            if (vr) UpdateQuest();
            else UpdateDesktop();
            display.Refresh();
        }

        void OnApplicationFocus(bool focused)
        {
            if (!focused && display && game.IsPlaying) game.TogglePause();
        }

        void UpdateDesktop()
        {
            var keys = Keyboard.current;
            var mouse = Mouse.current;
            if (game.IsPlaying && mouse != null && mouse.rightButton.isPressed)
                desktopPitch = Mathf.Clamp(desktopPitch - mouse.delta.ReadValue().y * 0.15f, -75f, 75f);
            SetDesktopPose(game.IsPlaying && keys != null && (keys.leftCtrlKey.isPressed || keys.rightCtrlKey.isPressed));

            if (keys != null && keys.escapeKey.wasPressedThisFrame &&
                (game.IsPlaying || game.State == LabyrinthGame.RunState.Paused))
            {
                game.TogglePause();
                return;
            }
            if (game.IsPlaying) return;
            if (keys != null)
            {
                if (keys.enterKey.wasPressedThisFrame || keys.numpadEnterKey.wasPressedThisFrame)
                {
                    Activate(LabyrinthDisplay.Action.Primary);
                    return;
                }
                if (keys.rKey.wasPressedThisFrame && game.State != LabyrinthGame.RunState.Ready)
                {
                    StartRun();
                    return;
                }
            }
            if (mouse != null)
            {
                var target = display.PointDesktop(mouse.position.ReadValue());
                if (mouse.leftButton.wasPressedThisFrame) Activate(target);
            }
        }

        void UpdateQuest()
        {
            var left = InputDevices.GetDeviceAtXRNode(XRNode.LeftHand);
            var right = InputDevices.GetDeviceAtXRNode(XRNode.RightHand);
            bool pause = left.TryGetFeatureValue(UnityEngine.XR.CommonUsages.primaryButton, out var x) && x;
            bool pausePressed = pause && !pauseHeld;
            pauseHeld = pause;

            var leftClick = TriggerPressed(left, ref leftTriggerHeld);
            var rightClick = TriggerPressed(right, ref rightTriggerHeld);
            if (pausePressed && (game.IsPlaying || game.State == LabyrinthGame.RunState.Paused))
            {
                game.TogglePause();
                placeMenu = true;
                return;
            }
            if (game.IsPlaying)
            {
                placeMenu = true;
                return;
            }
            display.PlaceMenu(placeMenu || pausePressed);
            placeMenu = false;
            var leftTarget = display.PointController(leftController, left, 0);
            var rightTarget = display.PointController(rightController, right, 1);
            if (leftClick && leftTarget != LabyrinthDisplay.Action.None) Activate(leftTarget);
            else if (rightClick) Activate(rightTarget);
        }

        static bool TriggerPressed(UnityEngine.XR.InputDevice controller, ref bool held)
        {
            bool pressed = controller.TryGetFeatureValue(UnityEngine.XR.CommonUsages.triggerButton, out var value) && value;
            bool clicked = pressed && !held;
            held = pressed;
            return clicked;
        }

        void Activate(LabyrinthDisplay.Action target)
        {
            if (game.IsPlaying || target == LabyrinthDisplay.Action.None) return;
            if (target == LabyrinthDisplay.Action.Primary && game.State == LabyrinthGame.RunState.Paused)
                game.TogglePause();
            else
                StartRun();
        }

        void StartRun()
        {
            if (vr)
            {
                var headset = InputDevices.GetDeviceAtXRNode(XRNode.Head);
                if (!headset.TryGetFeatureValue(UnityEngine.XR.CommonUsages.isTracked, out bool tracked) || !tracked)
                {
                    display.ShowTrackingPrompt();
                    return;
                }
            }
            else
            {
                desktopPitch = 0;
                SetDesktopPose(false);
            }
            game.StartGame();
        }

        void SetDesktopPose(bool ducking)
        {
            head.SetLocalPositionAndRotation(new Vector3(0, ducking ? 0.95f : 1.65f, 0),
                Quaternion.Euler(desktopPitch, 0, 0));
        }
    }
}
