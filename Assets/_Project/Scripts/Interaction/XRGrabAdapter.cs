using System;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Transformers;

namespace ReactifLimitant
{
    /// <summary>
    /// Bridges XR Interaction Toolkit 3.x (Hand Tracking & Controllers) to MoleculeController or AtomNode.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(XRGrabInteractable))]
    public class XRGrabAdapter : MonoBehaviour
    {
        [SerializeField] private XRGrabInteractable grabInteractable;

        public event Action GrabStarted;
        public event Action GrabEnded;
        public event Action Activated;

        private void Reset()
        {
            ConfigureInteractable();
        }

        private void Awake()
        {
            ConfigureInteractable();
        }

        private void OnEnable()
        {
            if (grabInteractable == null) return;
            grabInteractable.selectEntered.AddListener(OnSelectEntered);
            grabInteractable.selectExited.AddListener(OnSelectExited);
            grabInteractable.activated.AddListener(OnActivated);
        }

        private void OnDisable()
        {
            if (grabInteractable == null) return;
            grabInteractable.selectEntered.RemoveListener(OnSelectEntered);
            grabInteractable.selectExited.RemoveListener(OnSelectExited);
            grabInteractable.activated.RemoveListener(OnActivated);
        }

        public void ConfigureInteractable()
        {
            if (grabInteractable == null)
                grabInteractable = GetComponent<XRGrabInteractable>();

            if (grabInteractable == null) return;

            grabInteractable.movementType = XRBaseInteractable.MovementType.Instantaneous;
            grabInteractable.throwOnDetach = false;
            grabInteractable.useDynamicAttach = true;
            grabInteractable.trackPosition = true;
            grabInteractable.trackRotation = true;
            grabInteractable.trackScale = false;
            grabInteractable.retainTransformParent = true;
            grabInteractable.addDefaultGrabTransformers = true;

            if (GetComponent<XRGeneralGrabTransformer>() == null)
                gameObject.AddComponent<XRGeneralGrabTransformer>();
        }

        public void SetInteractableEnabled(bool enabledState)
        {
            if (grabInteractable != null)
                grabInteractable.enabled = enabledState;
        }

        private void OnSelectEntered(SelectEnterEventArgs _)
        {
            GrabStarted?.Invoke();
        }

        private void OnSelectExited(SelectExitEventArgs _)
        {
            GrabEnded?.Invoke();
        }

        private void OnActivated(ActivateEventArgs _)
        {
            Activated?.Invoke();
        }
    }
}
