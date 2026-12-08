using UnityEngine;

namespace Labyrinth
{
    [RequireComponent(typeof(Collider))]
    public class HazardTrigger : MonoBehaviour
    {
        public PlayerHitbox.BodyPart acceptedParts = PlayerHitbox.BodyPart.Head;
        void Reset() { GetComponent<Collider>().isTrigger = true; }
        void OnTriggerEnter(Collider other) { Hit(other); }
        // Remaining inside a laser costs another life after the shared cooldown.
        void OnTriggerStay(Collider other) { Hit(other); }
        void Hit(Collider other)
        {
            var hitbox = other.GetComponent<PlayerHitbox>();
            if (hitbox && hitbox.game && (acceptedParts & hitbox.part) != 0) hitbox.game.TakeDamage();
        }
    }
}
