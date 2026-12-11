using Unity.XR.CoreUtils;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Inputs.Simulation;

namespace MusicWithoutBorders
{
    /// <summary>
    /// Desktop play only (XR Interaction Simulator present): the simulator slides the head on its own, straight through walls.
    /// This takes each step of the simulated head, undoes it, and walks the whole rig there with a CharacterController instead,
    /// so walls, plinths and stands stop you. Also sets a normal walking speed. Does nothing with a real headset.
    /// </summary>
    [DefaultExecutionOrder(10000)]
    public class SimulatorBody : MonoBehaviour
    {
        [Tooltip("Simulator translate speed; the simulator multiplies it by 5, so 0.4 is about 2 m/s.")]
        public float speed = 0.4f;
        public float radius = 0.22f;

        XROrigin _origin;
        CharacterController _cc;
        XRInteractionSimulator _sim;
        Vector3 _last;
        bool _has;

        void Awake() => _origin = GetComponent<XROrigin>();

        void LateUpdate()
        {
            if (!_sim)
            {
                _sim = FindFirstObjectByType<XRInteractionSimulator>();
                if (!_sim) return;
                _sim.translateXSpeed = speed;
                _sim.translateZSpeed = speed;
                _has = false;
            }
            if (!_origin || !_origin.Camera || !_origin.CameraFloorOffsetObject) return;
            if (!_cc)
            {
                _cc = GetComponent<CharacterController>();
                if (!_cc) _cc = gameObject.AddComponent<CharacterController>();
                _cc.radius = radius; _cc.height = 1.6f; _cc.stepOffset = 0.25f; _cc.skinWidth = 0.02f; _cc.minMoveDistance = 0f;
            }
            var cam = _origin.Camera.transform;
            var offset = _origin.CameraFloorOffsetObject.transform;
            var local = cam.localPosition; local.y = 0f;
            if (!_has) { _last = local; _has = true; return; }
            var step = offset.TransformVector(local - _last); step.y = 0f;
            _last = local;
            if (step.sqrMagnitude < 1e-10f) return;

            // undo the head's free slide, then move the body to where the head wanted to go
            offset.position -= step;
            var head = transform.InverseTransformPoint(cam.position);
            _cc.center = new Vector3(head.x, _cc.height / 2f + _cc.skinWidth, head.z);
            _cc.Move(step);
        }
    }
}
