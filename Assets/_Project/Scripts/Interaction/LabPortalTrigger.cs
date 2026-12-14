using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

namespace ReactifLimitant
{
    /// <summary>
    /// Interactive glowing doorway trigger for the AR <-> 3D Lab Portal.
    /// Can be walked through or clicked/selected with XR controllers or mouse.
    /// </summary>
    [DisallowMultipleComponent]
    public class LabPortalTrigger : MonoBehaviour
    {
        [SerializeField] private LabEnvironmentController environmentController;
        [SerializeField] private Renderer portalVeilRenderer;
        [SerializeField] private XRSimpleInteractable simpleInteractable;

        private Color _baseColor = new Color(0.10f, 0.78f, 0.96f, 0.18f);

        public void InitializeReferences(LabEnvironmentController controller, Renderer veilRenderer, XRSimpleInteractable interactable)
        {
            environmentController = controller;
            portalVeilRenderer = veilRenderer;
            simpleInteractable = interactable;
        }

        private void OnEnable()
        {
            if (simpleInteractable != null)
                simpleInteractable.selectEntered.AddListener(OnSelectEntered);
        }

        private void OnDisable()
        {
            if (simpleInteractable != null)
                simpleInteractable.selectEntered.RemoveListener(OnSelectEntered);
        }

        private void OnSelectEntered(SelectEnterEventArgs _)
        {
            ActivatePortal();
        }

        public void ActivatePortal()
        {
            environmentController?.ToggleLabMode();
        }

        private void Update()
        {
            if (portalVeilRenderer == null) return;
            float pulse = 0.14f + Mathf.Sin(Time.time * 2.4f) * 0.05f;
            Color c = _baseColor;
            c.a = pulse;
            portalVeilRenderer.material.color = c;
        }
    }
}
