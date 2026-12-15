using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

namespace ReactifLimitant
{
    /// <summary>
    /// Central workbench where H2 and O2 molecules are dissociated into independent atoms and recombined into 104.5° H2O.
    /// </summary>
    [DisallowMultipleComponent]
    public class AssemblyPlateau : MonoBehaviour
    {
        [Header("Zone & Thresholds")]
        [SerializeField] private float captureRadius = 0.25f;
        [SerializeField] private float recombinationRadius = 0.11f;
        [SerializeField] private float plateauWorkHeight = 0.055f;
        [SerializeField] private float plateauHalfWidth = 0.175f;
        [SerializeField] private float plateauHalfDepth = 0.175f;
        [SerializeField] private float minAtomSeparation = 0.074f;
        [SerializeField] private float minWaterSeparation = 0.115f;

        [Header("Prefabs & Scene References")]
        [SerializeField] private AtomNode prefabAtomH;
        [SerializeField] private AtomNode prefabAtomO;
        [SerializeField] private MoleculeController prefabMoleculeH2O;
        [SerializeField] private ReactionManager reactionManager;
        [SerializeField] private ReactionFeedback feedback;
        [SerializeField] private FloatingLabel floatingLabel;
        [SerializeField] private Renderer plateauRimRenderer;

        private readonly List<MoleculeController> _intactMolecules = new List<MoleculeController>();
        private readonly List<AtomNode> _freeAtoms = new List<AtomNode>();
        private readonly List<MoleculeController> _formedWaterOnPlateau = new List<MoleculeController>();

        private Color _defaultRimColor = new Color(0.06f, 0.72f, 0.86f, 1f);
        private bool _recombinationGuard;

        public int IntactH2Count
        {
            get
            {
                int c = 0;
                foreach (var m in _intactMolecules) if (m != null && m.Species == MoleculeSpecies.H2) c++;
                return c;
            }
        }

        public int IntactO2Count
        {
            get
            {
                int c = 0;
                foreach (var m in _intactMolecules) if (m != null && m.Species == MoleculeSpecies.O2) c++;
                return c;
            }
        }

        public int FreeHCount
        {
            get
            {
                int c = 0;
                foreach (var a in _freeAtoms) if (a != null && !a.IsConsumed && a.Type == AtomType.Hydrogen) c++;
                return c;
            }
        }

        public int FreeOCount
        {
            get
            {
                int c = 0;
                foreach (var a in _freeAtoms) if (a != null && !a.IsConsumed && a.Type == AtomType.Oxygen) c++;
                return c;
            }
        }

        public int PendingH2OCount
        {
            get
            {
                int c = 0;
                foreach (var m in _formedWaterOnPlateau) if (m != null) c++;
                return c;
            }
        }

        public int TotalPlateauHAtoms => IntactH2Count * 2 + FreeHCount + PendingH2OCount * 2;
        public int TotalPlateauOAtoms => IntactO2Count * 2 + FreeOCount + PendingH2OCount;

        public void InitializeReferences(
            AtomNode atomHPrefab,
            AtomNode atomOPrefab,
            MoleculeController h2oPrefab,
            ReactionManager manager,
            ReactionFeedback rxFeedback,
            FloatingLabel label,
            Renderer rimRenderer)
        {
            prefabAtomH = atomHPrefab;
            prefabAtomO = atomOPrefab;
            prefabMoleculeH2O = h2oPrefab;
            reactionManager = manager;
            feedback = rxFeedback;
            floatingLabel = label;
            plateauRimRenderer = rimRenderer;
            if (plateauRimRenderer != null)
                _defaultRimColor = plateauRimRenderer.sharedMaterial != null ? plateauRimRenderer.sharedMaterial.color : _defaultRimColor;
            UpdateLabel();
        }

        private void Awake()
        {
            if (plateauRimRenderer != null && plateauRimRenderer.sharedMaterial != null)
                _defaultRimColor = plateauRimRenderer.sharedMaterial.color;
            UpdateLabel();
        }

        public bool IsWithinCaptureZone(Vector3 worldPos)
        {
            Vector2 delta = new Vector2(worldPos.x - transform.position.x, worldPos.z - transform.position.z);
            return delta.magnitude <= captureRadius && Mathf.Abs(worldPos.y - transform.position.y) <= 0.25f;
        }

        public void AcceptMolecule(MoleculeController mol, bool instant = false)
        {
            if (mol == null || mol.Species == MoleculeSpecies.H2O) return;
            if (!_intactMolecules.Contains(mol))
                _intactMolecules.Add(mol);

            mol.SetGrabbable(true);
            RefreshLayout(instant);
            OrganizeUnlatchedFreeAtoms();
            if (feedback != null) feedback.PlaySoftTick();
            UpdateLabel();
            reactionManager?.NotifyStateChanged();
        }

        public bool RemoveIntactMolecule(MoleculeController mol)
        {
            bool removed = _intactMolecules.Remove(mol);
            if (removed)
            {
                RefreshLayout(false);
                UpdateLabel();
                reactionManager?.NotifyStateChanged();
            }
            return removed;
        }

        public void RefreshLayout(bool instant = false)
        {
            for (int i = _intactMolecules.Count - 1; i >= 0; i--)
            {
                if (_intactMolecules[i] == null) _intactMolecules.RemoveAt(i);
            }

            int count = _intactMolecules.Count;
            for (int i = 0; i < count; i++)
            {
                MoleculeController mol = _intactMolecules[i];
                if (mol.IsGrabbed || mol.IsAnimating) continue;

                int cols = Mathf.Min(3, count);
                int row = i / 3;
                int col = i % 3;
                float x = (cols == 1) ? 0f : (col - (cols - 1) * 0.5f) * 0.132f;
                float z = -0.095f + row * 0.105f;
                Vector3 clamped = ClampToPlateau(new Vector3(x, plateauWorkHeight, z));
                Vector3 target = transform.TransformPoint(clamped);
                mol.AssignToPlateau(this, target, transform.rotation, instant);
            }
        }

        public int DissociateAllOnPlateau()
        {
            if (_intactMolecules.Count == 0) return 0;

            List<MoleculeController> copy = new List<MoleculeController>(_intactMolecules);
            int broken = 0;
            foreach (MoleculeController mol in copy)
            {
                if (mol != null && DissociateMolecule(mol))
                    broken++;
            }
            return broken;
        }

        public bool DissociateMolecule(MoleculeController mol)
        {
            if (mol == null || mol.Species == MoleculeSpecies.H2O) return false;

            _intactMolecules.Remove(mol);
            Vector3 centerWorld = mol.transform.position;
            Vector3 centerLocal = transform.InverseTransformPoint(centerWorld);
            centerLocal.y = plateauWorkHeight;

            AtomNode prefabToSpawn = (mol.Species == MoleculeSpecies.H2) ? prefabAtomH : prefabAtomO;
            if (prefabToSpawn == null) return false;

            Vector3 targetA = FindClearLocalPosition(centerLocal + new Vector3(-0.052f, 0f, 0.015f), minAtomSeparation, 0.095f, minWaterSeparation);
            AtomNode a1 = Instantiate(prefabToSpawn, transform);
            a1.transform.position = centerWorld + transform.TransformVector(new Vector3(-0.024f, 0f, 0f));
            a1.ConfigureAsFreeAtom(this, targetA);
            _freeAtoms.Add(a1);

            Vector3 targetB = FindClearLocalPosition(centerLocal + new Vector3(0.052f, 0f, -0.015f), minAtomSeparation, 0.095f, minWaterSeparation, a1);
            AtomNode a2 = Instantiate(prefabToSpawn, transform);
            a2.transform.position = centerWorld + transform.TransformVector(new Vector3(0.024f, 0f, 0f));
            a2.ConfigureAsFreeAtom(this, targetB);
            _freeAtoms.Add(a2);

            if (Application.isPlaying) Destroy(mol.gameObject);
            else DestroyImmediate(mol.gameObject);

            if (feedback != null)
            {
                feedback.PlayBondBreak(centerWorld);
                feedback.FlashRenderer(plateauRimRenderer, new Color(1f, 0.55f, 0.15f, 1f), _defaultRimColor, 0.28f);
            }

            OrganizeUnlatchedFreeAtoms();
            UpdateLabel();
            TryAutoRecombineNearbyAtoms();
            reactionManager?.NotifyStateChanged();
            return true;
        }

        /// <summary>
        /// Two-handed pull-apart dissociation: splits H2 or O2 directly into the user's left and right hands!
        /// </summary>
        public bool DissociateMoleculeIntoHands(
            MoleculeController mol,
            IXRSelectInteractor hand0,
            IXRSelectInteractor hand1,
            Vector3 handPos0,
            Vector3 handPos1)
        {
            if (mol == null || mol.Species == MoleculeSpecies.H2O) return false;

            _intactMolecules.Remove(mol);
            if (mol.CurrentBowl != null)
                mol.CurrentBowl.RemoveMolecule(mol);

            AtomNode prefabToSpawn = (mol.Species == MoleculeSpecies.H2) ? prefabAtomH : prefabAtomO;
            if (prefabToSpawn == null) return false;

            Vector3 centerWorld = mol.transform.position;

            // Match each hand to the closest atom end of the molecule so hands don't cross
            IXRSelectInteractor handForA1 = hand0;
            IXRSelectInteractor handForA2 = hand1;
            Vector3 posForA1 = handPos0;
            Vector3 posForA2 = handPos1;

            if (mol.Atoms != null && mol.Atoms.Length >= 2 && mol.Atoms[0] != null && mol.Atoms[1] != null)
            {
                float d0ToAtom0 = Vector3.SqrMagnitude(handPos0 - mol.Atoms[0].transform.position);
                float d1ToAtom0 = Vector3.SqrMagnitude(handPos1 - mol.Atoms[0].transform.position);
                if (d1ToAtom0 < d0ToAtom0)
                {
                    handForA1 = hand1;
                    handForA2 = hand0;
                    posForA1 = handPos1;
                    posForA2 = handPos0;
                }
            }

            mol.SuppressDropEvaluation();
            mol.GrabAdapter?.ForceReleaseAll();

            Vector3 centerLocal = ClampToPlateau(transform.InverseTransformPoint(centerWorld));
            Vector3 fallbackA = FindClearLocalPosition(centerLocal + new Vector3(-0.055f, 0f, 0f), minAtomSeparation, 0.095f, minWaterSeparation);
            AtomNode a1 = Instantiate(prefabToSpawn, transform);
            a1.transform.position = posForA1;
            a1.ConfigureAsFreeAtom(this, fallbackA);
            _freeAtoms.Add(a1);

            Vector3 fallbackB = FindClearLocalPosition(centerLocal + new Vector3(0.055f, 0f, 0f), minAtomSeparation, 0.095f, minWaterSeparation, a1);
            AtomNode a2 = Instantiate(prefabToSpawn, transform);
            a2.transform.position = posForA2;
            a2.ConfigureAsFreeAtom(this, fallbackB);
            _freeAtoms.Add(a2);

            if (Application.isPlaying) Destroy(mol.gameObject);
            else DestroyImmediate(mol.gameObject);

            XRGrabAdapter.SendHaptics(handForA1, 0.85f, 0.14f);
            XRGrabAdapter.SendHaptics(handForA2, 0.85f, 0.14f);

            XRGrabAdapter.ForceSelect(handForA1, a1.GrabAdapter);
            XRGrabAdapter.ForceSelect(handForA2, a2.GrabAdapter);

            if (feedback != null)
            {
                feedback.PlayBondBreak(centerWorld);
                feedback.FlashRenderer(plateauRimRenderer, new Color(1f, 0.55f, 0.15f, 1f), _defaultRimColor, 0.28f);
            }

            UpdateLabel();
            reactionManager?.NotifyStateChanged();
            return true;
        }

        public void CheckLiveMagneticSnap(AtomNode movedAtom)
        {
            if (movedAtom == null || movedAtom.IsConsumed || _recombinationGuard) return;

            if (movedAtom.Type == AtomType.Hydrogen)
            {
                if (movedAtom.LatchedOxygen != null) return;

                AtomNode nearestO = FindNearestFreeOxygen(movedAtom.transform.position, recombinationRadius);
                if (nearestO != null)
                {
                    if (nearestO.LatchedHydrogens.Count == 0)
                    {
                        // First H brought to O (e.g. O in left hand + H in right hand) -> snap & bond into O-H!
                        movedAtom.GrabAdapter?.SendHapticsToSelecting(0.6f, 0.09f);
                        nearestO.GrabAdapter?.SendHapticsToSelecting(0.6f, 0.09f);
                        movedAtom.ForceReleaseWithoutDropCallback();
                        movedAtom.AttachHydrogenToOxygen(nearestO);
                        feedback?.PlaySoftTick();
                    }
                    else
                    {
                        // Second H touches O-H -> complete 104.5° H2O synthesis!
                        TryAutoRecombineAroundOxygen(nearestO, movedAtom);
                    }
                }
            }
            else if (movedAtom.Type == AtomType.Oxygen)
            {
                if (movedAtom.LatchedHydrogens.Count >= 2)
                {
                    TryAutoRecombineAroundOxygen(movedAtom);
                    return;
                }

                AtomNode nearbyH = FindNearestUnlatchedHydrogen(movedAtom.transform.position, recombinationRadius);
                if (nearbyH != null)
                {
                    if (movedAtom.LatchedHydrogens.Count == 0)
                    {
                        nearbyH.GrabAdapter?.SendHapticsToSelecting(0.6f, 0.09f);
                        movedAtom.GrabAdapter?.SendHapticsToSelecting(0.6f, 0.09f);
                        nearbyH.ForceReleaseWithoutDropCallback();
                        nearbyH.AttachHydrogenToOxygen(movedAtom);
                        feedback?.PlaySoftTick();
                    }
                    else
                    {
                        TryAutoRecombineAroundOxygen(movedAtom, nearbyH);
                    }
                }
            }
        }

        private AtomNode FindNearestUnlatchedHydrogen(Vector3 pos, float maxDist)
        {
            AtomNode best = null;
            float bestDist = maxDist;
            foreach (AtomNode a in _freeAtoms)
            {
                if (a == null || a.IsConsumed || a.Type != AtomType.Hydrogen || a.LatchedOxygen != null) continue;
                float d = Vector3.Distance(pos, a.transform.position);
                if (d <= bestDist)
                {
                    bestDist = d;
                    best = a;
                }
            }
            return best;
        }

        public void OnFreeAtomReleased(AtomNode atom)
        {
            if (atom == null || atom.IsConsumed) return;

            // Clamp back onto plateau if dropped outside and place at non-overlapping spot
            Vector3 localPos = transform.InverseTransformPoint(atom.transform.position);
            localPos.y = plateauWorkHeight;
            localPos = ClampToPlateau(localPos);

            if (atom.Type == AtomType.Hydrogen)
            {
                AtomNode nearestO = FindNearestFreeOxygen(atom.transform.position, recombinationRadius);
                if (nearestO != null)
                {
                    if (nearestO.LatchedHydrogens.Count < 2)
                    {
                        atom.AttachHydrogenToOxygen(nearestO);
                        Vector3 oLocal = GetAtomLocalPose(nearestO);
                        float side = (nearestO.LatchedHydrogens.Count == 1) ? -1f : 1f;
                        Vector3 bondedLocal = ClampToPlateau(oLocal + new Vector3(side * 0.048f, 0f, 0.022f));
                        atom.SetLocalTarget(bondedLocal, 14f);
                        feedback?.PlaySoftTick();
                    }
                    TryAutoRecombineAroundOxygen(nearestO);
                    return;
                }
            }
            else if (atom.Type == AtomType.Oxygen)
            {
                Vector3 clearO = FindClearLocalPosition(localPos, minAtomSeparation, 0.095f, minWaterSeparation, atom);
                atom.SetLocalTarget(clearO, 14f);
                TryAutoRecombineAroundOxygen(atom);
                OrganizeUnlatchedFreeAtoms();
                return;
            }

            Vector3 clearLocal = FindClearLocalPosition(localPos, minAtomSeparation, 0.095f, minWaterSeparation, atom);
            atom.SetLocalTarget(clearLocal, 14f);
            TryAutoRecombineNearbyAtoms();
            OrganizeUnlatchedFreeAtoms();
        }

        public bool TryAutoRecombineNearbyAtoms()
        {
            for (int i = 0; i < _freeAtoms.Count; i++)
            {
                AtomNode o = _freeAtoms[i];
                if (o == null || o.IsConsumed || o.Type != AtomType.Oxygen) continue;
                if (TryAutoRecombineAroundOxygen(o)) return true;
            }
            return false;
        }

        private bool TryAutoRecombineAroundOxygen(AtomNode oxygen, AtomNode extraHydrogen = null)
        {
            if (oxygen == null || oxygen.IsConsumed || _recombinationGuard) return false;

            List<AtomNode> candidates = new List<AtomNode>(2);
            foreach (AtomNode latched in oxygen.LatchedHydrogens)
            {
                if (latched != null && !latched.IsConsumed && !candidates.Contains(latched))
                    candidates.Add(latched);
            }

            if (extraHydrogen != null && !extraHydrogen.IsConsumed && extraHydrogen.Type == AtomType.Hydrogen && !candidates.Contains(extraHydrogen))
            {
                if (Vector3.Distance(extraHydrogen.transform.position, oxygen.transform.position) <= recombinationRadius)
                    candidates.Add(extraHydrogen);
            }

            if (candidates.Count < 2)
            {
                foreach (AtomNode atom in _freeAtoms)
                {
                    if (atom == null || atom.IsConsumed || atom.Type != AtomType.Hydrogen) continue;
                    if (candidates.Contains(atom)) continue;
                    if (Vector3.Distance(atom.transform.position, oxygen.transform.position) <= recombinationRadius)
                    {
                        candidates.Add(atom);
                        if (candidates.Count == 2) break;
                    }
                }
            }

            if (candidates.Count < 2) return false;

            SynthesizeWaterMolecule(oxygen, candidates[0], candidates[1]);
            return true;
        }

        public MoleculeController SynthesizeWaterMolecule(AtomNode oxygen, AtomNode h1, AtomNode h2)
        {
            if (oxygen == null || h1 == null || h2 == null || prefabMoleculeH2O == null)
                return null;

            _recombinationGuard = true;

            IXRSelectInteractor holdingHand = GetPrimaryHoldingHand(oxygen)
                ?? GetPrimaryHoldingHand(h2)
                ?? GetPrimaryHoldingHand(h1);

            oxygen.GrabAdapter?.SendHapticsToSelecting(0.85f, 0.16f);
            h1.GrabAdapter?.SendHapticsToSelecting(0.85f, 0.16f);
            h2.GrabAdapter?.SendHapticsToSelecting(0.85f, 0.16f);

            oxygen.ForceReleaseWithoutDropCallback();
            h1.ForceReleaseWithoutDropCallback();
            h2.ForceReleaseWithoutDropCallback();

            Vector3 spawnPos = oxygen.transform.position;
            Quaternion spawnRot = holdingHand != null ? oxygen.transform.rotation : transform.rotation;
            bool autoFly = reactionManager != null && reactionManager.IsAutoBatchRunning;
            if (!autoFly && holdingHand == null)
            {
                Vector3 spawnLocal = transform.InverseTransformPoint(spawnPos);
                spawnLocal.y = plateauWorkHeight;
                spawnLocal.z = Mathf.Max(spawnLocal.z, 0.045f);
                Vector3 clearWaterLocal = FindClearLocalPosition(spawnLocal, 0.088f, 0.105f, minWaterSeparation);
                spawnPos = transform.TransformPoint(clearWaterLocal);
            }

            oxygen.MarkConsumed();
            h1.MarkConsumed();
            h2.MarkConsumed();

            _freeAtoms.Remove(oxygen);
            _freeAtoms.Remove(h1);
            _freeAtoms.Remove(h2);

            if (Application.isPlaying)
            {
                Destroy(oxygen.gameObject);
                Destroy(h1.gameObject);
                Destroy(h2.gameObject);
            }
            else
            {
                DestroyImmediate(oxygen.gameObject);
                DestroyImmediate(h1.gameObject);
                DestroyImmediate(h2.gameObject);
            }

            MoleculeController water = Instantiate(prefabMoleculeH2O, spawnPos, spawnRot);
            water.SetGrabbable(!autoFly);
            if (!autoFly)
            {
                water.transform.SetParent(transform, true);
                if (!_formedWaterOnPlateau.Contains(water))
                    _formedWaterOnPlateau.Add(water);
                AttachPendingWaterBadge(water);

                if (holdingHand != null)
                {
                    XRGrabAdapter.ForceSelect(holdingHand, water.GrabAdapter);
                }
            }

            if (feedback != null)
            {
                feedback.PlayMoleculeFormed(spawnPos);
                feedback.FlashRenderer(plateauRimRenderer, new Color(0.15f, 0.95f, 0.72f, 1f), _defaultRimColor, 0.35f);
            }

            _recombinationGuard = false;
            UpdateLabel();
            reactionManager?.OnWaterMoleculeFormed(water);
            return water;
        }

        public void UnregisterPendingWater(MoleculeController water)
        {
            if (water != null && _formedWaterOnPlateau.Remove(water))
            {
                Transform badge = water.transform.Find("PendingH2OBadge");
                if (badge != null)
                {
                    badge.gameObject.SetActive(false);
                    Destroy(badge.gameObject);
                }
                UpdateLabel();
                reactionManager?.NotifyStateChanged();
            }
        }

        private static void AttachPendingWaterBadge(MoleculeController water)
        {
            if (water == null || water.transform.Find("PendingH2OBadge") != null) return;

            var badgeGo = new GameObject("PendingH2OBadge");
            badgeGo.transform.SetParent(water.transform, false);
            badgeGo.transform.localPosition = new Vector3(0f, 0.11f, 0f);

            var tmp = badgeGo.AddComponent<TMPro.TextMeshPro>();
            tmp.text = "H<sub>2</sub>O (104.5°)\n<size=78%>Déposez -> Bol Produits</size>";
            tmp.fontSize = 0.24f;
            tmp.alignment = TMPro.TextAlignmentOptions.Center;
            tmp.color = new Color(0.28f, 0.96f, 0.84f, 1f);
            tmp.rectTransform.sizeDelta = new Vector2(0.32f, 0.12f);

            var fl = badgeGo.AddComponent<FloatingLabel>();
            fl.InitializeReferences(tmp);
            fl.SetAccentColor(new Color(0.28f, 0.96f, 0.84f, 1f));
        }

        /// <summary>
        /// Programmatic recombination helper used by Auto Batch demonstration.
        /// </summary>
        public bool TrySynthesizeOneWaterFromFreeAtoms()
        {
            AtomNode oxygen = null;
            AtomNode h1 = null;
            AtomNode h2 = null;

            foreach (AtomNode a in _freeAtoms)
            {
                if (a == null || a.IsConsumed) continue;
                if (a.Type == AtomType.Oxygen && oxygen == null) oxygen = a;
                else if (a.Type == AtomType.Hydrogen)
                {
                    if (h1 == null) h1 = a;
                    else if (h2 == null) h2 = a;
                }
            }

            if (oxygen == null || h1 == null || h2 == null) return false;
            SynthesizeWaterMolecule(oxygen, h1, h2);
            return true;
        }

        public void ClearAll()
        {
            for (int i = _intactMolecules.Count - 1; i >= 0; i--)
            {
                if (_intactMolecules[i] != null)
                {
                    if (Application.isPlaying) Destroy(_intactMolecules[i].gameObject);
                    else DestroyImmediate(_intactMolecules[i].gameObject);
                }
            }
            _intactMolecules.Clear();

            for (int i = _freeAtoms.Count - 1; i >= 0; i--)
            {
                if (_freeAtoms[i] != null)
                {
                    if (Application.isPlaying) Destroy(_freeAtoms[i].gameObject);
                    else DestroyImmediate(_freeAtoms[i].gameObject);
                }
            }
            _freeAtoms.Clear();

            for (int i = _formedWaterOnPlateau.Count - 1; i >= 0; i--)
            {
                if (_formedWaterOnPlateau[i] != null)
                {
                    if (Application.isPlaying) Destroy(_formedWaterOnPlateau[i].gameObject);
                    else DestroyImmediate(_formedWaterOnPlateau[i].gameObject);
                }
            }
            _formedWaterOnPlateau.Clear();

            UpdateLabel();
        }

        private static IXRSelectInteractor GetPrimaryHoldingHand(AtomNode atom)
        {
            if (atom == null || atom.GrabAdapter == null || atom.GrabAdapter.SelectingCount == 0)
                return null;
            return atom.GrabAdapter.GetSelectingInteractor(0);
        }

        private AtomNode FindNearestFreeOxygen(Vector3 pos, float maxDist)
        {
            AtomNode best = null;
            float bestDist = maxDist;
            foreach (AtomNode a in _freeAtoms)
            {
                if (a == null || a.IsConsumed || a.Type != AtomType.Oxygen) continue;
                float d = Vector3.Distance(pos, a.transform.position);
                if (d <= bestDist)
                {
                    bestDist = d;
                    best = a;
                }
            }
            return best;
        }

        public void ConfigureZoneBounds(float newCaptureRadius, float halfW, float halfD)
        {
            captureRadius = newCaptureRadius;
            plateauHalfWidth = halfW;
            plateauHalfDepth = halfD;
        }

        private Vector3 ClampToPlateau(Vector3 localPos)
        {
            float maxR = Mathf.Min(plateauHalfWidth, plateauHalfDepth);
            Vector2 xz = new Vector2(localPos.x, localPos.z);
            if (xz.magnitude > maxR) xz = xz.normalized * maxR;
            return new Vector3(xz.x, plateauWorkHeight, xz.y);
        }

        private Vector3 GetAtomLocalPose(AtomNode atom)
        {
            Vector3 lp = atom.TargetLocalPos;
            lp.y = plateauWorkHeight;
            return lp;
        }

        private bool IsLocalSpotClear(Vector3 candidate, float atomMinDist, float molMinDist, float waterMinDist, AtomNode ignoreA = null, AtomNode ignoreB = null)
        {
            foreach (AtomNode other in _freeAtoms)
            {
                if (other == null || other.IsConsumed || other == ignoreA || other == ignoreB) continue;
                Vector3 ol = GetAtomLocalPose(other);
                if (Vector2.Distance(new Vector2(candidate.x, candidate.z), new Vector2(ol.x, ol.z)) < atomMinDist)
                    return false;
            }

            foreach (MoleculeController mol in _intactMolecules)
            {
                if (mol == null) continue;
                Vector3 ml = transform.InverseTransformPoint(mol.transform.position);
                if (Vector2.Distance(new Vector2(candidate.x, candidate.z), new Vector2(ml.x, ml.z)) < molMinDist)
                    return false;
            }

            foreach (MoleculeController w in _formedWaterOnPlateau)
            {
                if (w == null) continue;
                Vector3 wl = transform.InverseTransformPoint(w.transform.position);
                if (Vector2.Distance(new Vector2(candidate.x, candidate.z), new Vector2(wl.x, wl.z)) < waterMinDist)
                    return false;
            }

            return true;
        }

        private Vector3 FindClearLocalPosition(Vector3 preferredLocal, float atomMinDist, float molMinDist, float waterMinDist, AtomNode ignoreA = null, AtomNode ignoreB = null)
        {
            Vector3 clamped = ClampToPlateau(preferredLocal);
            if (IsLocalSpotClear(clamped, atomMinDist, molMinDist, waterMinDist, ignoreA, ignoreB))
                return clamped;

            Vector3 bestSpot = clamped;
            float bestDistSq = float.MaxValue;
            const float step = 0.026f;

            for (float z = -plateauHalfDepth; z <= plateauHalfDepth + 0.001f; z += step)
            {
                for (float x = -plateauHalfWidth; x <= plateauHalfWidth + 0.001f; x += step)
                {
                    Vector3 candidate = new Vector3(x, plateauWorkHeight, z);
                    if (!IsLocalSpotClear(candidate, atomMinDist, molMinDist, waterMinDist, ignoreA, ignoreB))
                        continue;

                    float dSq = (candidate.x - clamped.x) * (candidate.x - clamped.x) + (candidate.z - clamped.z) * (candidate.z - clamped.z);
                    if (dSq < bestDistSq)
                    {
                        bestDistSq = dSq;
                        bestSpot = candidate;
                    }
                }
            }

            if (bestDistSq < float.MaxValue)
                return bestSpot;

            // Fallback with relaxed spacing if plateau is very crowded
            return FindClearLocalPositionRelaxed(clamped, atomMinDist * 0.72f, ignoreA, ignoreB);
        }

        private Vector3 FindClearLocalPositionRelaxed(Vector3 clamped, float relaxedAtomDist, AtomNode ignoreA, AtomNode ignoreB)
        {
            Vector3 bestSpot = clamped;
            float bestMinSep = -1f;
            const float step = 0.032f;

            for (float z = -plateauHalfDepth; z <= plateauHalfDepth + 0.001f; z += step)
            {
                for (float x = -plateauHalfWidth; x <= plateauHalfWidth + 0.001f; x += step)
                {
                    float minSep = float.MaxValue;
                    foreach (AtomNode other in _freeAtoms)
                    {
                        if (other == null || other.IsConsumed || other == ignoreA || other == ignoreB) continue;
                        Vector3 ol = GetAtomLocalPose(other);
                        float d = Vector2.Distance(new Vector2(x, z), new Vector2(ol.x, ol.z));
                        if (d < minSep) minSep = d;
                    }
                    if (minSep >= relaxedAtomDist && minSep > bestMinSep)
                    {
                        bestMinSep = minSep;
                        bestSpot = new Vector3(x, plateauWorkHeight, z);
                    }
                }
            }
            return bestSpot;
        }

        private void OrganizeUnlatchedFreeAtoms()
        {
            for (int i = 0; i < _freeAtoms.Count; i++)
            {
                AtomNode a = _freeAtoms[i];
                if (a == null || a.IsConsumed || a.IsGrabbed || a.LatchedOxygen != null) continue;

                Vector3 cur = GetAtomLocalPose(a);
                if (!IsLocalSpotClear(cur, minAtomSeparation * 0.92f, 0.105f, minWaterSeparation * 0.92f, a))
                {
                    Vector3 clear = FindClearLocalPosition(cur, minAtomSeparation, 0.112f, minWaterSeparation, a);
                    a.SetLocalTarget(clear, 13f);
                }
            }
        }

        public void UpdateLabel()
        {
            if (floatingLabel == null) return;
            string extra = PendingH2OCount > 0 ? $"\nH<sub>2</sub>O à déposer : {PendingH2OCount}" : string.Empty;
            floatingLabel.SetText($"Plateau Central\nH<sub>2</sub>: {IntactH2Count} | O<sub>2</sub>: {IntactO2Count}\nAtomes: {FreeHCount} H, {FreeOCount} O{extra}");
        }
    }
}
