using UnityEngine;

namespace Labyrinth
{
    // Only colliders carrying this component can trigger hazards or the exit.
    public class PlayerHitbox : MonoBehaviour
    {
        [System.Flags]
        public enum BodyPart { Head = 1, Hand = 2, Torso = 4, All = Head | Hand | Torso }
        public BodyPart part = BodyPart.Head;
        public LabyrinthGame game;
    }
}
