using UnityEngine;

namespace Labyrinth
{
    [RequireComponent(typeof(Collider))]
    public class ExitTrigger : MonoBehaviour
    {
        void OnTriggerEnter(Collider other)
        {
            var hitbox = other.GetComponent<PlayerHitbox>();
            if (hitbox && hitbox.game && hitbox.part == PlayerHitbox.BodyPart.Head) hitbox.game.WinGame();
        }

        // A tracked head can enter while the game is paused and stay there on resume.
        void OnTriggerStay(Collider other) { OnTriggerEnter(other); }
    }
}
