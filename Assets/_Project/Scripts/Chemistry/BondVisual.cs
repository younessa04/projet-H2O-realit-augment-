using UnityEngine;

namespace ReactifLimitant
{
    /// <summary>
    /// Renders and dynamically aligns a single (H-H, O-H) or double (O=O) chemical bond between two atom transforms.
    /// </summary>
    [ExecuteAlways]
    [DisallowMultipleComponent]
    public class BondVisual : MonoBehaviour
    {
        [SerializeField] private Transform endpointA;
        [SerializeField] private Transform endpointB;
        [SerializeField] private Transform primaryCylinder;
        [SerializeField] private Transform secondaryCylinder;
        [SerializeField, Range(1, 2)] private int bondOrder = 1;
        [SerializeField] private float bondRadius = 0.0045f;
        [SerializeField] private float doubleBondOffset = 0.0075f;

        public int BondOrder => bondOrder;

        public void Initialize(Transform a, Transform b, int order, Transform primary, Transform secondary = null)
        {
            endpointA = a;
            endpointB = b;
            bondOrder = Mathf.Clamp(order, 1, 2);
            primaryCylinder = primary;
            secondaryCylinder = secondary;
            UpdateVisual();
        }

        private void LateUpdate()
        {
            UpdateVisual();
        }

        public void UpdateVisual()
        {
            if (endpointA == null || endpointB == null || primaryCylinder == null)
                return;

            Vector3 posA = endpointA.position;
            Vector3 posB = endpointB.position;
            Vector3 delta = posB - posA;
            float dist = delta.magnitude;
            if (dist < 0.0001f) return;

            Vector3 dir = delta / dist;
            Vector3 mid = (posA + posB) * 0.5f;
            Quaternion rot = Quaternion.FromToRotation(Vector3.up, dir);

            float diameter = bondRadius * 2f;
            float halfLen = dist * 0.5f;

            if (bondOrder == 2 && secondaryCylinder != null)
            {
                Vector3 perp = Vector3.Cross(dir, Vector3.forward);
                if (perp.sqrMagnitude < 0.001f)
                    perp = Vector3.Cross(dir, Vector3.up);
                perp.Normalize();

                primaryCylinder.gameObject.SetActive(true);
                secondaryCylinder.gameObject.SetActive(true);

                primaryCylinder.position = mid + perp * doubleBondOffset;
                primaryCylinder.rotation = rot;
                primaryCylinder.localScale = new Vector3(diameter * 0.85f, halfLen, diameter * 0.85f);

                secondaryCylinder.position = mid - perp * doubleBondOffset;
                secondaryCylinder.rotation = rot;
                secondaryCylinder.localScale = new Vector3(diameter * 0.85f, halfLen, diameter * 0.85f);
            }
            else
            {
                primaryCylinder.gameObject.SetActive(true);
                primaryCylinder.position = mid;
                primaryCylinder.rotation = rot;
                primaryCylinder.localScale = new Vector3(diameter, halfLen, diameter);

                if (secondaryCylinder != null)
                    secondaryCylinder.gameObject.SetActive(false);
            }
        }
    }
}
