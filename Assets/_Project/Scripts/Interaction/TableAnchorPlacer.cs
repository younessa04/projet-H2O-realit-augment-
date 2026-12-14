using UnityEngine;
using UnityEngine.XR;

namespace ReactifLimitant
{
    /// <summary>
    /// Places and recenters the tabletop lab at table height in Quest 3 Passthrough AR or frames it cleanly in Editor Play Mode.
    /// </summary>
    [DisallowMultipleComponent]
    public class TableAnchorPlacer : MonoBehaviour
    {
        [Header("Scene References")]
        [SerializeField] private Transform tabletopLabRoot;
        [SerializeField] private Transform headCameraTransform;
        [SerializeField] private Transform xrOriginTransform;

        [Header("Default Tabletop & Entry Pose")]
        [SerializeField] private Vector3 defaultLabPosition = new Vector3(0f, 0.75f, 0.55f);
        [SerializeField] private float distanceInFrontOfUser = 0.55f;
        [SerializeField] private float verticalOffsetFromHead = -0.40f;
        [SerializeField] private Vector3 entryRigPosition = new Vector3(0f, 0f, -2.05f);

        [Header("Editor Desktop View")]
        [SerializeField] private float editorEyeHeight = 1.55f;
        [SerializeField] private float editorWorkbenchEyeHeight = 1.22f;
        [SerializeField] private Vector3 editorCameraEuler = new Vector3(8f, 0f, 0f);
        [SerializeField] private Vector3 editorWorkbenchRigPos = new Vector3(0f, 0f, -0.02f);

        public void InitializeReferences(Transform labRoot, Transform headCam, Transform xrOrigin)
        {
            tabletopLabRoot = labRoot;
            headCameraTransform = headCam;
            xrOriginTransform = xrOrigin;
        }

        private void Start()
        {
            if (tabletopLabRoot != null)
                tabletopLabRoot.SetPositionAndRotation(defaultLabPosition, Quaternion.identity);

            if (xrOriginTransform != null)
                xrOriginTransform.SetPositionAndRotation(entryRigPosition, Quaternion.identity);

            if (!XRSettings.isDeviceActive)
            {
                SetupDesktopPreviewPose(keepEntryPosition: true);
            }
        }

        public void SetupDesktopPreviewPose(bool keepEntryPosition = false)
        {
            if (tabletopLabRoot != null)
                tabletopLabRoot.SetPositionAndRotation(defaultLabPosition, Quaternion.identity);

            if (xrOriginTransform != null)
                xrOriginTransform.SetPositionAndRotation(keepEntryPosition ? entryRigPosition : editorWorkbenchRigPos, Quaternion.identity);

            if (headCameraTransform != null)
            {
                // Preserve exact world eye height regardless of XROrigin CameraOffset (0 in Floor vs 1.36 in Device)
                Vector3 camPos = headCameraTransform.position;
                camPos.x = xrOriginTransform != null ? xrOriginTransform.position.x : 0f;
                camPos.y = keepEntryPosition ? editorEyeHeight : editorWorkbenchEyeHeight;
                camPos.z = xrOriginTransform != null ? xrOriginTransform.position.z : (keepEntryPosition ? entryRigPosition.z : editorWorkbenchRigPos.z);
                headCameraTransform.position = camPos;
                headCameraTransform.localRotation = Quaternion.Euler(keepEntryPosition ? editorCameraEuler : new Vector3(24f, 0f, 0f));
            }
        }

        public void RecenterOnUserTable()
        {
            if (tabletopLabRoot == null) return;

            if (!XRSettings.isDeviceActive || headCameraTransform == null)
            {
                // Snap directly to the reaction workbench in Editor Play Mode
                SetupDesktopPreviewPose(keepEntryPosition: false);
                return;
            }

            var env = ReactionManager.Instance != null ? ReactionManager.Instance.LabEnvironment : null;
            if (env != null && env.IsInsideLab && xrOriginTransform != null)
            {
                // Inside 3D Lab: bring the user comfortably in front of the central chemistry workbench
                xrOriginTransform.SetPositionAndRotation(editorWorkbenchRigPos, Quaternion.identity);
                return;
            }

            Vector3 flatForward = headCameraTransform.forward;
            flatForward.y = 0f;
            if (flatForward.sqrMagnitude < 0.001f) flatForward = Vector3.forward;
            flatForward.Normalize();

            Vector3 targetPos = headCameraTransform.position + flatForward * distanceInFrontOfUser;
            targetPos.y = Mathf.Clamp(headCameraTransform.position.y + verticalOffsetFromHead, 0.55f, 1.05f);

            Quaternion targetRot = Quaternion.LookRotation(flatForward, Vector3.up);
            tabletopLabRoot.SetPositionAndRotation(targetPos, targetRot);
        }
    }
}
