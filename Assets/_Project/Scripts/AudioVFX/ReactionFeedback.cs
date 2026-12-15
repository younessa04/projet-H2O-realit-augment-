using System.Collections;
using UnityEngine;

namespace ReactifLimitant
{
    /// <summary>
    /// Procedural audio & particle feedback for bond dissociation, H2O formation, and limiting reagent detection.
    /// Zero external audio asset dependencies.
    /// </summary>
    [DisallowMultipleComponent]
    public class ReactionFeedback : MonoBehaviour
    {
        [Header("Scene References")]
        [SerializeField] private AudioSource audioSource;
        [SerializeField] private ParticleSystem sparkBurstParticles;
        [SerializeField] private ParticleSystem waterGlowParticles;

        private AudioClip _bondBreakClip;
        private AudioClip _moleculeFormedClip;
        private AudioClip _limitingAlertClip;
        private AudioClip _softTickClip;
        private AudioClip _labTransitionClip;
        private AudioClip _waterPlacedClip;
        private AudioClip _inspectClip;

        private void Awake()
        {
            if (audioSource == null) audioSource = GetComponent<AudioSource>();
            GenerateProceduralClips();
        }

        public void InitializeReferences(AudioSource source, ParticleSystem sparkPs, ParticleSystem waterPs)
        {
            audioSource = source;
            sparkBurstParticles = sparkPs;
            waterGlowParticles = waterPs;
        }

        public void PlayBondBreak(Vector3 worldPos)
        {
            if (sparkBurstParticles != null)
            {
                sparkBurstParticles.transform.position = worldPos;
                sparkBurstParticles.Play();
            }
            if (audioSource != null && _bondBreakClip != null)
                audioSource.PlayOneShot(_bondBreakClip, 0.85f);
        }

        public void PlayMoleculeFormed(Vector3 worldPos)
        {
            if (waterGlowParticles != null)
            {
                waterGlowParticles.transform.position = worldPos;
                waterGlowParticles.Play();
            }
            if (audioSource != null && _moleculeFormedClip != null)
                audioSource.PlayOneShot(_moleculeFormedClip, 0.85f);
        }

        public void PlayLimitingAlert()
        {
            if (audioSource != null && _limitingAlertClip != null)
                audioSource.PlayOneShot(_limitingAlertClip, 0.9f);
        }

        public void PlaySoftTick()
        {
            if (audioSource != null && _softTickClip != null)
                audioSource.PlayOneShot(_softTickClip, 0.45f);
        }

        public void PlayLabTransition()
        {
            if (audioSource != null && _labTransitionClip != null)
                audioSource.PlayOneShot(_labTransitionClip, 0.8f);
        }

        public void PlayWaterPlacedInBowl(Vector3 worldPos)
        {
            if (waterGlowParticles != null)
            {
                waterGlowParticles.transform.position = worldPos;
                waterGlowParticles.Play();
            }
            if (audioSource != null && _waterPlacedClip != null)
                audioSource.PlayOneShot(_waterPlacedClip, 0.85f);
        }

        public void PlayEquipmentInspect()
        {
            if (audioSource != null && _inspectClip != null)
                audioSource.PlayOneShot(_inspectClip, 0.65f);
        }

        public void FlashRenderer(Renderer targetRenderer, Color flashColor, Color restoreColor, float duration = 0.25f)
        {
            if (targetRenderer != null && gameObject.activeInHierarchy)
                StartCoroutine(FlashCoroutine(targetRenderer, flashColor, restoreColor, duration));
        }

        private IEnumerator FlashCoroutine(Renderer rend, Color flashColor, Color restoreColor, float duration)
        {
            if (rend == null) yield break;
            rend.material.color = flashColor;
            yield return new WaitForSeconds(duration);
            if (rend != null) rend.material.color = restoreColor;
        }

        private void GenerateProceduralClips()
        {
            const int sr = 44100;

            // 1. Crisp energetic bond break (down-sweep + short snap)
            int breakLen = (int)(sr * 0.22f);
            float[] breakData = new float[breakLen];
            for (int i = 0; i < breakLen; i++)
            {
                float t = (float)i / sr;
                float env = Mathf.Exp(-t * 18f);
                float freq = Mathf.Lerp(620f, 160f, t / 0.22f);
                float snap = Mathf.Sin(2f * Mathf.PI * freq * t);
                float click = (i < 900) ? Mathf.Sin(2f * Mathf.PI * 1400f * t) * (1f - i / 900f) * 0.4f : 0f;
                breakData[i] = Mathf.Clamp((snap * 0.7f + click) * env, -1f, 1f);
            }
            _bondBreakClip = AudioClip.Create("SFX_BondBreak", breakLen, 1, sr, false);
            _bondBreakClip.SetData(breakData, 0);

            // 2. Pleasant two-note harmonic chime for H2O synthesis (C5 -> G5)
            int formLen = (int)(sr * 0.42f);
            float[] formData = new float[formLen];
            for (int i = 0; i < formLen; i++)
            {
                float t = (float)i / sr;
                float env = Mathf.Exp(-t * 7.5f);
                float f = (t < 0.12f) ? 523.25f : 783.99f;
                float wave = Mathf.Sin(2f * Mathf.PI * f * t) * 0.65f + Mathf.Sin(4f * Mathf.PI * f * t) * 0.2f;
                formData[i] = Mathf.Clamp(wave * env, -1f, 1f);
            }
            _moleculeFormedClip = AudioClip.Create("SFX_MoleculeFormed", formLen, 1, sr, false);
            _moleculeFormedClip.SetData(formData, 0);

            // 3. Three-note limiting reagent discovery arpeggio (C5 - E5 - C6)
            int alertLen = (int)(sr * 0.55f);
            float[] alertData = new float[alertLen];
            for (int i = 0; i < alertLen; i++)
            {
                float t = (float)i / sr;
                float f = (t < 0.14f) ? 523.25f : (t < 0.28f ? 659.25f : 1046.50f);
                float localT = (t < 0.14f) ? t : (t < 0.28f ? t - 0.14f : t - 0.28f);
                float env = Mathf.Exp(-localT * 9f);
                alertData[i] = Mathf.Clamp(Mathf.Sin(2f * Mathf.PI * f * t) * env * 0.7f, -1f, 1f);
            }
            _limitingAlertClip = AudioClip.Create("SFX_LimitingAlert", alertLen, 1, sr, false);
            _limitingAlertClip.SetData(alertData, 0);

            // 4. Soft click/tick
            int tickLen = (int)(sr * 0.06f);
            float[] tickData = new float[tickLen];
            for (int i = 0; i < tickLen; i++)
            {
                float t = (float)i / sr;
                tickData[i] = Mathf.Sin(2f * Mathf.PI * 880f * t) * Mathf.Exp(-t * 55f) * 0.5f;
            }
            _softTickClip = AudioClip.Create("SFX_SoftTick", tickLen, 1, sr, false);
            _softTickClip.SetData(tickData, 0);

            // 5. Futuristic AR <-> 3D Lab transition chord (A4 -> C#5 -> E5)
            int transLen = (int)(sr * 0.48f);
            float[] transData = new float[transLen];
            for (int i = 0; i < transLen; i++)
            {
                float t = (float)i / sr;
                float env = Mathf.Exp(-t * 5.5f);
                float c1 = Mathf.Sin(2f * Mathf.PI * 440.0f * t) * 0.35f;
                float c2 = (t > 0.07f) ? Mathf.Sin(2f * Mathf.PI * 554.37f * t) * 0.35f : 0f;
                float c3 = (t > 0.14f) ? Mathf.Sin(2f * Mathf.PI * 659.25f * t) * 0.35f : 0f;
                transData[i] = Mathf.Clamp((c1 + c2 + c3) * env, -1f, 1f);
            }
            _labTransitionClip = AudioClip.Create("SFX_LabTransition", transLen, 1, sr, false);
            _labTransitionClip.SetData(transData, 0);

            // 6. Bright sparkling drop chime when placing H2O into Products bowl (G5 -> C6)
            int dropLen = (int)(sr * 0.28f);
            float[] dropData = new float[dropLen];
            for (int i = 0; i < dropLen; i++)
            {
                float t = (float)i / sr;
                float f = t < 0.09f ? 783.99f : 1046.50f;
                float env = Mathf.Exp(-(t < 0.09f ? t : t - 0.09f) * 14f);
                dropData[i] = Mathf.Clamp(Mathf.Sin(2f * Mathf.PI * f * t) * env * 0.65f, -1f, 1f);
            }
            _waterPlacedClip = AudioClip.Create("SFX_WaterPlaced", dropLen, 1, sr, false);
            _waterPlacedClip.SetData(dropData, 0);

            // 7. Crisp sci-fi inspection ping (E5 -> B5)
            int inspLen = (int)(sr * 0.16f);
            float[] inspData = new float[inspLen];
            for (int i = 0; i < inspLen; i++)
            {
                float t = (float)i / sr;
                float f = t < 0.06f ? 659.25f : 987.77f;
                float env = Mathf.Exp(-t * 20f);
                inspData[i] = Mathf.Clamp(Mathf.Sin(2f * Mathf.PI * f * t) * env * 0.5f, -1f, 1f);
            }
            _inspectClip = AudioClip.Create("SFX_Inspect", inspLen, 1, sr, false);
            _inspectClip.SetData(inspData, 0);
        }
    }
}
