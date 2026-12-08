using UnityEngine;
using UnityEngine.XR;

namespace Labyrinth
{
    // Assign tracked controller/hand transforms after importing the XR rig.
    [DefaultExecutionOrder(1100)]
    public class BodyHitboxes : MonoBehaviour
    {
        public LabyrinthGame game;
        public Transform head;
        public Transform floorOrigin;
        public Transform leftHand;
        public Transform rightHand;
        public bool requireTrackedControllers;
        [Min(0.03f)] public float handRadius = 0.09f;
        [Min(0.05f)] public float torsoRadius = 0.18f;
        SphereCollider left, right;
        CapsuleCollider torso;
        Transform trackingSpace;

        void Start()
        {
            var rig = head ? head.GetComponentInParent<OVRCameraRig>() : null;
            trackingSpace = rig ? rig.trackingSpace : floorOrigin;
            left = Create("LeftHandHitbox", PlayerHitbox.BodyPart.Hand).AddComponent<SphereCollider>();
            right = Create("RightHandHitbox", PlayerHitbox.BodyPart.Hand).AddComponent<SphereCollider>();
            torso = Create("TorsoHitbox", PlayerHitbox.BodyPart.Torso).AddComponent<CapsuleCollider>();
            left.isTrigger = right.isTrigger = torso.isTrigger = true;
            torso.direction = 1;
            UpdateHitboxes();
        }

        GameObject Create(string name, PlayerHitbox.BodyPart part)
        {
            var obj = new GameObject(name);
            obj.transform.SetParent(transform, false);
            var body = obj.AddComponent<Rigidbody>(); body.isKinematic = true; body.useGravity = false;
            var hit = obj.AddComponent<PlayerHitbox>(); hit.game = game; hit.part = part;
            return obj;
        }

        void LateUpdate() { if (torso) UpdateHitboxes(); }
        void UpdateHitboxes()
        {
            UpdateHand(left, leftHand, XRNode.LeftHand);
            UpdateHand(right, rightHand, XRNode.RightHand);
            torso.enabled = head && floorOrigin;
            if (!torso.enabled) return;
            // Chest follows crouching/leaning. This is an estimate, not full body tracking.
            float top = Mathf.Max(floorOrigin.position.y + torsoRadius * 2, head.position.y - 0.22f);
            float bottom = Mathf.Max(floorOrigin.position.y, top - 0.65f);
            torso.radius = torsoRadius;
            torso.height = Mathf.Max(torsoRadius * 2, top - bottom);
            torso.transform.SetPositionAndRotation(new Vector3(head.position.x, top - torso.height * 0.5f, head.position.z), Quaternion.identity);
        }
        void UpdateHand(SphereCollider collider, Transform tracked, XRNode node)
        {
            bool available;
            Pose pose;
            if (requireTrackedControllers)
                available = new QuestController(node).TryGetGripPose(trackingSpace, out pose);
            else
            {
                available = tracked && tracked.gameObject.activeInHierarchy;
                pose = available ? new Pose(tracked.position, tracked.rotation) : default;
            }
            if (available)
            {
                collider.radius = handRadius;
                collider.transform.SetPositionAndRotation(pose.position, pose.rotation);
            }
            collider.enabled = available;
        }
        void OnDisable()
        {
            if (left) left.enabled = false;
            if (right) right.enabled = false;
            if (torso) torso.enabled = false;
        }
    }
}
