using TMPro;
using UnityEngine;

namespace ReactifLimitant
{
    /// <summary>
    /// Displays a crisp 3D TextMeshPro label above bowls/plateau and smoothly faces the active camera.
    /// </summary>
    [DisallowMultipleComponent]
    public class FloatingLabel : MonoBehaviour
    {
        [SerializeField] private TextMeshPro textMesh;
        [SerializeField] private bool billboardToCamera = true;

        public void InitializeReferences(TextMeshPro tmp)
        {
            textMesh = tmp;
        }

        public void SetText(string value)
        {
            if (textMesh != null)
                textMesh.text = value;
        }

        public void SetAccentColor(Color color)
        {
            if (textMesh != null)
                textMesh.color = color;
        }

        private void LateUpdate()
        {
            if (!billboardToCamera) return;
            Camera cam = Camera.main;
            if (cam == null) return;

            Vector3 toCam = transform.position - cam.transform.position;
            toCam.y *= 0.35f;
            if (toCam.sqrMagnitude > 0.0001f)
            {
                transform.rotation = Quaternion.LookRotation(toCam.normalized, Vector3.up);
            }
        }
    }
}
