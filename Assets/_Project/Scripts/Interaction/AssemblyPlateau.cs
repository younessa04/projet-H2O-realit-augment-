using System.Collections.Generic;
using UnityEngine;

namespace ReactifLimitant
{
    /// <summary>
    /// Central workbench where H2 and O2 molecules are dissociated into independent atoms and recombined into 104.5° H2O.
    /// </summary>
    [DisallowMultipleComponent]
    public class AssemblyPlateau : MonoBehaviour
    {
        [Header("Zone & Thresholds")]
        [SerializeField] private float captureRadius = 0.21f;
        [SerializeField] private float recombinationRadius = 0.095f;
        [SerializeField] private float plateauWorkHeight = 0.055f;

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

        public int TotalPlateauHAtoms => IntactH2Count * 2 + FreeHCount;
        public int TotalPlateauOAtoms => IntactO2Count * 2 + FreeOCount;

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

            for (int i = 0; i < _intactMolecules.Count; i++)
            {
                MoleculeController mol = _intactMolecules[i];
                if (mol.IsGrabbed || mol.IsAnimating) continue;

                float x = ((i % 3) - 1) * 0.085f;
                float z = -0.05f + (i / 3) * 0.07f;
                Vector3 target = transform.TransformPoint(new Vector3(x, plateauWorkHeight, z));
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

            Vector3 offsetA = new Vector3(-0.042f, 0f, 0.015f);
            Vector3 offsetB = new Vector3(0.042f, 0f, -0.015f);

            AtomNode a1 = Instantiate(prefabToSpawn, transform);
            a1.transform.position = centerWorld + transform.TransformVector(new Vector3(-0.018f, 0f, 0f));
            a1.ConfigureAsFreeAtom(this, ClampToPlateau(centerLocal + offsetA));

            AtomNode a2 = Instantiate(prefabToSpawn, transform);
            a2.transform.position = centerWorld + transform.TransformVector(new Vector3(0.018f, 0f, 0f));
            a2.ConfigureAsFreeAtom(this, ClampToPlateau(centerLocal + offsetB));

            _freeAtoms.Add(a1);
            _freeAtoms.Add(a2);

            if (Application.isPlaying) Destroy(mol.gameObject);
            else DestroyImmediate(mol.gameObject);

            if (feedback != null)
            {
                feedback.PlayBondBreak(centerWorld);
                feedback.FlashRenderer(plateauRimRenderer, new Color(1f, 0.55f, 0.15f, 1f), _defaultRimColor, 0.28f);
            }

            UpdateLabel();
            TryAutoRecombineNearbyAtoms();
            reactionManager?.NotifyStateChanged();
            return true;
        }

        public void CheckLiveMagneticSnap(AtomNode movedAtom)
        {
            if (movedAtom == null || movedAtom.IsConsumed || _recombinationGuard) return;

            if (movedAtom.Type == AtomType.Hydrogen)
            {
                AtomNode nearestO = FindNearestFreeOxygen(movedAtom.transform.position, recombinationRadius);
                if (nearestO != null)
                {
                    if (nearestO.LatchedHydrogens.Count >= 1)
                    {
                        // A second H approaches an O that already latched 1 H -> try complete H2O!
                        TryAutoRecombineAroundOxygen(nearestO, movedAtom);
                    }
                }
            }
            else if (movedAtom.Type == AtomType.Oxygen)
            {
                TryAutoRecombineAroundOxygen(movedAtom);
            }
        }

        public void OnFreeAtomReleased(AtomNode atom)
        {
            if (atom == null || atom.IsConsumed) return;

            // Clamp back onto plateau if dropped outside
            Vector3 localPos = transform.InverseTransformPoint(atom.transform.position);
            localPos.y = plateauWorkHeight;
            atom.SetLocalTarget(ClampToPlateau(localPos), 12f);

            if (atom.Type == AtomType.Hydrogen)
            {
                AtomNode nearestO = FindNearestFreeOxygen(atom.transform.position, recombinationRadius);
                if (nearestO != null)
                {
                    if (nearestO.LatchedHydrogens.Count < 2)
                    {
                        atom.AttachHydrogenToOxygen(nearestO);
                        feedback?.PlaySoftTick();
                    }
                    TryAutoRecombineAroundOxygen(nearestO);
                    return;
                }
            }
            else if (atom.Type == AtomType.Oxygen)
            {
                TryAutoRecombineAroundOxygen(atom);
                return;
            }

            TryAutoRecombineNearbyAtoms();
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

            Vector3 spawnPos = oxygen.transform.position;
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

            MoleculeController water = Instantiate(prefabMoleculeH2O, spawnPos, transform.rotation);
            water.SetGrabbable(false);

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
            UpdateLabel();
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

        private Vector3 ClampToPlateau(Vector3 localPos)
        {
            float maxR = captureRadius * 0.72f;
            Vector2 xz = new Vector2(localPos.x, localPos.z);
            if (xz.magnitude > maxR) xz = xz.normalized * maxR;
            return new Vector3(xz.x, plateauWorkHeight, xz.y);
        }

        public void UpdateLabel()
        {
            if (floatingLabel == null) return;
            floatingLabel.SetText($"Plateau Central\nH<sub>2</sub>: {IntactH2Count} | O<sub>2</sub>: {IntactO2Count}\nAtomes: {FreeHCount} H, {FreeOCount} O");
        }
    }
}
