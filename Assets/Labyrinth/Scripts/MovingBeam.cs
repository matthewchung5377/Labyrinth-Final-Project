using UnityEngine;

namespace Labyrinth
{
    [RequireComponent(typeof(Rigidbody))]
    public class MovingBeam : MonoBehaviour
    {
        public LabyrinthGame game;
        public Transform pointA;
        public Transform pointB;
        [Min(0.05f)] public float speed = 1;
        [Min(0)] public float endpointPause = 0.75f;
        public bool calibrateHeight = true;
        public float belowStandingHead = 0.15f;
        Rigidbody body;
        AudioSource hum;
        float humVolume;
        Vector3 a, b;
        bool towardsB = true;
        float pause;

        void Awake()
        {
            body = GetComponent<Rigidbody>();
            body.isKinematic = true;
            body.useGravity = false;
            hum = GetComponent<AudioSource>();
            if (hum && hum.clip)
            {
                humVolume = hum.volume;
                hum.volume = 0;
            }
        }

        void Update()
        {
            if (!hum || !hum.clip) return;
            bool isRunning = game && game.IsPlaying;
            if (isRunning && !hum.isPlaying) hum.Play();

            float target = isRunning ? humVolume * (pause > 0 ? 0.25f : 1f) : 0f;
            hum.volume = Mathf.MoveTowards(hum.volume, target, 4f * Time.unscaledDeltaTime);
            if (!isRunning && hum.isPlaying && hum.volume == 0f) hum.Stop();
        }

        public void ResetForRun(float? standingHeadY)
        {
            if (!pointA || !pointB) { Debug.LogError("MovingBeam needs two stationary endpoint objects.", this); return; }
            a = pointA.position; b = pointB.position;
            if (calibrateHeight && standingHeadY.HasValue)
                a.y = b.y = standingHeadY.Value - belowStandingHead;
            body.position = a;
            transform.position = a;
            towardsB = true;
            pause = endpointPause;
        }

        void FixedUpdate()
        {
            if (!game || !game.IsPlaying || !pointA || !pointB) return;
            if (pause > 0) { pause -= Time.fixedDeltaTime; return; }
            Vector3 target = towardsB ? b : a;
            Vector3 next = Vector3.MoveTowards(body.position, target, speed * Time.fixedDeltaTime);
            body.MovePosition(next);
            if ((next - target).sqrMagnitude < 0.000001f) { towardsB = !towardsB; pause = endpointPause; }
        }
    }
}
