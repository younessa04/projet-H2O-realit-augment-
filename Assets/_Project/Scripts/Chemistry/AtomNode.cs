using System.Collections.Generic;
using UnityEngine;

namespace ReactifLimitant
{
    public enum AtomType
    {
        Hydrogen,
        Oxygen
    }

    public enum MoleculeSpecies
    {
        H2,
        O2,
        H2O
    }

    /// <summary>
    /// Represents a single atom (H or O), either bound inside a molecule or free on the assembly plateau.
    /// </summary>
    [DisallowMultipleComponent]
    public class AtomNode : MonoBehaviour
    {
        [Header("Chemistry")]
        [SerializeField] private AtomType atomType = AtomType.Hydrogen;

        [Header("References")]
        [SerializeField] private MeshRenderer sphereRenderer;
        [SerializeField] private Collider atomCollider;
        [SerializeField] private Rigidbody atomRigidbody;
        [SerializeField] private XRGrabAdapter grabAdapter;

        public AtomType Type => atomType;
        public bool IsFreeAtom { get; private set; }
        public bool IsGrabbed { get; private set; }
        public bool IsConsumed { get; private set; }
        public AssemblyPlateau OwnerPlateau { get; private set; }

        // Magnetic partial-assembly state (for O latching 1 H before the 2nd H arrives)
        public AtomNode LatchedOxygen { get; private set; }
        public List<AtomNode> LatchedHydrogens { get; } = new List<AtomNode>(2);

        public Vector3 TargetLocalPos => _hasTargetPose ? _targetLocalPos : transform.localPosition;

        private Vector3 _targetLocalPos;
        private bool _hasTargetPose;
        private float _glideSpeed = 10f;
        private Vector3 _baseScale = Vector3.one;

        private void Awake()
        {
            if (sphereRenderer == null) sphereRenderer = GetComponentInChildren<MeshRenderer>();
            if (atomCollider == null) atomCollider = GetComponent<Collider>();
            if (atomRigidbody == null) atomRigidbody = GetComponent<Rigidbody>();
            if (grabAdapter == null) grabAdapter = GetComponent<XRGrabAdapter>();
            _baseScale = transform.localScale;
        }

        private void OnEnable()
        {
            if (grabAdapter != null)
            {
                grabAdapter.GrabStarted += HandleGrabStarted;
                grabAdapter.GrabEnded += HandleGrabEnded;
            }
        }

        private void OnDisable()
        {
            if (grabAdapter != null)
            {
                grabAdapter.GrabStarted -= HandleGrabStarted;
                grabAdapter.GrabEnded -= HandleGrabEnded;
            }
        }

        public void ConfigureAsFreeAtom(AssemblyPlateau plateau, Vector3 localTargetPos)
        {
            OwnerPlateau = plateau;
            IsFreeAtom = true;
            IsConsumed = false;
            IsGrabbed = false;
            LatchedOxygen = null;
            LatchedHydrogens.Clear();

            if (atomCollider != null) atomCollider.enabled = true;
            if (atomRigidbody != null)
            {
                atomRigidbody.isKinematic = true;
                atomRigidbody.useGravity = false;
            }
            if (grabAdapter != null) grabAdapter.SetInteractableEnabled(true);

            SetLocalTarget(localTargetPos, 11f);
        }

        public void ConfigureAsBoundAtom()
        {
            OwnerPlateau = null;
            IsFreeAtom = false;
            IsConsumed = false;
            IsGrabbed = false;
            LatchedOxygen = null;
            LatchedHydrogens.Clear();

            if (grabAdapter != null) grabAdapter.SetInteractableEnabled(false);
            if (atomCollider != null) atomCollider.enabled = false;
            if (atomRigidbody != null)
            {
                atomRigidbody.isKinematic = true;
                atomRigidbody.useGravity = false;
            }
        }

        public void SetLocalTarget(Vector3 localPos, float speed = 10f)
        {
            _targetLocalPos = localPos;
            _glideSpeed = speed;
            _hasTargetPose = true;
        }

        public void MarkConsumed()
        {
            IsConsumed = true;
            _hasTargetPose = false;
            ClearLatches();
            if (grabAdapter != null) grabAdapter.SetInteractableEnabled(false);
            if (atomCollider != null) atomCollider.enabled = false;
        }

        public void ClearLatches()
        {
            if (LatchedOxygen != null)
            {
                LatchedOxygen.LatchedHydrogens.Remove(this);
                LatchedOxygen = null;
            }
            for (int i = LatchedHydrogens.Count - 1; i >= 0; i--)
            {
                if (LatchedHydrogens[i] != null)
                    LatchedHydrogens[i].LatchedOxygen = null;
            }
            LatchedHydrogens.Clear();
        }

        public void AttachHydrogenToOxygen(AtomNode oxygen)
        {
            if (atomType != AtomType.Hydrogen || oxygen == null || oxygen.Type != AtomType.Oxygen)
                return;
            if (LatchedOxygen == oxygen) return;

            ClearLatches();
            if (oxygen.LatchedHydrogens.Count >= 2) return;

            LatchedOxygen = oxygen;
            oxygen.LatchedHydrogens.Add(this);
        }

        public void BeginMouseGrab()
        {
            if (!IsFreeAtom || IsConsumed) return;
            IsGrabbed = true;
            _hasTargetPose = false;
            if (LatchedOxygen != null)
            {
                LatchedOxygen.LatchedHydrogens.Remove(this);
                LatchedOxygen = null;
            }
            transform.localScale = _baseScale * 1.12f;
        }

        public void EndMouseGrab()
        {
            if (!IsFreeAtom || IsConsumed) return;
            IsGrabbed = false;
            transform.localScale = _baseScale;
            if (OwnerPlateau != null)
                OwnerPlateau.OnFreeAtomReleased(this);
        }

        private void HandleGrabStarted()
        {
            BeginMouseGrab();
        }

        private void HandleGrabEnded()
        {
            EndMouseGrab();
        }

        private void Update()
        {
            if (!IsFreeAtom || IsConsumed || IsGrabbed) return;

            if (LatchedOxygen != null && !LatchedOxygen.IsConsumed)
            {
                int slot = LatchedOxygen.LatchedHydrogens.IndexOf(this);
                if (slot < 0) slot = 0;
                float sign = (slot == 0) ? -1f : 1f;
                // 104.5° water half-angle = 52.25° from -Y axis
                float halfRad = 52.25f * Mathf.Deg2Rad;
                Vector3 offset = new Vector3(
                    sign * Mathf.Sin(halfRad) * 0.044f,
                    -Mathf.Cos(halfRad) * 0.044f,
                    0f);
                transform.position = Vector3.Lerp(transform.position, LatchedOxygen.transform.position + offset, Time.deltaTime * 14f);
                return;
            }

            if (_hasTargetPose)
            {
                transform.localPosition = Vector3.Lerp(transform.localPosition, _targetLocalPos, Time.deltaTime * _glideSpeed);
                if (Vector3.SqrMagnitude(transform.localPosition - _targetLocalPos) < 0.000004f)
                {
                    transform.localPosition = _targetLocalPos;
                    _hasTargetPose = false;
                }
            }
        }

        public void SetHighlight(bool highlighted)
        {
            transform.localScale = highlighted ? _baseScale * 1.12f : _baseScale;
        }
    }
}
