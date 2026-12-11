using UnityEngine;

namespace MusicWithoutBorders
{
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
