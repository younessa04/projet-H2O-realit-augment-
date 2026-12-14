using UnityEngine;

namespace ReactifLimitant
{
    /// <summary>
    /// Gently rotates and bobs decorative holographic molecular models in the research center.
    /// </summary>
    [DisallowMultipleComponent]
    public class LabPropSpinner : MonoBehaviour
    {
        [SerializeField] private float rotationSpeedDegPerSec = 28f;
        [SerializeField] private float bobAmplitude = 0.025f;
        [SerializeField] private float bobFrequency = 1.6f;

        private Vector3 _baseLocalPos;

        private void Awake()
        {
            _baseLocalPos = transform.localPosition;
        }

        private void Update()
        {
            transform.Rotate(Vector3.up, rotationSpeedDegPerSec * Time.deltaTime, Space.Self);
            Vector3 p = _baseLocalPos;
            p.y += Mathf.Sin(Time.time * bobFrequency) * bobAmplitude;
            transform.localPosition = p;
        }
    }
}
