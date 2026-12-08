using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.XR;

namespace Labyrinth
{
    // This component is the only movement provider disabled by LabyrinthGame on pause.
    public class QuestMazeLocomotion : MonoBehaviour
    {
        public Transform head;
        [Min(0.1f)] public float speed = 1.5f;
        [Min(1f)] public float snapDegrees = 30f;
        [Min(0.1f)] public float turnReleaseThreshold = 0.35f;
        bool turnReady = true;

        void Update()
        {
            if (!head) return;
            var left = InputDevices.GetDeviceAtXRNode(XRNode.LeftHand);
            var right = InputDevices.GetDeviceAtXRNode(XRNode.RightHand);
            left.TryGetFeatureValue(UnityEngine.XR.CommonUsages.primary2DAxis, out var move);
            right.TryGetFeatureValue(UnityEngine.XR.CommonUsages.primary2DAxis, out var turn);

            if (!XRSettings.isDeviceActive && Keyboard.current != null)
            {
                var keys = Keyboard.current;
                move = new Vector2(
                    (keys.dKey.isPressed ? 1f : 0f) - (keys.aKey.isPressed ? 1f : 0f),
                    (keys.wKey.isPressed ? 1f : 0f) - (keys.sKey.isPressed ? 1f : 0f));
                if (keys.qKey.wasPressedThisFrame) transform.RotateAround(head.position, Vector3.up, -snapDegrees);
                if (keys.eKey.wasPressedThisFrame) transform.RotateAround(head.position, Vector3.up, snapDegrees);
                if (Mouse.current != null && Mouse.current.rightButton.isPressed)
                    transform.RotateAround(head.position, Vector3.up, Mouse.current.delta.ReadValue().x * 0.15f);
            }

            var forward = Vector3.ProjectOnPlane(head.forward, Vector3.up).normalized;
            var direction = forward * move.y + Vector3.Cross(Vector3.up, forward) * move.x;
            var displacement = Vector3.ClampMagnitude(direction, 1f) * speed * Time.deltaTime;
            if (displacement.sqrMagnitude > 0.000001f)
            {
                // The cast follows the tracked head horizontally; virtual wall colliders stop
                // stick movement even when the player leans inside the rig's tracking space.
                float radius = 0.24f;
                var bottom = new Vector3(head.position.x, transform.position.y + radius, head.position.z);
                var top = new Vector3(head.position.x, Mathf.Max(bottom.y, head.position.y - radius), head.position.z);
                if (Physics.CapsuleCast(bottom, top, radius, displacement.normalized,
                    out var hit, displacement.magnitude + 0.02f, ~0, QueryTriggerInteraction.Ignore))
                    displacement = displacement.normalized * Mathf.Max(0, hit.distance - 0.02f);
                transform.position += displacement;
            }
            if (Mathf.Abs(turn.x) < turnReleaseThreshold) turnReady = true;
            else if (turnReady && Mathf.Abs(turn.x) > 0.7f)
            {
                transform.RotateAround(head.position, Vector3.up, Mathf.Sign(turn.x) * snapDegrees);
                turnReady = false;
            }
        }
    }
}
