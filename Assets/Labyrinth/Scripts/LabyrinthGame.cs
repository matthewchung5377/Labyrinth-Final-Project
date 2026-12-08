using UnityEngine;
using UnityEngine.Events;

namespace Labyrinth
{
    public class LabyrinthGame : MonoBehaviour
    {
        public enum RunState { Ready, Playing, Paused, Won, Lost }
        [Min(1)] public int startingLives = 3;
        [Min(0)] public float damageCooldown = 1.5f;
        public Transform playerRoot;
        public Transform head;
        public Transform spawn;
        [Tooltip("Movement/turn providers only. Never add headset tracking here.")]
        public Behaviour[] locomotion = new Behaviour[0];
        public MovingBeam[] movingBeams = new MovingBeam[0];
        public UnityEvent onDamage = new UnityEvent();
        public UnityEvent onWin = new UnityEvent();
        public UnityEvent onLose = new UnityEvent();
        public RunState State { get; private set; }
        public int Lives { get; private set; }
        public float Elapsed { get; private set; }
        public bool IsPlaying => State == RunState.Playing;
        float nextDamage;

        void Awake()
        {
            Lives = Mathf.Max(1, startingLives);
            SetMovement(false);
        }

        void Update() { if (IsPlaying) Elapsed += Time.deltaTime; }

        // Hook these public methods to controller UI buttons when adding the XR rig.
        public void StartGame()
        {
            if (!playerRoot || !head || !spawn) { Debug.LogError("Assign playerRoot, head and spawn on LabyrinthGame.", this); return; }
            SetMovement(false);
            var preview = playerRoot.GetComponent<DesktopPreviewPlayer>();
            if (preview) preview.PrepareForRun();
            var controller = playerRoot.GetComponent<CharacterController>();
            if (controller) controller.enabled = false;
            var forward = Vector3.ProjectOnPlane(head.forward, Vector3.up);
            if (forward.sqrMagnitude < 0.001f) forward = playerRoot.forward;
            var turn = Vector3.SignedAngle(forward, spawn.forward, Vector3.up);
            playerRoot.RotateAround(head.position, Vector3.up, turn);
            Vector3 offset = spawn.position - head.position;
            offset.y = spawn.position.y - playerRoot.position.y;
            playerRoot.position += offset;
            if (controller) controller.enabled = true;
            Lives = Mathf.Max(1, startingLives);
            Elapsed = 0;
            nextDamage = 0;
            float headHeight = head.position.y - spawn.position.y;
            foreach (var beam in movingBeams)
                if (beam) beam.ResetForRun(headHeight >= 0.9f ? head.position.y : null);
            Physics.SyncTransforms();
            State = RunState.Playing;
            SetMovement(true);
        }

        public void TakeDamage()
        {
            if (!IsPlaying || Elapsed < nextDamage) return;
            nextDamage = Elapsed + damageCooldown;
            Lives = Mathf.Max(0, Lives - 1);
            bool lost = Lives == 0;
            if (lost)
            {
                State = RunState.Lost;
                SetMovement(false);
            }
            onDamage.Invoke();
            if (lost && State == RunState.Lost) onLose.Invoke();
        }

        public void TogglePause()
        {
            if (State == RunState.Playing) { State = RunState.Paused; SetMovement(false); }
            else if (State == RunState.Paused) { State = RunState.Playing; SetMovement(true); }
        }

        public void WinGame()
        {
            if (!IsPlaying) return;
            State = RunState.Won;
            SetMovement(false);
            onWin.Invoke();
        }

        void SetMovement(bool active)
        {
            foreach (var component in locomotion) if (component) component.enabled = active;
        }
    }
}
