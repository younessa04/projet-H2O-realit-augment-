using System.Collections.Generic;
using UnityEngine;

namespace ReactifLimitant
{
    /// <summary>
    /// Manages a transparent tabletop bowl (H2, O2, or H2O products) and arranges molecules cleanly inside it.
    /// </summary>
    [DisallowMultipleComponent]
    public class BowlContainer : MonoBehaviour
    {
        [Header("Configuration")]
        [SerializeField] private MoleculeSpecies acceptedSpecies = MoleculeSpecies.H2;
        [SerializeField] private bool isProductBowl;
        [SerializeField] private string bowlTitle = "Bol";
        [SerializeField] private float captureRadius = 0.18f;
        [SerializeField] private float slotRingRadius = 0.082f;
        [SerializeField] private float baseSlotHeight = 0.036f;

        [Header("References")]
        [SerializeField] private Transform slotsRoot;
        [SerializeField] private FloatingLabel floatingLabel;
        [SerializeField] private Renderer rimHighlightRenderer;

        private readonly List<MoleculeController> _molecules = new List<MoleculeController>();

        public MoleculeSpecies AcceptedSpecies => acceptedSpecies;
        public bool IsProductBowl => isProductBowl;
        public int Count => _molecules.Count;
        public IReadOnlyList<MoleculeController> Molecules => _molecules;

        public void InitializeReferences(MoleculeSpecies species, bool productBowl, string title, Transform root, FloatingLabel label, Renderer rimRenderer = null)
        {
            acceptedSpecies = species;
            isProductBowl = productBowl;
            bowlTitle = title;
            slotsRoot = root;
            floatingLabel = label;
            rimHighlightRenderer = rimRenderer;
            UpdateLabel();
        }

        private void Awake()
        {
            if (slotsRoot == null) slotsRoot = transform;
            AdoptExistingSceneMolecules();
            UpdateLabel();
        }

        public void AdoptExistingSceneMolecules()
        {
            _molecules.Clear();
            MoleculeController[] found = GetComponentsInChildren<MoleculeController>(true);
            foreach (MoleculeController mol in found)
            {
                if (mol != null && mol.Species == acceptedSpecies && !_molecules.Contains(mol))
                {
                    _molecules.Add(mol);
                    mol.SetGrabbable(!isProductBowl);
                }
            }
            RefreshLayout(instant: true);
        }

        public bool IsWithinBowlZone(Vector3 worldPos)
        {
            Vector3 center = slotsRoot != null ? slotsRoot.position : transform.position;
            Vector2 delta = new Vector2(worldPos.x - center.x, worldPos.z - center.z);
            return delta.magnitude <= captureRadius && Mathf.Abs(worldPos.y - center.y) <= 0.25f;
        }

        public void AddMolecule(MoleculeController mol, bool instant = false)
        {
            if (mol == null) return;
            if (!_molecules.Contains(mol))
                _molecules.Add(mol);

            mol.SetGrabbable(!isProductBowl);
            RefreshLayout(instant);
            UpdateLabel();
        }

        public bool RemoveMolecule(MoleculeController mol)
        {
            if (mol == null) return false;
            bool removed = _molecules.Remove(mol);
            if (removed)
            {
                RefreshLayout(false);
                UpdateLabel();
            }
            return removed;
        }

        public MoleculeController TakeOne()
        {
            if (_molecules.Count == 0) return null;
            int idx = _molecules.Count - 1;
            MoleculeController mol = _molecules[idx];
            _molecules.RemoveAt(idx);
            UpdateLabel();
            return mol;
        }

        public void ClearAll()
        {
            for (int i = _molecules.Count - 1; i >= 0; i--)
            {
                if (_molecules[i] != null)
                {
                    if (Application.isPlaying) Destroy(_molecules[i].gameObject);
                    else DestroyImmediate(_molecules[i].gameObject);
                }
            }
            _molecules.Clear();
            UpdateLabel();
        }

        public Vector3 GetNextSlotWorldPosition()
        {
            return ComputeSlotWorldPosition(_molecules.Count);
        }

        public void RefreshLayout(bool instant = false)
        {
            for (int i = _molecules.Count - 1; i >= 0; i--)
            {
                if (_molecules[i] == null) _molecules.RemoveAt(i);
            }

            for (int i = 0; i < _molecules.Count; i++)
            {
                MoleculeController mol = _molecules[i];
                if (mol.IsGrabbed || mol.IsAnimating) continue;

                Vector3 slotPos = ComputeSlotWorldPosition(i);
                Quaternion slotRot = ComputeSlotWorldRotation(i);
                mol.AssignToBowl(this, slotPos, slotRot, instant);
            }
            UpdateLabel();
        }

        private Vector3 ComputeSlotWorldPosition(int index)
        {
            Transform anchor = slotsRoot != null ? slotsRoot : transform;
            int count = Mathf.Max(1, _molecules.Count);
            int layer = index / 6;
            int indexInLayer = index % 6;
            float y = baseSlotHeight + layer * 0.074f;

            Vector3 localOffset;
            if (indexInLayer == 0 && layer == 0 && count == 1)
            {
                localOffset = new Vector3(0f, y, 0f);
            }
            else if (layer == 0 && count <= 4)
            {
                int ringCount = Mathf.Max(2, count);
                float angle = (indexInLayer / (float)ringCount) * Mathf.PI * 2f + Mathf.PI * 0.25f;
                float r = slotRingRadius * (count == 2 ? 0.72f : 0.90f);
                localOffset = new Vector3(Mathf.Cos(angle) * r, y, Mathf.Sin(angle) * r);
            }
            else if (indexInLayer == 0)
            {
                localOffset = new Vector3(0f, y, 0f);
            }
            else
            {
                float angle = ((indexInLayer - 1) / 5f) * Mathf.PI * 2f + layer * 0.45f;
                float r = slotRingRadius * (layer == 0 ? 1.0f : 0.78f);
                localOffset = new Vector3(Mathf.Cos(angle) * r, y, Mathf.Sin(angle) * r);
            }
            return anchor.TransformPoint(localOffset);
        }

        private Quaternion ComputeSlotWorldRotation(int index)
        {
            Transform anchor = slotsRoot != null ? slotsRoot : transform;
            int count = Mathf.Max(1, _molecules.Count);
            int layer = index / 6;
            int indexInLayer = index % 6;

            float yawDeg;
            if (layer == 0 && count <= 4)
            {
                int ringCount = Mathf.Max(2, count);
                float angleDeg = (indexInLayer / (float)ringCount) * 360f + 45f;
                yawDeg = -angleDeg + 90f; // Local X axis tangent to ring in XZ plane
            }
            else if (indexInLayer == 0)
            {
                yawDeg = 0f;
            }
            else
            {
                float angleDeg = ((indexInLayer - 1) / 5f) * 360f + layer * 26f;
                yawDeg = -angleDeg + 90f; // Local X axis tangent to outer ring
            }

            return anchor.rotation * Quaternion.Euler(0f, yawDeg, 0f);
        }

        public void ConfigureSpacing(float newCaptureRadius, float newSlotRingRadius)
        {
            captureRadius = newCaptureRadius;
            slotRingRadius = newSlotRingRadius;
            RefreshLayout(true);
        }

        public void UpdateLabel(string statusSuffix = null)
        {
            if (floatingLabel == null) return;
            string text = string.IsNullOrEmpty(statusSuffix)
                ? $"{bowlTitle}\n<b>{_molecules.Count}</b>"
                : $"{bowlTitle}\n<b>{_molecules.Count}</b> ({statusSuffix})";
            floatingLabel.SetText(text);
        }
    }
}
