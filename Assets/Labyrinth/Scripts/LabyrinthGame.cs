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

        void Start() { Lives = startingLives; SetMovement(false); }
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
            playerRoot.RotateAround(head.position, Vector3.up, Mathf.DeltaAngle(head.eulerAngles.y, spawn.eulerAngles.y));
            Vector3 offset = spawn.position - head.position;
            offset.y = spawn.position.y - playerRoot.position.y;
            playerRoot.position += offset;
            if (controller) controller.enabled = true;
            Lives = startingLives;
            Elapsed = 0;
            nextDamage = 0;
            foreach (var beam in movingBeams) if (beam) beam.ResetForRun(head.position.y);
            State = RunState.Playing;
            SetMovement(true);
        }

        public void TakeDamage()
        {
            if (!IsPlaying || Time.time < nextDamage) return;
            nextDamage = Time.time + damageCooldown;
            Lives--;
            onDamage.Invoke();
            if (Lives <= 0) { State = RunState.Lost; SetMovement(false); onLose.Invoke(); }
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
