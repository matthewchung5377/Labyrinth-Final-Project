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
        [Min(0.5f)] public float distance = 0.95f;
        [SerializeField, Range(-20f, 20f)] float menuAimPitchDown = 10f;

        LabyrinthDisplay display;
        Transform trackingSpace;
        bool vr;
        bool leftTriggerHeld, rightTriggerHeld, pauseHeld, selectHeld;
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
            var cameraRig = head.GetComponentInParent<OVRCameraRig>();
            trackingSpace = cameraRig ? cameraRig.trackingSpace : game.playerRoot;
            if (!vr)
            {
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
            var left = new QuestController(XRNode.LeftHand);
            var right = new QuestController(XRNode.RightHand);
            bool pausePressed = Pressed(left.PrimaryHeld, ref pauseHeld);
            bool selectPressed = Pressed(right.PrimaryHeld, ref selectHeld);
            bool leftClick = Pressed(left.TriggerHeld, ref leftTriggerHeld);
            bool rightClick = Pressed(right.TriggerHeld, ref rightTriggerHeld);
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
            var leftTarget = display.PointController(left.AimRay(trackingSpace, menuAimPitchDown), 0);
            var rightTarget = display.PointController(right.AimRay(trackingSpace, menuAimPitchDown), 1);
            if (selectPressed) Activate(LabyrinthDisplay.Action.Primary);
            else if (leftClick && leftTarget != LabyrinthDisplay.Action.None) Activate(leftTarget);
            else if (rightClick) Activate(rightTarget);
        }

        static bool Pressed(bool pressed, ref bool held)
        {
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
                bool unityTracked = headset.TryGetFeatureValue(UnityEngine.XR.CommonUsages.isTracked, out bool tracked) && tracked;
                bool metaTracked = OVRManager.OVRManagerinitialized &&
                    OVRPlugin.GetNodePositionTracked(OVRPlugin.Node.Head) && OVRPlugin.GetNodeOrientationTracked(OVRPlugin.Node.Head);
                if (!unityTracked && !metaTracked)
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
            if (game.IsPlaying) display.PlayStartCue();
        }

        void SetDesktopPose(bool ducking)
        {
            head.SetLocalPositionAndRotation(new Vector3(0, ducking ? 0.95f : 1.65f, 0),
                Quaternion.Euler(desktopPitch, 0, 0));
        }
    }
}
