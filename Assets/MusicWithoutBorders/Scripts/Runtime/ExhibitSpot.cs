using UnityEngine;

namespace MusicWithoutBorders
{
    /// <summary>The spotlight over an exhibit: off from afar, fades up as the visitor walks closer. Keeps the number of realtime lights low on Quest.</summary>
    [RequireComponent(typeof(Light))]
    public class ExhibitSpot : MonoBehaviour
    {
        public Vector3 target;
        public float full = 8f;
        public float near = 2.4f, far = 4.6f;
        [Tooltip("How fast the light fades (per second)")] public float speed = 1.4f;
        Light _l;
        float _k;

        void Awake() { _l = GetComponent<Light>(); _l.enabled = false; }

        void Update()
        {
            var cam = Camera.main; if (!cam) return;
            var d = cam.transform.position - target; d.y = 0;
            float want = Mathf.SmoothStep(1f, 0f, Mathf.InverseLerp(near, far, d.magnitude));
            _k = Mathf.MoveTowards(_k, want, Time.deltaTime * speed);
            _l.enabled = _k > 0.01f;
            _l.intensity = full * _k;
        }
    }
}
