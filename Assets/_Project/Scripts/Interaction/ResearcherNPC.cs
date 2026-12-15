using TMPro;
using UnityEngine;

namespace ReactifLimitant
{
    /// <summary>
    /// Animates a stylized laboratory researcher (breathing, inspecting equipment, optional patrol,
    /// and showing a contextual scientific tip when the user approaches).
    /// </summary>
    [DisallowMultipleComponent]
    public class ResearcherNPC : MonoBehaviour
    {
        [Header("Identity")]
        [SerializeField] private string researcherName = "Dr. Youssef";
        [SerializeField] private string roleTitle = "Chimie Organique";
        [SerializeField, TextArea(2, 3)] private string tipText = "Approchez la paillasse centrale pour casser O=O et H-H !";
        [SerializeField] private string[] extraTips;

        [Header("Rig Parts")]
        [SerializeField] private Transform bodyRoot;
        [SerializeField] private Transform headTransform;
        [SerializeField] private Transform leftArmTransform;
        [SerializeField] private Transform rightArmTransform;
        [SerializeField] private Transform leftLegTransform;
        [SerializeField] private Transform rightLegTransform;
        [SerializeField] private TextMeshPro floatingBadge;

        [Header("Behavior")]
        [SerializeField] private bool enablePatrol;
        [SerializeField] private Vector3 patrolPointA;
        [SerializeField] private Vector3 patrolPointB;
        [SerializeField] private float patrolSpeed = 0.75f;
        [SerializeField] private float tipDistance = 2.6f;

        private Vector3 _baseBodyLocalPos;
        private Quaternion _baseHeadRot;
        private int _tipIndex;
        private float _greetTimer;

        public string ResearcherName => researcherName;

        public string CurrentTip
        {
            get
            {
                if (extraTips == null || extraTips.Length == 0) return tipText;
                int total = 1 + extraTips.Length;
                int idx = ((_tipIndex % total) + total) % total;
                return idx == 0 ? tipText : extraTips[idx - 1];
            }
        }

        public void SetExtraTips(string[] tips)
        {
            extraTips = tips;
        }

        public void Interact()
        {
            int total = 1 + (extraTips != null ? extraTips.Length : 0);
            if (total > 1) _tipIndex = (_tipIndex + 1) % total;
            _greetTimer = 1.6f;
            ReactionManager.Instance?.NotifyEquipmentInspected($"{researcherName} ({roleTitle})", $"« {CurrentTip} »");
        }
        private float _phaseOffset;
        private bool _goingToB = true;
        private float _pauseTimer;

        public void InitializeReferences(
            string npcName,
            string role,
            string tip,
            Transform body,
            Transform head,
            Transform leftArm,
            Transform rightArm,
            Transform leftLeg,
            Transform rightLeg,
            TextMeshPro badge,
            bool patrol = false,
            Vector3 pointA = default,
            Vector3 pointB = default)
        {
            researcherName = npcName;
            roleTitle = role;
            tipText = tip;
            bodyRoot = body;
            headTransform = head;
            leftArmTransform = leftArm;
            rightArmTransform = rightArm;
            leftLegTransform = leftLeg;
            rightLegTransform = rightLeg;
            floatingBadge = badge;
            enablePatrol = patrol;
            patrolPointA = pointA;
            patrolPointB = pointB;
        }

        private void Awake()
        {
            _phaseOffset = (transform.position.x * 1.7f + transform.position.z * 2.3f) % 6.28f;
            if (bodyRoot != null) _baseBodyLocalPos = bodyRoot.localPosition;
            if (headTransform != null) _baseHeadRot = headTransform.localRotation;
            if (floatingBadge != null) floatingBadge.text = $"<b>{researcherName}</b>\n<size=75%>{roleTitle}</size>";
        }

        private void Update()
        {
            float t = Time.time + _phaseOffset;
            bool isWalking = false;

            if (enablePatrol)
            {
                if (_pauseTimer > 0f)
                {
                    _pauseTimer -= Time.deltaTime;
                }
                else
                {
                    Vector3 target = _goingToB ? patrolPointB : patrolPointA;
                    Vector3 delta = target - transform.localPosition;
                    delta.y = 0f;
                    float dist = delta.magnitude;
                    if (dist < 0.08f)
                    {
                        _goingToB = !_goingToB;
                        _pauseTimer = 2.4f;
                    }
                    else
                    {
                        isWalking = true;
                        Vector3 dir = delta / dist;
                        transform.localPosition += dir * (patrolSpeed * Time.deltaTime);
                        Quaternion look = Quaternion.LookRotation(dir, Vector3.up);
                        transform.localRotation = Quaternion.Slerp(transform.localRotation, look, Time.deltaTime * 6f);
                    }
                }
            }

            // Gentle breathing / stride animation
            if (bodyRoot != null)
            {
                float bob = isWalking ? Mathf.Abs(Mathf.Sin(t * 6f)) * 0.025f : Mathf.Sin(t * 2.0f) * 0.008f;
                bodyRoot.localPosition = _baseBodyLocalPos + new Vector3(0f, bob, 0f);
            }

            if (isWalking)
            {
                float swing = Mathf.Sin(t * 6f) * 22f;
                if (leftLegTransform != null) leftLegTransform.localRotation = Quaternion.Euler(swing, 0f, 0f);
                if (rightLegTransform != null) rightLegTransform.localRotation = Quaternion.Euler(-swing, 0f, 0f);
                if (leftArmTransform != null) leftArmTransform.localRotation = Quaternion.Euler(-swing * 0.7f, 0f, 6f);
                if (rightArmTransform != null) rightArmTransform.localRotation = Quaternion.Euler(swing * 0.7f, 0f, -6f);
            }
            else
            {
                if (leftLegTransform != null) leftLegTransform.localRotation = Quaternion.identity;
                if (rightLegTransform != null) rightLegTransform.localRotation = Quaternion.identity;
                if (leftArmTransform != null)
                    leftArmTransform.localRotation = Quaternion.Euler(-32f + Mathf.Sin(t * 1.6f) * 4f, 12f, 8f);
                if (rightArmTransform != null)
                {
                    if (_greetTimer > 0f)
                    {
                        _greetTimer -= Time.deltaTime;
                        rightArmTransform.localRotation = Quaternion.Euler(-132f + Mathf.Sin(t * 14f) * 24f, 0f, -15f);
                    }
                    else
                    {
                        rightArmTransform.localRotation = Quaternion.Euler(-18f + Mathf.Cos(t * 1.4f) * 6f, -8f, -8f);
                    }
                }
            }

            // Look toward player camera & update badge when nearby
            Camera cam = Camera.main;
            if (cam != null)
            {
                float distToUser = Vector3.Distance(transform.position, cam.transform.position);
                bool userNear = distToUser <= tipDistance;

                if (headTransform != null)
                {
                    if (userNear && !isWalking)
                    {
                        Vector3 lookDir = cam.transform.position - headTransform.position;
                        lookDir.y *= 0.25f;
                        if (lookDir.sqrMagnitude > 0.01f)
                        {
                            Quaternion targetWorld = Quaternion.LookRotation(lookDir.normalized, Vector3.up);
                            headTransform.rotation = Quaternion.Slerp(headTransform.rotation, targetWorld, Time.deltaTime * 4f);
                        }
                    }
                    else
                    {
                        headTransform.localRotation = Quaternion.Slerp(
                            headTransform.localRotation,
                            _baseHeadRot * Quaternion.Euler(Mathf.Sin(t * 1.1f) * 4f, Mathf.Sin(t * 0.7f) * 14f, 0f),
                            Time.deltaTime * 3f);
                    }
                }

                if (floatingBadge != null)
                {
                    Vector3 toCam = floatingBadge.transform.position - cam.transform.position;
                    toCam.y *= 0.2f;
                    if (toCam.sqrMagnitude > 0.001f)
                        floatingBadge.transform.rotation = Quaternion.LookRotation(toCam.normalized, Vector3.up);

                    floatingBadge.text = userNear
                        ? $"<b>{researcherName}</b> ({roleTitle})\n<color=#7DD3FC>« {CurrentTip} »</color>\n<size=68%><color=#CBD5E1>[Clic / E : conseil suivant]</color></size>"
                        : $"<b>{researcherName}</b>\n<size=75%>{roleTitle}</size>";
                }
            }
        }
    }
}
