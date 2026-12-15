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

        [Header("Two-Handed Bond Breaking")]
        [SerializeField] private float twoHandBreakPullDelta = 0.075f;
        [SerializeField] private float twoHandAbsoluteBreakDistance = 0.22f;

        public MoleculeSpecies Species => species;
        public AtomNode[] Atoms => atoms;
        public XRGrabAdapter GrabAdapter => grabAdapter;
        public BowlContainer CurrentBowl { get; private set; }
        public AssemblyPlateau CurrentPlateau { get; private set; }
        public bool IsGrabbed { get; private set; }
        public bool IsAnimating { get; private set; }

        private Vector3 _targetWorldPos;
        private Quaternion _targetWorldRot;
        private bool _hasTargetPose;
        private float _glideSpeed = 10f;
        private Vector3 _baseScale = Vector3.one;
        private Vector3[] _initialAtomLocalPositions;
        private bool _isTwoHandPulling;
        private float _twoHandStartDist;
        private float _lastTensionHapticTime;
        private bool _suppressDropOnForceBreak;

        private void Awake()
        {
            if (body == null) body = GetComponent<Rigidbody>();
            if (grabCollider == null) grabCollider = GetComponent<Collider>();
            if (grabAdapter == null) grabAdapter = GetComponent<XRGrabAdapter>();
            if (atoms == null || atoms.Length == 0) atoms = GetComponentsInChildren<AtomNode>(true);
            if (bonds == null || bonds.Length == 0) bonds = GetComponentsInChildren<BondVisual>(true);
            _baseScale = transform.localScale;

            _initialAtomLocalPositions = new Vector3[atoms.Length];
            for (int i = 0; i < atoms.Length; i++)
            {
                if (atoms[i] != null)
                {
                    _initialAtomLocalPositions[i] = atoms[i].transform.localPosition;
                    atoms[i].ConfigureAsBoundAtom();
                }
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

        public void SuppressDropEvaluation()
        {
            _suppressDropOnForceBreak = true;
            IsGrabbed = false;
        }

        public void EndMouseGrab()
        {
            if (_suppressDropOnForceBreak)
            {
                _suppressDropOnForceBreak = false;
                IsGrabbed = false;
                return;
            }
            if (!IsGrabbed) return;
            IsGrabbed = false;
            ResetAtomStretch();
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
            if (!IsAnimating && species != MoleculeSpecies.H2O && grabAdapter != null && grabAdapter.SelectingCount >= 2)
            {
                UpdateTwoHandPullStretch();
                return;
            }

            if (_isTwoHandPulling)
            {
                ResetAtomStretch();
            }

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

        private void UpdateTwoHandPullStretch()
        {
            var i0 = grabAdapter.GetSelectingInteractor(0);
            var i1 = grabAdapter.GetSelectingInteractor(1);
            if (i0 == null || i1 == null) return;

            Vector3 p0 = grabAdapter.GetInteractorWorldPosition(i0);
            Vector3 p1 = grabAdapter.GetInteractorWorldPosition(i1);
            float curDist = Vector3.Distance(p0, p1);

            if (!_isTwoHandPulling)
            {
                _isTwoHandPulling = true;
                _twoHandStartDist = curDist;
            }

            float pullDelta = Mathf.Max(0f, curDist - _twoHandStartDist);
            float ratio = Mathf.Clamp01(pullDelta / Mathf.Max(0.02f, twoHandBreakPullDelta));

            if (atoms != null && _initialAtomLocalPositions != null && atoms.Length >= 2)
            {
                float stretchMult = 1f + ratio * 1.25f;
                Vector3 jitter = Random.insideUnitSphere * (0.0028f * ratio);
                if (atoms[0] != null) atoms[0].transform.localPosition = _initialAtomLocalPositions[0] * stretchMult + jitter;
                if (atoms[1] != null) atoms[1].transform.localPosition = _initialAtomLocalPositions[1] * stretchMult - jitter;
            }

            if (ratio > 0.15f && Time.unscaledTime - _lastTensionHapticTime > 0.065f)
            {
                _lastTensionHapticTime = Time.unscaledTime;
                grabAdapter.SendHapticsToSelecting(0.15f + ratio * 0.45f, 0.045f);
            }

            if (pullDelta >= twoHandBreakPullDelta || curDist >= twoHandAbsoluteBreakDistance)
            {
                ResetAtomStretch();
                var rm = ReactionManager.Instance;
                if (rm != null && rm.Plateau != null)
                {
                    rm.Plateau.DissociateMoleculeIntoHands(this, i0, i1, p0, p1);
                }
            }
        }

        private void ResetAtomStretch()
        {
            _isTwoHandPulling = false;
            if (atoms == null || _initialAtomLocalPositions == null) return;
            int n = Mathf.Min(atoms.Length, _initialAtomLocalPositions.Length);
            for (int i = 0; i < n; i++)
            {
                if (atoms[i] != null)
                    atoms[i].transform.localPosition = _initialAtomLocalPositions[i];
            }
        }
    }
}
