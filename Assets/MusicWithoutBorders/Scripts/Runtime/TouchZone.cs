using UnityEngine;

namespace MusicWithoutBorders
{
    /// <summary>
    /// Put on a separate mesh part (string, drum head, bronze drum star) with a trigger collider.
    /// When a controller (HandToucher) moves through it, it plays a note on the exhibit's ExhibitAudio
    /// and sends a haptic pulse to that hand. Harder hits play louder.
    /// </summary>
    public class TouchZone : MonoBehaviour
    {
        public ExhibitAudio target;
        [Tooltip("Pitch of this part, in semitones above the exhibit's base pitch")]
        public float semitones;
        public float cooldown = 0.12f;

        float _last = -10f;

        void Reset() { target = GetComponentInParent<ExhibitAudio>(); }

        void OnTriggerEnter(Collider other)
        {
            var hand = other.GetComponentInParent<HandToucher>();
            if (hand == null || target == null || Time.time - _last < cooldown) return;
            _last = Time.time;
            float vel = Mathf.Clamp(hand.Speed / 1.2f, 0.35f, 1f);
            target.PlayNote(semitones, vel);
            ExhibitAudio.Haptic(hand.isLeft, 0.25f + 0.5f * vel, 0.06f);
        }
    }

    /// <summary>Added to each controller by the scene builder: a small kinematic trigger sphere at the hand.</summary>
    [RequireComponent(typeof(Rigidbody))]
    public class HandToucher : MonoBehaviour
    {
        public bool isLeft;
        public float Speed { get; private set; }
        Vector3 _prev;

        void Awake()
        {
            var rb = GetComponent<Rigidbody>();
            rb.isKinematic = true;
            rb.useGravity = false;
            var sc = GetComponent<SphereCollider>();
            if (sc == null) sc = gameObject.AddComponent<SphereCollider>();
            sc.isTrigger = true;
            sc.radius = 0.035f;
            _prev = transform.position;
        }

        void Update()
        {
            Speed = Mathf.Lerp(Speed, (transform.position - _prev).magnitude / Mathf.Max(Time.deltaTime, 1e-4f), 0.5f);
            _prev = transform.position;
        }
    }
}
