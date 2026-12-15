using UnityEngine;

namespace ReactifLimitant
{
    /// <summary>
    /// Controls an intact H2, O2, or bent H2O (104.5°) molecule, including grab state and smooth slot settling.
    /// </summary>
    [DisallowMultipleComponent]
    public class MoleculeController : MonoBehaviour
    {
        [Header("Species")]
        [SerializeField] private MoleculeSpecies species = MoleculeSpecies.H2;

        [Header("Structure")]
        [SerializeField] private AtomNode[] atoms;
        [SerializeField] private BondVisual[] bonds;
        [SerializeField] private Rigidbody body;
        [SerializeField] private Collider grabCollider;
        [SerializeField] private XRGrabAdapter grabAdapter;

        public MoleculeSpecies Species => species;
        public AtomNode[] Atoms => atoms;
        public BowlContainer CurrentBowl { get; private set; }
        public AssemblyPlateau CurrentPlateau { get; private set; }
        public bool IsGrabbed { get; private set; }
        public bool IsAnimating { get; private set; }

        private Vector3 _targetWorldPos;
        private Quaternion _targetWorldRot;
        private bool _hasTargetPose;
        private float _glideSpeed = 10f;
        private Vector3 _baseScale = Vector3.one;

        private void Awake()
        {
            if (body == null) body = GetComponent<Rigidbody>();
            if (grabCollider == null) grabCollider = GetComponent<Collider>();
            if (grabAdapter == null) grabAdapter = GetComponent<XRGrabAdapter>();
            if (atoms == null || atoms.Length == 0) atoms = GetComponentsInChildren<AtomNode>(true);
            if (bonds == null || bonds.Length == 0) bonds = GetComponentsInChildren<BondVisual>(true);
            _baseScale = transform.localScale;

            foreach (var atom in atoms)
            {
                if (atom != null) atom.ConfigureAsBoundAtom();
            }

            if (body != null)
            {
                body.isKinematic = true;
                body.useGravity = false;
            }
        }

        private void OnEnable()
        {
            if (grabAdapter != null)
            {
                grabAdapter.GrabStarted += HandleGrabStarted;
                grabAdapter.GrabEnded += HandleGrabEnded;
                grabAdapter.Activated += HandleActivated;
            }
        }

        private void OnDisable()
        {
            if (grabAdapter != null)
            {
                grabAdapter.GrabStarted -= HandleGrabStarted;
                grabAdapter.GrabEnded -= HandleGrabEnded;
                grabAdapter.Activated -= HandleActivated;
            }
        }

        public void InitializeReferences(MoleculeSpecies sp, AtomNode[] atomNodes, BondVisual[] bondVisuals, Rigidbody rb, Collider col, XRGrabAdapter adapter)
        {
            species = sp;
            atoms = atomNodes;
            bonds = bondVisuals;
            body = rb;
            grabCollider = col;
            grabAdapter = adapter;
        }

        public void AssignToBowl(BowlContainer bowl, Vector3 slotWorldPos, Quaternion slotWorldRot, bool instant = false)
        {
            CurrentBowl = bowl;
            CurrentPlateau = null;
            if (bowl != null) transform.SetParent(bowl.transform, true);

            if (instant)
            {
                transform.SetPositionAndRotation(slotWorldPos, slotWorldRot);
                _hasTargetPose = false;
            }
            else
            {
                GlideTo(slotWorldPos, slotWorldRot, 11f);
            }
        }

        public void AssignToPlateau(AssemblyPlateau plateau, Vector3 slotWorldPos, Quaternion slotWorldRot, bool instant = false)
        {
            CurrentPlateau = plateau;
            CurrentBowl = null;
            if (plateau != null) transform.SetParent(plateau.transform, true);

            if (instant)
            {
                transform.SetPositionAndRotation(slotWorldPos, slotWorldRot);
                _hasTargetPose = false;
            }
            else
            {
                GlideTo(slotWorldPos, slotWorldRot, 12f);
            }
        }

        public void SetGrabbable(bool canGrab)
        {
            if (grabCollider != null) grabCollider.enabled = canGrab;
            if (grabAdapter != null) grabAdapter.SetInteractableEnabled(canGrab);
        }

        public void SetAnimating(bool animating)
        {
            IsAnimating = animating;
            if (animating) _hasTargetPose = false;
        }

        public void GlideTo(Vector3 worldPos, Quaternion worldRot, float speed = 11f)
        {
            _targetWorldPos = worldPos;
            _targetWorldRot = worldRot;
            _glideSpeed = speed;
            _hasTargetPose = true;
        }

        public void BeginMouseGrab()
        {
            if (IsAnimating) return;
            IsGrabbed = true;
            _hasTargetPose = false;
            transform.localScale = _baseScale * 1.1f;
        }

        public void EndMouseGrab()
        {
            if (!IsGrabbed) return;
            IsGrabbed = false;
            transform.localScale = _baseScale;
            EvaluateDropDestination();
        }

        private void HandleGrabStarted()
        {
            BeginMouseGrab();
        }

        private void HandleGrabEnded()
        {
            EndMouseGrab();
        }

        private void HandleActivated()
        {
            // Trigger / Pinch-Activate while holding or touching on the plateau breaks bonds immediately
            if (CurrentPlateau != null && species != MoleculeSpecies.H2O)
            {
                IsGrabbed = false;
                transform.localScale = _baseScale;
                CurrentPlateau.DissociateMolecule(this);
            }
        }

        private void EvaluateDropDestination()
        {
            var rm = ReactionManager.Instance;
            if (rm == null) return;

            var plateau = rm.Plateau;
            if (species != MoleculeSpecies.H2O && plateau != null && plateau.IsWithinCaptureZone(transform.position))
            {
                if (CurrentBowl != null) CurrentBowl.RemoveMolecule(this);
                plateau.AcceptMolecule(this);
                return;
            }

            BowlContainer matchingBowl = rm.GetBowlForSpecies(species);
            if (matchingBowl != null && matchingBowl.IsWithinBowlZone(transform.position))
            {
                bool newlyPlacedWater = species == MoleculeSpecies.H2O && CurrentBowl != matchingBowl;
                if (species == MoleculeSpecies.H2O) plateau?.UnregisterPendingWater(this);
                if (CurrentPlateau != null) CurrentPlateau.RemoveIntactMolecule(this);
                if (CurrentBowl != null && CurrentBowl != matchingBowl) CurrentBowl.RemoveMolecule(this);
                matchingBowl.AddMolecule(this);
                if (newlyPlacedWater) rm.NotifyWaterPlacedManually(matchingBowl.transform.position);
                return;
            }

            // Return gracefully to previous container if dropped off-table
            if (CurrentPlateau != null)
            {
                CurrentPlateau.RefreshLayout();
            }
            else if (CurrentBowl != null)
            {
                CurrentBowl.RefreshLayout();
            }
            else if (species == MoleculeSpecies.H2O && plateau != null)
            {
                // Keep unplaced H2O on the plateau until the user drops it inside the H2O bowl.
                GlideTo(plateau.transform.position + Vector3.up * 0.085f, transform.rotation, 8f);
            }
            else if (matchingBowl != null)
            {
                matchingBowl.AddMolecule(this);
            }
        }

        private void Update()
        {
            if (IsGrabbed || IsAnimating || !_hasTargetPose) return;

            float dt = Time.deltaTime * _glideSpeed;
            transform.position = Vector3.Lerp(transform.position, _targetWorldPos, dt);
            transform.rotation = Quaternion.Slerp(transform.rotation, _targetWorldRot, dt);

            if (Vector3.SqrMagnitude(transform.position - _targetWorldPos) < 0.000004f)
            {
                transform.SetPositionAndRotation(_targetWorldPos, _targetWorldRot);
                _hasTargetPose = false;
            }
        }
    }
}
