using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.XR;

namespace ReactifLimitant
{
    /// <summary>
    /// Allows testing the complete AR/VR chemistry lab in Unity Editor Play Mode using Mouse + Keyboard:
    /// - Left-drag moves molecules/atoms across the tabletop plane; clicking a molecule on the plateau breaks its bond.
    /// - Clicking the Lab Portal doorway toggles Passthrough AR <-> 3D Lab.
    /// - WASD / ZQSD / Arrow keys walk through the portal and around the lab; Right-drag looks around.
    /// </summary>
    [DisallowMultipleComponent]
    public class MouseDragFallback : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private Camera targetCamera;
        [SerializeField] private Transform tabletopRoot;
        [SerializeField] private Transform xrOriginTransform;
        [SerializeField] private CharacterController characterController;

        [Header("Interaction Settings")]
        [SerializeField] private float dragHeightAboveTable = 0.085f;
        [SerializeField] private float clickDurationThreshold = 0.28f;
        [SerializeField] private float clickPixelThreshold = 10f;
        [SerializeField] private float lookSensitivity = 0.22f;
        [SerializeField] private float walkSpeed = 2.0f;

        private MoleculeController _draggedMolecule;
        private AtomNode _draggedAtom;
        private Plane _dragPlane;
        private Vector3 _dragOffset;
        private Vector2 _pressScreenPos;
        private float _pressTime;

        private bool _looking;
        private Vector2 _lastLookPos;
        private float _pitch;
        private float _yaw;

        public void InitializeReferences(Camera cam, Transform root, Transform xrOrigin = null, CharacterController charCtrl = null)
        {
            targetCamera = cam;
            tabletopRoot = root;
            xrOriginTransform = xrOrigin;
            characterController = charCtrl;
        }

        private void Awake()
        {
            if (targetCamera == null) targetCamera = Camera.main;
            if (targetCamera != null)
            {
                _pitch = NormalizeAngle(targetCamera.transform.localEulerAngles.x);
                _yaw = xrOriginTransform != null ? xrOriginTransform.eulerAngles.y : targetCamera.transform.eulerAngles.y;
            }
        }

        private void Update()
        {
            if (targetCamera == null) targetCamera = Camera.main;
            if (targetCamera == null) return;

            Mouse mouse = Mouse.current;
            if (mouse != null)
            {
                HandleLeftMouseDrag(mouse);
                HandleEditorCameraLook(mouse);
            }

            HandleDesktopWalk(mouse);
            HandleInteractKey();
        }

        private void HandleInteractKey()
        {
            Keyboard kb = Keyboard.current;
            if (kb == null || !kb.eKey.wasPressedThisFrame || targetCamera == null) return;

            Vector3 origin = targetCamera.transform.position;
            float bestDist = 3.2f;
            ResearcherNPC bestNpc = null;
            LabEquipmentInteractive bestEq = null;

            foreach (var npc in FindObjectsByType<ResearcherNPC>(FindObjectsSortMode.None))
            {
                float d = Vector3.Distance(origin, npc.transform.position);
                if (d < bestDist)
                {
                    bestDist = d;
                    bestNpc = npc;
                    bestEq = null;
                }
            }

            foreach (var eq in FindObjectsByType<LabEquipmentInteractive>(FindObjectsSortMode.None))
            {
                float d = Vector3.Distance(origin, eq.transform.position);
                if (d < bestDist)
                {
                    bestDist = d;
                    bestEq = eq;
                    bestNpc = null;
                }
            }

            if (bestNpc != null) bestNpc.Interact();
            else if (bestEq != null) bestEq.Interact();
        }

        private void HandleLeftMouseDrag(Mouse mouse)
        {
            Vector2 screenPos = mouse.position.ReadValue();

            if (mouse.leftButton.wasPressedThisFrame)
            {
                if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject())
                    return;

                Ray ray = targetCamera.ScreenPointToRay(screenPos);
                RaycastHit[] hits = Physics.RaycastAll(ray, 12f, ~0, QueryTriggerInteraction.Collide);
                if (hits == null || hits.Length == 0) return;

                System.Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));

                foreach (RaycastHit hit in hits)
                {
                    AtomNode atom = hit.collider.GetComponentInParent<AtomNode>();
                    if (atom != null && atom.IsFreeAtom && !atom.IsConsumed)
                    {
                        BeginDragAtom(atom, hit.point, screenPos);
                        return;
                    }

                    MoleculeController mol = hit.collider.GetComponentInParent<MoleculeController>();
                    if (mol != null && !mol.IsAnimating)
                    {
                        BeginDragMolecule(mol, hit.point, screenPos);
                        return;
                    }

                    LabPortalTrigger portal = hit.collider.GetComponentInParent<LabPortalTrigger>();
                    if (portal != null)
                    {
                        portal.ActivatePortal();
                        return;
                    }

                    ResearcherNPC npc = hit.collider.GetComponentInParent<ResearcherNPC>();
                    if (npc != null)
                    {
                        npc.Interact();
                        return;
                    }

                    LabEquipmentInteractive equipment = hit.collider.GetComponentInParent<LabEquipmentInteractive>();
                    if (equipment != null)
                    {
                        equipment.Interact();
                        return;
                    }
                }
            }
            else if (mouse.leftButton.isPressed)
            {
                if (_draggedAtom != null)
                {
                    Ray ray = targetCamera.ScreenPointToRay(screenPos);
                    if (_dragPlane.Raycast(ray, out float enter))
                    {
                        Vector3 nextPos = ray.GetPoint(enter) + _dragOffset;
                        _draggedAtom.transform.position = nextPos;
                        if (_draggedAtom.OwnerPlateau != null)
                            _draggedAtom.OwnerPlateau.CheckLiveMagneticSnap(_draggedAtom);
                    }
                }
                else if (_draggedMolecule != null)
                {
                    Ray ray = targetCamera.ScreenPointToRay(screenPos);
                    if (_dragPlane.Raycast(ray, out float enter))
                    {
                        _draggedMolecule.transform.position = ray.GetPoint(enter) + _dragOffset;
                    }
                }
            }
            else if (mouse.leftButton.wasReleasedThisFrame)
            {
                EndActiveDrag(screenPos);
            }
        }

        private void BeginDragAtom(AtomNode atom, Vector3 hitPoint, Vector2 screenPos)
        {
            _draggedAtom = atom;
            _draggedMolecule = null;
            float planeY = tabletopRoot != null ? tabletopRoot.position.y + dragHeightAboveTable : atom.transform.position.y;
            _dragPlane = new Plane(Vector3.up, new Vector3(0f, planeY, 0f));
            _dragOffset = new Vector3(atom.transform.position.x - hitPoint.x, 0f, atom.transform.position.z - hitPoint.z);
            _pressScreenPos = screenPos;
            _pressTime = Time.unscaledTime;
            atom.BeginMouseGrab();
        }

        private void BeginDragMolecule(MoleculeController mol, Vector3 hitPoint, Vector2 screenPos)
        {
            _draggedMolecule = mol;
            _draggedAtom = null;
            float planeY = tabletopRoot != null ? tabletopRoot.position.y + dragHeightAboveTable : mol.transform.position.y;
            _dragPlane = new Plane(Vector3.up, new Vector3(0f, planeY, 0f));
            _dragOffset = new Vector3(mol.transform.position.x - hitPoint.x, 0f, mol.transform.position.z - hitPoint.z);
            _pressScreenPos = screenPos;
            _pressTime = Time.unscaledTime;
            mol.BeginMouseGrab();
        }

        private void EndActiveDrag(Vector2 screenPos)
        {
            float elapsed = Time.unscaledTime - _pressTime;
            float moveDist = Vector2.Distance(screenPos, _pressScreenPos);
            bool wasShortClick = elapsed <= clickDurationThreshold && moveDist <= clickPixelThreshold;

            if (_draggedAtom != null)
            {
                AtomNode atom = _draggedAtom;
                _draggedAtom = null;
                atom.EndMouseGrab();
            }

            if (_draggedMolecule != null)
            {
                MoleculeController mol = _draggedMolecule;
                _draggedMolecule = null;

                if (wasShortClick && mol.CurrentPlateau != null && mol.Species != MoleculeSpecies.H2O)
                {
                    mol.EndMouseGrab();
                    mol.CurrentPlateau.DissociateMolecule(mol);
                }
                else
                {
                    mol.EndMouseGrab();
                }
            }
        }

        private void HandleEditorCameraLook(Mouse mouse)
        {
            if (XRSettings.isDeviceActive) return;

            if (mouse.rightButton.wasPressedThisFrame)
            {
                _looking = true;
                _lastLookPos = mouse.position.ReadValue();
                _pitch = NormalizeAngle(targetCamera.transform.localEulerAngles.x);
                _yaw = xrOriginTransform != null ? xrOriginTransform.eulerAngles.y : targetCamera.transform.eulerAngles.y;
            }
            else if (mouse.rightButton.isPressed && _looking)
            {
                Vector2 cur = mouse.position.ReadValue();
                Vector2 delta = cur - _lastLookPos;
                _lastLookPos = cur;

                _yaw += delta.x * lookSensitivity;
                _pitch = Mathf.Clamp(_pitch - delta.y * lookSensitivity, -70f, 70f);

                if (xrOriginTransform != null)
                {
                    xrOriginTransform.rotation = Quaternion.Euler(0f, _yaw, 0f);
                    targetCamera.transform.localRotation = Quaternion.Euler(_pitch, 0f, 0f);
                }
                else
                {
                    targetCamera.transform.rotation = Quaternion.Euler(_pitch, _yaw, 0f);
                }
            }
            else if (mouse.rightButton.wasReleasedThisFrame)
            {
                _looking = false;
            }
        }

        private void HandleDesktopWalk(Mouse mouse)
        {
            if (XRSettings.isDeviceActive) return;

            float fwd = 0f;
            float strafe = 0f;

            Keyboard kb = Keyboard.current;
            if (kb != null)
            {
                if (kb.wKey.isPressed || kb.zKey.isPressed || kb.upArrowKey.isPressed) fwd += 1f;
                if (kb.sKey.isPressed || kb.downArrowKey.isPressed) fwd -= 1f;
                if (kb.dKey.isPressed || kb.rightArrowKey.isPressed) strafe += 1f;
                if (kb.aKey.isPressed || kb.qKey.isPressed || kb.leftArrowKey.isPressed) strafe -= 1f;
            }

            // Pure-mouse navigation: scroll wheel moves forward/backward smoothly
            float scrollY = mouse != null ? mouse.scroll.ReadValue().y : 0f;
            Vector3 move = Vector3.zero;

            Vector3 camFwd = targetCamera.transform.forward;
            camFwd.y = 0f;
            if (camFwd.sqrMagnitude < 0.0001f) camFwd = Vector3.forward;
            camFwd.Normalize();

            Vector3 camRight = targetCamera.transform.right;
            camRight.y = 0f;
            camRight.Normalize();

            if (!Mathf.Approximately(fwd, 0f) || !Mathf.Approximately(strafe, 0f))
            {
                move += (camFwd * fwd + camRight * strafe).normalized * (walkSpeed * Time.deltaTime);
            }
            if (Mathf.Abs(scrollY) > 0.01f)
            {
                move += camFwd * (Mathf.Sign(scrollY) * 0.28f);
            }

            if (move.sqrMagnitude < 0.000001f) return;

            if (characterController != null && characterController.enabled)
            {
                characterController.Move(move);
            }
            else if (xrOriginTransform != null)
            {
                xrOriginTransform.position += move;
            }
            else
            {
                targetCamera.transform.position += move;
            }
        }

        private static float NormalizeAngle(float deg)
        {
            while (deg > 180f) deg -= 360f;
            while (deg < -180f) deg += 360f;
            return deg;
        }
    }
}
