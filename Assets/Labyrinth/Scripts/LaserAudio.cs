using UnityEngine;

namespace Labyrinth
{
    [RequireComponent(typeof(AudioSource))]
    public sealed class LaserAudio : MonoBehaviour
    {
        public LabyrinthGame game;

        const float FadeSeconds = 0.12f;
        AudioSource emitter;
        float runVolume;

        void Awake()
        {
            emitter = GetComponent<AudioSource>();
            runVolume = emitter.volume;
            emitter.volume = 0f;
        }

        void Update()
        {
            if (!emitter || !emitter.isActiveAndEnabled || !emitter.clip || runVolume <= 0f) return;

            bool shouldPlay = game && game.IsPlaying;
            if (shouldPlay && !emitter.isPlaying) emitter.Play();

            float target = shouldPlay ? runVolume : 0f;
            float step = runVolume * Time.unscaledDeltaTime / FadeSeconds;
            emitter.volume = Mathf.MoveTowards(emitter.volume, target, step);
            if (!shouldPlay && emitter.isPlaying && emitter.volume == 0f) emitter.Stop();
        }

        void OnDisable()
        {
            if (!emitter) return;
            emitter.Stop();
            emitter.volume = 0f;
        }
    }
}
