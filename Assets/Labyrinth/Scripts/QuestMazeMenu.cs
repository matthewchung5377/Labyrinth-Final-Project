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
        bool ownsControllerPoses;

        void Start()
        {
            if (!game || !head)
            {
                Debug.LogError("Labyrinth menu requires the game and head references.", this);
                enabled = false;
                return;
            }
            vr = QuestMazeLocomotion.UsesHeadset;
            if (vr)
            {
                var rig = head.GetComponentInParent<OVRCameraRig>();
                if (rig && rig.trackingSpace)
                {
                    leftController = new GameObject("Maze Left Controller Pose").transform;
                    rightController = new GameObject("Maze Right Controller Pose").transform;
                    leftController.SetParent(rig.trackingSpace, false);
                    rightController.SetParent(rig.trackingSpace, false);
                    ownsControllerPoses = true;
                    var hitboxes = game.GetComponent<BodyHitboxes>();
                    if (hitboxes)
                    {
                        hitboxes.leftHand = leftController;
                        hitboxes.rightHand = rightController;
                    }
                }
            }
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
            if (ownsControllerPoses)
            {
                QuestControllerInput.UpdatePose(leftController, left, 0);
                QuestControllerInput.UpdatePose(rightController, right, 1);
            }
            bool pause = QuestControllerInput.Tracked(left, 0) &&
                ((left.TryGetFeatureValue(UnityEngine.XR.CommonUsages.primaryButton, out var x) && x) ||
                 (OVRManager.OVRManagerinitialized && OVRInput.Get(OVRInput.Button.One, OVRInput.Controller.LTouch)));
            bool pausePressed = pause && !pauseHeld;
            pauseHeld = pause;

            var leftClick = TriggerPressed(left, 0, ref leftTriggerHeld);
            var rightClick = TriggerPressed(right, 1, ref rightTriggerHeld);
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

        static bool TriggerPressed(UnityEngine.XR.InputDevice controller, int hand, ref bool held)
        {
            bool pressed = QuestControllerInput.Trigger(controller, hand);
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
