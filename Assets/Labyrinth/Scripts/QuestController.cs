using UnityEngine;
using UnityEngine.InputSystem.Controls;
using UnityEngine.XR;
using OpenXrController = UnityEngine.InputSystem.XR.XRController;
using OpenXrPoseControl = UnityEngine.InputSystem.XR.PoseControl;

namespace Labyrinth
{
    readonly struct QuestController
    {
        const InputTrackingState FullPose = InputTrackingState.Position | InputTrackingState.Rotation;
        readonly InputDevice device;
        readonly OpenXrController controller;
        readonly OVRInput.Controller touch;

        public QuestController(XRNode hand)
        {
            bool left = hand == XRNode.LeftHand;
            device = InputDevices.GetDeviceAtXRNode(hand);
            var openXrDevice = left ? OpenXrController.leftHand : OpenXrController.rightHand;
            controller = openXrDevice?.enabled == true ? openXrDevice : null;
            touch = left ? OVRInput.Controller.LTouch : OVRInput.Controller.RTouch;
        }

        bool MetaConnected => OVRManager.OVRManagerinitialized && OVRInput.IsControllerConnected(touch);

        public bool TriggerHeld =>
            controller?.TryGetChildControl<ButtonControl>("triggerPressed")?.isPressed == true ||
            (controller?.TryGetChildControl<AxisControl>("trigger")?.ReadValue() ?? 0f) > 0.6f ||
            (device.TryGetFeatureValue(CommonUsages.triggerButton, out var pressed) && pressed) ||
            (device.TryGetFeatureValue(CommonUsages.trigger, out var amount) && amount > 0.6f) ||
            (MetaConnected && OVRInput.Get(OVRInput.Button.PrimaryIndexTrigger, touch));

        public bool PrimaryHeld =>
            controller?.TryGetChildControl<ButtonControl>("primaryButton")?.isPressed == true ||
            (device.TryGetFeatureValue(CommonUsages.primaryButton, out var pressed) && pressed) ||
            (MetaConnected && OVRInput.Get(OVRInput.Button.One, touch));

        public bool TryGetThumbstick(out Vector2 stick)
        {
            if (controller?.isTracked.isPressed == true &&
                controller.TryGetChildControl<Vector2Control>("thumbstick") is Vector2Control thumbstick)
            {
                stick = thumbstick.ReadValue();
                return true;
            }

            if (device.TryGetFeatureValue(CommonUsages.isTracked, out var tracked) && tracked &&
                device.TryGetFeatureValue(CommonUsages.primary2DAxis, out stick)) return true;

            if (MetaConnected)
            {
                stick = OVRInput.Get(OVRInput.Axis2D.PrimaryThumbstick, touch);
                return true;
            }

            stick = Vector2.zero;
            return false;
        }

        public Ray? AimRay(Transform trackingSpace, float pitchDown)
        {
            if (!TryReadPose(trackingSpace, "pointer", out var pose) && !TryGetGripPose(trackingSpace, out pose))
                return null;

            var direction = pose.rotation * Vector3.forward;
            var right = Vector3.Cross(Vector3.up, direction);
            if (right.sqrMagnitude > 0.0001f)
                direction = Quaternion.AngleAxis(pitchDown, right) * direction;
            return new Ray(pose.position, direction);
        }

        public bool TryGetGripPose(Transform trackingSpace, out Pose pose)
        {
            if (TryReadPose(trackingSpace, "devicePose", out pose)) return true;

            if (device.TryGetFeatureValue(CommonUsages.isTracked, out var tracked) && tracked &&
                (!device.TryGetFeatureValue(CommonUsages.trackingState, out var trackingState) ||
                    (trackingState & FullPose) == FullPose) &&
                device.TryGetFeatureValue(CommonUsages.devicePosition, out var position) &&
                device.TryGetFeatureValue(CommonUsages.deviceRotation, out var rotation))
            {
                pose = WorldPose(trackingSpace, position, rotation);
                return true;
            }

            // Read the physical Touch controller even if the rig has selected a hand or no active controller.
            if (!OVRManager.OVRManagerinitialized || !OVRInput.GetControllerPositionTracked(touch) ||
                !OVRInput.GetControllerOrientationTracked(touch)) return false;

            var node = touch == OVRInput.Controller.LTouch ? OVRPlugin.Node.ControllerLeft : OVRPlugin.Node.ControllerRight;
            var nativePose = OVRPlugin.GetNodePose(node, OVRPlugin.Step.Render).ToOVRPose();
            pose = WorldPose(trackingSpace, nativePose.position, nativePose.orientation);
            return true;
        }

        bool TryReadPose(Transform trackingSpace, string controlName, out Pose pose)
        {
            pose = default;
            var control = controller?.TryGetChildControl<OpenXrPoseControl>(controlName);
            if (control == null) return false;

            var state = control.ReadValue();
            if (!state.isTracked || (state.trackingState & FullPose) != FullPose) return false;
            pose = WorldPose(trackingSpace, state.position, state.rotation);
            return true;
        }

        static Pose WorldPose(Transform trackingSpace, Vector3 position, Quaternion rotation) => trackingSpace
            ? new Pose(trackingSpace.TransformPoint(position), trackingSpace.rotation * rotation)
            : new Pose(position, rotation);
    }
}
