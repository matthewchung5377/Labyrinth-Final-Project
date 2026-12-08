using UnityEngine;
using UnityEngine.XR;

namespace Labyrinth
{
    // Match the Meta pose source used by OVRCameraRig when Unity XR features are unavailable.
    public static class QuestControllerInput
    {
        static OVRInput.Controller Controller(int hand) => hand == 0 ? OVRInput.Controller.LTouch : OVRInput.Controller.RTouch;

        public static bool UpdatePose(Transform target, InputDevice device, int hand)
        {
            bool valid = false;
            Vector3 position = Vector3.zero;
            Quaternion rotation = Quaternion.identity;
            if (device.TryGetFeatureValue(CommonUsages.isTracked, out bool tracked) && tracked &&
                device.TryGetFeatureValue(CommonUsages.devicePosition, out position) &&
                device.TryGetFeatureValue(CommonUsages.deviceRotation, out rotation)) valid = true;
            else if (OVRManager.OVRManagerinitialized &&
                OVRInput.GetControllerPositionTracked(Controller(hand)) &&
                OVRInput.GetControllerOrientationTracked(Controller(hand)))
            {
                position = OVRInput.GetLocalControllerPosition(Controller(hand));
                rotation = OVRInput.GetLocalControllerRotation(Controller(hand));
                valid = true;
            }
            target.gameObject.SetActive(valid);
            if (valid) target.SetLocalPositionAndRotation(position, rotation);
            return valid;
        }

        public static bool Tracked(InputDevice device, int hand)
        {
            if (device.TryGetFeatureValue(CommonUsages.isTracked, out bool tracked) && tracked) return true;
            return OVRManager.OVRManagerinitialized &&
                OVRInput.GetControllerPositionTracked(Controller(hand)) &&
                OVRInput.GetControllerOrientationTracked(Controller(hand));
        }

        public static bool Trigger(InputDevice device, int hand)
        {
            if (!Tracked(device, hand)) return false;
            if (device.TryGetFeatureValue(CommonUsages.triggerButton, out bool pressed) && pressed) return true;
            if (device.TryGetFeatureValue(CommonUsages.trigger, out float value) && value > 0.55f) return true;
            return OVRManager.OVRManagerinitialized && OVRInput.Get(OVRInput.Axis1D.PrimaryIndexTrigger, Controller(hand)) > 0.55f;
        }

        public static Vector2 Stick(InputDevice device, int hand)
        {
            if (!Tracked(device, hand)) return Vector2.zero;
            if (device.TryGetFeatureValue(CommonUsages.primary2DAxis, out Vector2 value) && value.sqrMagnitude > 0.0001f) return value;
            return OVRManager.OVRManagerinitialized ? OVRInput.Get(OVRInput.Axis2D.PrimaryThumbstick, Controller(hand)) : Vector2.zero;
        }
    }
}
