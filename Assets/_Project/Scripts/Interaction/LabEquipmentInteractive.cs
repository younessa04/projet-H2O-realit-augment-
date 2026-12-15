using System.Collections;
using TMPro;
using UnityEngine;

namespace ReactifLimitant
{
    /// <summary>
    /// Makes 3D laboratory equipment (Spectrometer, Microscope, Electrolysis Column, Control Monitor, H2O Model)
    /// interactive: shows floating scientific details when nearby or clicked and triggers pulse/audio feedback.
    /// </summary>
    [DisallowMultipleComponent]
    public class LabEquipmentInteractive : MonoBehaviour
    {
        [Header("Scientific Content")]
        [SerializeField] private string equipmentTitle = "Équipement Scientifique";
        [SerializeField] private string[] facts = new[]
        {
            "Analyse moléculaire en cours : liaison covalente H-O-H à 104,5°."
        };

        [Header("Visuals & Feedback")]
        [SerializeField] private TextMeshPro floatingBadge;
        [SerializeField] private float revealDistance = 1.95f;

        private int _factIndex;
        private Vector3 _baseScale;
        private Coroutine _pulseCoroutine;

        public string EquipmentTitle => equipmentTitle;

        public void InitializeReferences(string title, string[] scientificFacts, TextMeshPro badge)
        {
            equipmentTitle = title;
            if (scientificFacts != null && scientificFacts.Length > 0)
                facts = scientificFacts;
            floatingBadge = badge;
        }

        private void Awake()
        {
            _baseScale = transform.localScale;
            if (floatingBadge != null)
                floatingBadge.text = $"<b>{equipmentTitle}</b>";
        }

        private void Update()
        {
            if (floatingBadge == null) return;
            Camera cam = Camera.main;
            if (cam == null) return;

            float dist = Vector3.Distance(transform.position, cam.transform.position);
            bool near = dist <= revealDistance;

            Vector3 toCam = floatingBadge.transform.position - cam.transform.position;
            toCam.y *= 0.25f;
            if (toCam.sqrMagnitude > 0.001f)
                floatingBadge.transform.rotation = Quaternion.LookRotation(toCam.normalized, Vector3.up);

            if (near && facts != null && facts.Length > 0)
            {
                string currentFact = facts[_factIndex % facts.Length];
                floatingBadge.text = $"<b>{equipmentTitle}</b>\n<color=#67E8F9>{currentFact}</color>\n<size=68%><color=#CBD5E1>[Clic / E : info suivante]</color></size>";
            }
            else
            {
                floatingBadge.text = $"<b>{equipmentTitle}</b>";
            }
        }

        public void Interact()
        {
            if (facts == null || facts.Length == 0) return;
            _factIndex = (_factIndex + 1) % facts.Length;
            string currentFact = facts[_factIndex];

            if (_pulseCoroutine != null) StopCoroutine(_pulseCoroutine);
            if (gameObject.activeInHierarchy) _pulseCoroutine = StartCoroutine(PulseRoutine());

            ReactionManager.Instance?.NotifyEquipmentInspected(equipmentTitle, currentFact);
        }

        private IEnumerator PulseRoutine()
        {
            float t = 0f;
            while (t < 0.28f)
            {
                t += Time.deltaTime;
                float s = 1f + Mathf.Sin((t / 0.28f) * Mathf.PI) * 0.07f;
                transform.localScale = _baseScale * s;
                yield return null;
            }
            transform.localScale = _baseScale;
        }
    }
}
