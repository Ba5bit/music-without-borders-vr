using UnityEngine;

namespace MusicWithoutBorders
{
    /// <summary>Turns a floating world-space label around its vertical axis so it always reads the right way round.</summary>
    public class FaceViewer : MonoBehaviour
    {
        void LateUpdate()
        {
            var cam = Camera.main;
            if (!cam) return;
            var d = transform.position - cam.transform.position;
            d.y = 0;
            if (d.sqrMagnitude > 1e-4f) transform.rotation = Quaternion.LookRotation(d, Vector3.up);
        }
    }
}
