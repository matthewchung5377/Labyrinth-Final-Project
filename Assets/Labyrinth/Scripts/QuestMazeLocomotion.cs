using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.XR;

namespace Labyrinth
{
    public class QuestMazeLocomotion : MonoBehaviour
    {
        public Transform head;
        [Min(0.1f)] public float speed = 1.5f;
        [Min(1f)] public float snapDegrees = 30f;
        [Range(0.1f, 0.65f)] public float turnReleaseThreshold = 0.35f;
        bool turnReady;

        public static bool UsesHeadset =>
            Application.platform == RuntimePlatform.Android || XRSettings.isDeviceActive;

        void OnEnable() { turnReady = false; }

        void Update()
        {
            if (!head) return;
            var move = UsesHeadset ? ReadThumbsticks() : ReadDesktop();
            var forward = Vector3.ProjectOnPlane(head.forward, Vector3.up).normalized;
            if (forward.sqrMagnitude < 0.01f) forward = transform.forward;
            var direction = forward * move.y + Vector3.Cross(Vector3.up, forward) * move.x;
            MoveAlongWalls(direction * (speed * Time.deltaTime));
        }

        Vector2 ReadDesktop()
        {
            var keys = Keyboard.current;
            if (keys == null) return Vector2.zero;
            if (keys.qKey.wasPressedThisFrame) Turn(-snapDegrees);
            if (keys.eKey.wasPressedThisFrame) Turn(snapDegrees);
            var mouse = Mouse.current;
            if (mouse != null && mouse.rightButton.isPressed)
                Turn(mouse.delta.ReadValue().x * 0.15f);

            var move = new Vector2(
                (keys.dKey.isPressed ? 1 : 0) - (keys.aKey.isPressed ? 1 : 0),
                (keys.wKey.isPressed ? 1 : 0) - (keys.sKey.isPressed ? 1 : 0));
            return Vector2.ClampMagnitude(move, 1f);
        }

        Vector2 ReadThumbsticks()
        {
            var left = InputDevices.GetDeviceAtXRNode(XRNode.LeftHand);
            var right = InputDevices.GetDeviceAtXRNode(XRNode.RightHand);
            left.TryGetFeatureValue(UnityEngine.XR.CommonUsages.primary2DAxis, out var move);
            right.TryGetFeatureValue(UnityEngine.XR.CommonUsages.primary2DAxis, out var turn);
            if (Mathf.Abs(turn.x) <= turnReleaseThreshold) turnReady = right.isValid;
            else if (turnReady && Mathf.Abs(turn.x) >= 0.7f)
            {
                Turn(Mathf.Sign(turn.x) * snapDegrees);
                turnReady = false;
            }

            const float deadZone = 0.18f;
            return move.normalized * Mathf.InverseLerp(deadZone, 1f, move.magnitude);
        }

        void Turn(float degrees) { transform.RotateAround(head.position, Vector3.up, degrees); }

        void MoveAlongWalls(Vector3 displacement)
        {
            // Sweep to the first surface, then use the unused movement to slide along it.
            transform.position += Sweep(displacement, out var normal, out var remaining);
            if (remaining.sqrMagnitude < 0.000001f) return;
            var slide = Vector3.ProjectOnPlane(remaining, normal);
            transform.position += Sweep(slide, out _, out _);
        }

        Vector3 Sweep(Vector3 displacement, out Vector3 normal, out Vector3 remaining)
        {
            normal = Vector3.zero;
            remaining = Vector3.zero;
            float length = displacement.magnitude;
            if (length < 0.0001f) return Vector3.zero;

            const float radius = 0.24f;
            const float skin = 0.02f;
            var bottom = new Vector3(head.position.x, transform.position.y + radius + skin, head.position.z);
            var top = new Vector3(head.position.x, Mathf.Max(bottom.y, head.position.y - radius), head.position.z);
            var direction = displacement / length;
            if (!Physics.CapsuleCast(bottom, top, radius, direction, out var hit,
                length + skin, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                return displacement;

            normal = Vector3.ProjectOnPlane(hit.normal, Vector3.up).normalized;
            var step = direction * Mathf.Max(0, hit.distance - skin);
            if (normal.sqrMagnitude > 0.01f) remaining = displacement - step;
            return step;
        }
    }
}
