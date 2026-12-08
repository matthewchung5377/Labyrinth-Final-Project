using UnityEngine;
using UnityEngine.InputSystem;

namespace Labyrinth
{
    [RequireComponent(typeof(CharacterController))]
    public class DesktopPreviewPlayer : MonoBehaviour
    {
        public Transform head;
        public LabyrinthGame game;
        public float moveSpeed = 1.5f;
        CharacterController body;
        float pitch;
        public void PrepareForRun()
        {
            head.localPosition = new Vector3(0, 1.7f, 0);
            head.localRotation = Quaternion.identity;
            pitch = 0;
        }
        void Awake() { body = GetComponent<CharacterController>(); }
        void Update()
        {
            var keys = Keyboard.current;
            if (keys == null || !game || !game.IsPlaying) return;
            head.localPosition = new Vector3(0, keys.leftCtrlKey.isPressed ? 0.9f : 1.7f, 0);
            body.height = head.localPosition.y + 0.15f;
            body.center = Vector3.up * body.height * 0.5f;
            float x = (keys.dKey.isPressed ? 1 : 0) - (keys.aKey.isPressed ? 1 : 0);
            float z = (keys.wKey.isPressed ? 1 : 0) - (keys.sKey.isPressed ? 1 : 0);
            if (keys.qKey.wasPressedThisFrame) transform.Rotate(0, -30, 0);
            if (keys.eKey.wasPressedThisFrame) transform.Rotate(0, 30, 0);
            var mouse = Mouse.current;
            if (mouse != null && mouse.rightButton.isPressed)
            {
                var delta = mouse.delta.ReadValue() * 0.1f;
                transform.Rotate(0, delta.x, 0);
                pitch = Mathf.Clamp(pitch - delta.y, -75, 75);
                head.localRotation = Quaternion.Euler(pitch, 0, 0);
            }
            body.Move((transform.TransformDirection(Vector3.ClampMagnitude(new Vector3(x, 0, z), 1)) * moveSpeed + Vector3.down * 2) * Time.deltaTime);
        }
    }
}
