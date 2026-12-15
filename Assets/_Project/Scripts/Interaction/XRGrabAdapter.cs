using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Inputs.Haptics;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;
using UnityEngine.XR.Interaction.Toolkit.Transformers;

namespace ReactifLimitant
{
    /// <summary>
    /// Bridges XR Interaction Toolkit 3.x (Hand Tracking & Controllers, including two-handed grab/pull)
    /// to MoleculeController or AtomNode.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(XRGrabInteractable))]
    public class XRGrabAdapter : MonoBehaviour
    {
        [SerializeField] private XRGrabInteractable grabInteractable;

        public XRGrabInteractable GrabInteractable => grabInteractable;
        public int SelectingCount => grabInteractable != null ? grabInteractable.interactorsSelecting.Count : 0;

        public event Action GrabStarted;
        public event Action GrabEnded;
        public event Action SecondHandGrabStarted;
        public event Action SecondHandGrabEnded;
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

            grabInteractable.selectMode = InteractableSelectMode.Multiple;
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

        public IXRSelectInteractor GetSelectingInteractor(int index)
        {
            if (grabInteractable == null) return null;
            var list = grabInteractable.interactorsSelecting;
            return (index >= 0 && index < list.Count) ? list[index] : null;
        }

        public Vector3 GetInteractorWorldPosition(IXRSelectInteractor interactor)
        {
            if (interactor == null) return transform.position;
            Transform attach = grabInteractable != null ? interactor.GetAttachTransform(grabInteractable) : null;
            return attach != null ? attach.position : interactor.transform.position;
        }

        public void SendHapticsToSelecting(float amplitude, float duration)
        {
            if (grabInteractable == null) return;
            var list = grabInteractable.interactorsSelecting;
            for (int i = 0; i < list.Count; i++)
                SendHaptics(list[i], amplitude, duration);
        }

        public static void SendHaptics(IXRSelectInteractor interactor, float amplitude, float duration)
        {
            if (interactor == null || interactor.transform == null) return;
            var player = interactor.transform.GetComponentInParent<HapticImpulsePlayer>();
            if (player != null)
                player.SendHapticImpulse(Mathf.Clamp01(amplitude), duration);
        }

        public void ForceReleaseAll()
        {
            if (grabInteractable == null || grabInteractable.interactionManager == null) return;
            var list = grabInteractable.interactorsSelecting;
            if (list.Count == 0) return;

            var copy = new List<IXRSelectInteractor>(list);
            XRInteractionManager mgr = grabInteractable.interactionManager;
            foreach (var interactor in copy)
            {
                if (interactor != null)
                    mgr.SelectExit(interactor, grabInteractable);
            }
        }

        public static void ForceSelect(IXRSelectInteractor interactor, XRGrabAdapter targetAdapter)
        {
            if (interactor == null || targetAdapter == null || targetAdapter.grabInteractable == null) return;
            if (!targetAdapter.grabInteractable.enabled) return;
            XRInteractionManager mgr = targetAdapter.grabInteractable.interactionManager;
            if (mgr != null)
                mgr.SelectEnter(interactor, targetAdapter.grabInteractable);
        }

        private void OnSelectEntered(SelectEnterEventArgs _)
        {
            int count = SelectingCount;
            if (count == 1)
                GrabStarted?.Invoke();
            else if (count >= 2)
                SecondHandGrabStarted?.Invoke();
        }

        private void OnSelectExited(SelectExitEventArgs _)
        {
            int count = SelectingCount;
            if (count == 1)
                SecondHandGrabEnded?.Invoke();
            else if (count == 0)
                GrabEnded?.Invoke();
        }

        private void OnActivated(ActivateEventArgs _)
        {
            Activated?.Invoke();
        }
    }
}
