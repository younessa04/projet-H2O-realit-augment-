using UnityEngine;
using UnityEngine.XR;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.OpenXR;
using UnityEngine.XR.OpenXR.NativeTypes;
using MagicLeap.OpenXR.Features;

namespace ReactifLimitant
{
    /// <summary>
    /// Manages the Hybrid AR Passthrough <-> 3D Chemistry Lab transition:
    /// starts in Passthrough AR facing the glowing Lab Portal, enters the 3D Lab when crossing the portal or toggling UI,
    /// and lets the user return to Passthrough AR at any time.
    /// </summary>
    [DisallowMultipleComponent]
    public class LabEnvironmentController : MonoBehaviour
    {
        [Header("Environment Roots")]
        [SerializeField] private GameObject labRoomRoot;
        [SerializeField] private GameObject portalGateRoot;
        [SerializeField] private Transform portalThreshold;
        [SerializeField] private FloatingLabel portalLabel;

        [Header("XR & Camera")]
        [SerializeField] private Camera xrCamera;
        [SerializeField] private ARCameraManager arCameraManager;
        [SerializeField] private Transform xrOriginTransform;
        [SerializeField] private Color labBackgroundColor = new Color(0.055f, 0.085f, 0.135f, 1f);

        [Header("Systems")]
        [SerializeField] private ReactionFeedback feedback;
        [SerializeField] private ReactionManager reactionManager;

        [Header("Portal Crossing Settings")]
        [SerializeField] private float portalHalfWidth = 1.15f;
        [SerializeField] private float enterThresholdZ = 0.12f;
        [SerializeField] private float exitThresholdZ = -0.45f;
        [SerializeField] private float transitionCooldown = 1.0f;

        public bool IsInsideLab { get; private set; }

        private float _lastTransitionTime = -10f;
        private bool _wasInFront;
        private bool _wasPastThreshold;

        public void InitializeReferences(
            GameObject roomRoot,
            GameObject portalRoot,
            Transform threshold,
            FloatingLabel pLabel,
            Camera cam,
            ARCameraManager arCam,
            Transform xrOrigin,
            ReactionFeedback rxFeedback,
            ReactionManager manager)
        {
            labRoomRoot = roomRoot;
            portalGateRoot = portalRoot;
            portalThreshold = threshold;
            portalLabel = pLabel;
            xrCamera = cam;
            arCameraManager = arCam;
            xrOriginTransform = xrOrigin;
            feedback = rxFeedback;
            reactionManager = manager;
        }

        private void Start()
        {
            ApplyMode(insideLab: false, playSound: false);
        }

        private void Update()
        {
            if (portalThreshold == null) return;
            Transform tracker = xrCamera != null ? xrCamera.transform : xrOriginTransform;
            if (tracker == null) return;

            if (Time.unscaledTime - _lastTransitionTime < transitionCooldown) return;

            Vector3 local = portalThreshold.InverseTransformPoint(tracker.position);
            bool insideWidth = Mathf.Abs(local.x) <= portalHalfWidth && local.y >= -0.5f && local.y <= 3.2f;

            if (!IsInsideLab)
            {
                if (insideWidth && local.z >= enterThresholdZ && _wasInFront)
                {
                    EnterLab();
                }
                _wasInFront = insideWidth && local.z < enterThresholdZ;
            }
            else
            {
                if (insideWidth && local.z >= enterThresholdZ)
                {
                    _wasPastThreshold = true;
                }
                else if (_wasPastThreshold && insideWidth && local.z <= exitThresholdZ && local.z >= -1.15f)
                {
                    _wasPastThreshold = false;
                    EnterPassthroughAR();
                }
            }
        }

        public void ToggleLabMode()
        {
            if (IsInsideLab) EnterPassthroughAR();
            else EnterLab();
        }

        public void EnterLab()
        {
            if (IsInsideLab) return;
            _lastTransitionTime = Time.unscaledTime;
            _wasPastThreshold = false;
            ApplyMode(insideLab: true, playSound: true);
        }

        public void EnterPassthroughAR()
        {
            if (!IsInsideLab && Time.unscaledTime > 0.5f) return;
            _lastTransitionTime = Time.unscaledTime;
            ApplyMode(insideLab: false, playSound: true);
        }

        private void ApplyMode(bool insideLab, bool playSound)
        {
            IsInsideLab = insideLab;

            if (labRoomRoot != null)
                labRoomRoot.SetActive(insideLab);

            if (portalGateRoot != null)
                portalGateRoot.SetActive(true);

            if (portalLabel != null)
            {
                portalLabel.SetText(insideLab
                    ? "SORTIE -> MODE AR (ML2)\n(Traversez pour revenir dans votre salle)"
                    : "PORTAIL LABO CHIMIE 3D\n(Avancez aux manettes / ZQSD ou cliquez ici)");
            }

            if (xrCamera != null)
            {
                xrCamera.clearFlags = CameraClearFlags.SolidColor;
                xrCamera.backgroundColor = insideLab ? labBackgroundColor : new Color(0f, 0f, 0f, 0f);
            }

            ConfigureMagicLeapDimmer(insideLab);

            if (arCameraManager != null)
            {
                arCameraManager.enabled = !insideLab;
            }

            if (playSound && feedback != null)
                feedback.PlayLabTransition();

            reactionManager?.NotifyStateChanged();
        }

        private static void ConfigureMagicLeapDimmer(bool insideLab)
        {
            if (!XRSettings.isDeviceActive || OpenXRSettings.Instance == null) return;
            var renderExt = OpenXRSettings.Instance.GetFeature<MagicLeapRenderingExtensionsFeature>();
            if (renderExt == null || !renderExt.enabled) return;

            renderExt.BlendMode = XrEnvironmentBlendMode.AlphaBlend;
            renderExt.GlobalDimmerEnabled = insideLab;
            renderExt.GlobalDimmerValue = insideLab ? 1.0f : 0.0f;
        }
    }
}
