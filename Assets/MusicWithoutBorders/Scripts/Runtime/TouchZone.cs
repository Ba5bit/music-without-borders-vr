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
}
