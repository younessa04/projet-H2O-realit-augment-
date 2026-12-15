using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ReactifLimitant
{
    /// <summary>
    /// Drives the World Space Canvas HUD: counters, atom conservation table,
    /// Limiting Reagent alert banner, action buttons, and interactive Prediction Mode.
    /// </summary>
    [DisallowMultipleComponent]
    public class SpatialUIManager : MonoBehaviour
    {
        [Header("Main Readouts")]
        [SerializeField] private TextMeshProUGUI headerText;
        [SerializeField] private TextMeshProUGUI bowlH2CountText;
        [SerializeField] private TextMeshProUGUI plateauCountText;
        [SerializeField] private TextMeshProUGUI bowlO2CountText;
        [SerializeField] private TextMeshProUGUI productsCountText;
        [SerializeField] private TextMeshProUGUI conservationText;

        [Header("Limiting Reagent Alert Banner")]
        [SerializeField] private Image alertBannerBackground;
        [SerializeField] private TextMeshProUGUI alertBannerText;

        [Header("Action Buttons")]
        [SerializeField] private Button breakBondsButton;
        [SerializeField] private Button autoBatchButton;
        [SerializeField] private Button togglePredictionButton;
        [SerializeField] private Button recenterTableButton;
        [SerializeField] private Button resetButton;
        [SerializeField] private Button preset6H22O2Button;
        [SerializeField] private Button toggleLabModeButton;
        [SerializeField] private TextMeshProUGUI toggleLabModeButtonText;

        [Header("Prediction Panel")]
        [SerializeField] private GameObject predictionPanelRoot;
        [SerializeField] private Button addH2ChoiceButton;
        [SerializeField] private Button addO2ChoiceButton;
        [SerializeField] private Button decH2OButton;
        [SerializeField] private Button incH2OButton;
        [SerializeField] private TextMeshProUGUI predictedH2OText;
        [SerializeField] private Button limitH2Button;
        [SerializeField] private Button limitO2Button;
        [SerializeField] private Button limitStoichButton;
        [SerializeField] private Button verifyPredictionButton;
        [SerializeField] private TextMeshProUGUI predictionVerdictText;

        [Header("Controller")]
        [SerializeField] private ReactionManager reactionManager;

        private static readonly Color ColNormalBanner = new Color(0.09f, 0.14f, 0.22f, 0.92f);
        private static readonly Color ColH2Limiting = new Color(0.75f, 0.22f, 0.16f, 0.96f);
        private static readonly Color ColO2Limiting = new Color(0.78f, 0.38f, 0.10f, 0.96f);
        private static readonly Color ColStoich = new Color(0.08f, 0.52f, 0.34f, 0.96f);
        private static readonly Color ColSelectedBtn = new Color(0.10f, 0.55f, 0.72f, 1f);
        private static readonly Color ColDefaultBtn = new Color(0.18f, 0.24f, 0.34f, 1f);

        public void InitializeReferences(
            ReactionManager manager,
            TextMeshProUGUI header,
            TextMeshProUGUI h2Count,
            TextMeshProUGUI plateauCount,
            TextMeshProUGUI o2Count,
            TextMeshProUGUI h2oCount,
            TextMeshProUGUI conservation,
            Image alertBg,
            TextMeshProUGUI alertTxt,
            Button btnBreak,
            Button btnAuto,
            Button btnTogglePred,
            Button btnRecenter,
            Button btnReset,
            Button btnPreset62,
            Button btnToggleLab,
            TextMeshProUGUI btnToggleLabTxt,
            GameObject predRoot,
            Button btnAddH2,
            Button btnAddO2,
            Button btnDecH2O,
            Button btnIncH2O,
            TextMeshProUGUI predH2OTxt,
            Button btnLimH2,
            Button btnLimO2,
            Button btnLimStoich,
            Button btnVerifyPred,
            TextMeshProUGUI predVerdictTxt)
        {
            reactionManager = manager;
            headerText = header;
            bowlH2CountText = h2Count;
            plateauCountText = plateauCount;
            bowlO2CountText = o2Count;
            productsCountText = h2oCount;
            conservationText = conservation;
            alertBannerBackground = alertBg;
            alertBannerText = alertTxt;
            breakBondsButton = btnBreak;
            autoBatchButton = btnAuto;
            togglePredictionButton = btnTogglePred;
            recenterTableButton = btnRecenter;
            resetButton = btnReset;
            preset6H22O2Button = btnPreset62;
            toggleLabModeButton = btnToggleLab;
            toggleLabModeButtonText = btnToggleLabTxt;
            predictionPanelRoot = predRoot;
            addH2ChoiceButton = btnAddH2;
            addO2ChoiceButton = btnAddO2;
            decH2OButton = btnDecH2O;
            incH2OButton = btnIncH2O;
            predictedH2OText = predH2OTxt;
            limitH2Button = btnLimH2;
            limitO2Button = btnLimO2;
            limitStoichButton = btnLimStoich;
            verifyPredictionButton = btnVerifyPred;
            predictionVerdictText = predVerdictTxt;
        }

        private bool _hadActiveInfoBanner;

        private void Awake()
        {
            BindListeners();
        }

        private void Update()
        {
            if (reactionManager == null) return;
            bool active = reactionManager.HasActiveInfoBanner;
            if (_hadActiveInfoBanner && !active)
            {
                _hadActiveInfoBanner = false;
                RefreshUI(reactionManager);
            }
        }

        private void BindListeners()
        {
            if (breakBondsButton != null)
                breakBondsButton.onClick.AddListener(() => reactionManager?.DissociatePlateauMolecules());

            if (autoBatchButton != null)
                autoBatchButton.onClick.AddListener(() => reactionManager?.RunAutoBatch());

            if (togglePredictionButton != null)
                togglePredictionButton.onClick.AddListener(TogglePredictionPanel);

            if (recenterTableButton != null)
                recenterTableButton.onClick.AddListener(() => reactionManager?.TablePlacer?.RecenterOnUserTable());

            if (resetButton != null)
                resetButton.onClick.AddListener(() => reactionManager?.LoadScenario(6, 4));

            if (preset6H22O2Button != null)
                preset6H22O2Button.onClick.AddListener(() => reactionManager?.CycleChallengeScenario());

            if (toggleLabModeButton != null)
                toggleLabModeButton.onClick.AddListener(() => reactionManager?.LabEnvironment?.ToggleLabMode());

            if (addH2ChoiceButton != null)
                addH2ChoiceButton.onClick.AddListener(() => reactionManager?.Prediction?.SelectAddition(MoleculeSpecies.H2));

            if (addO2ChoiceButton != null)
                addO2ChoiceButton.onClick.AddListener(() => reactionManager?.Prediction?.SelectAddition(MoleculeSpecies.O2));

            if (decH2OButton != null)
                decH2OButton.onClick.AddListener(() => reactionManager?.Prediction?.AdjustPredictedH2O(-1));

            if (incH2OButton != null)
                incH2OButton.onClick.AddListener(() => reactionManager?.Prediction?.AdjustPredictedH2O(+1));

            if (limitH2Button != null)
                limitH2Button.onClick.AddListener(() => reactionManager?.Prediction?.SetPredictedLimiting(LimitingChoice.H2));

            if (limitO2Button != null)
                limitO2Button.onClick.AddListener(() => reactionManager?.Prediction?.SetPredictedLimiting(LimitingChoice.O2));

            if (limitStoichButton != null)
                limitStoichButton.onClick.AddListener(() => reactionManager?.Prediction?.SetPredictedLimiting(LimitingChoice.Stoichiometric));

            if (verifyPredictionButton != null)
                verifyPredictionButton.onClick.AddListener(() => reactionManager?.Prediction?.VerifyAndApplyAddition());
        }

        public void TogglePredictionPanel()
        {
            if (predictionPanelRoot == null) return;
            predictionPanelRoot.SetActive(!predictionPanelRoot.activeSelf);
            RefreshUI(reactionManager);
        }

        public void RefreshUI(ReactionManager rm)
        {
            if (rm == null) return;

            int h2 = rm.BowlH2 != null ? rm.BowlH2.Count : 0;
            int o2 = rm.BowlO2 != null ? rm.BowlO2.Count : 0;
            int h2o = rm.BowlProductsH2O != null ? rm.BowlProductsH2O.Count : 0;

            int pH2 = rm.Plateau != null ? rm.Plateau.IntactH2Count : 0;
            int pO2 = rm.Plateau != null ? rm.Plateau.IntactO2Count : 0;
            int fH = rm.Plateau != null ? rm.Plateau.FreeHCount : 0;
            int fO = rm.Plateau != null ? rm.Plateau.FreeOCount : 0;
            int pendingWater = rm.Plateau != null ? rm.Plateau.PendingH2OCount : 0;

            bool insideLab = rm.LabEnvironment != null && rm.LabEnvironment.IsInsideLab;
            string modeTag = insideLab ? "[LABO 3D]" : "[AR Quest 3]";
            string accTag = rm.Prediction != null && rm.Prediction.TotalPredictions > 0
                ? $" · Quiz {rm.Prediction.CorrectPredictions}/{rm.Prediction.TotalPredictions}"
                : string.Empty;

            if (headerText != null)
                headerText.text = $"{modeTag}  2 H<sub>2</sub> + O<sub>2</sub> -> 2 H<sub>2</sub>O  ({rm.CurrentChallengeLabel})   |   Score : <b>{rm.Score} pts</b>{accTag}";

            if (preset6H22O2Button != null)
            {
                var btnLabel = preset6H22O2Button.GetComponentInChildren<TextMeshProUGUI>();
                if (btnLabel != null)
                    btnLabel.text = $"Défi {(rm.ChallengeIndex + 1)}/4 -> Suivant";
            }

            if (toggleLabModeButtonText != null)
                toggleLabModeButtonText.text = insideLab ? "Mode AR (Quest 3)" : "Entrer Labo 3D";

            if (bowlH2CountText != null)
            {
                string tag = rm.CurrentStatus == ReactionStatus.H2Limiting ? "<color=#F87171>LIMITANT</color>"
                    : (rm.CurrentStatus == ReactionStatus.O2Limiting ? "<color=#38BDF8>EN EXCÈS</color>" : "En stock");
                bowlH2CountText.text = $"<b>Bol 1 (H<sub>2</sub>)</b>\n<size=140%>{h2}</size>\n{tag}";
            }

            if (plateauCountText != null)
            {
                string pendingLine = pendingWater > 0 ? $"\n<color=#4ADE80>Prêt à déposer : {pendingWater} H<sub>2</sub>O</color>" : string.Empty;
                plateauCountText.text = $"<b>Plateau Central</b>\nMolécules : {pH2} H<sub>2</sub>, {pO2} O<sub>2</sub>\nAtomes libres : {fH} H, {fO} O{pendingLine}";
            }

            if (bowlO2CountText != null)
            {
                string tag = rm.CurrentStatus == ReactionStatus.O2Limiting ? "<color=#F87171>LIMITANT</color>"
                    : (rm.CurrentStatus == ReactionStatus.H2Limiting ? "<color=#38BDF8>EN EXCÈS</color>" : "En stock");
                bowlO2CountText.text = $"<b>Bol 2 (O<sub>2</sub>)</b>\n<size=140%>{o2}</size>\n{tag}";
            }

            if (productsCountText != null)
            {
                productsCountText.text = $"<b>Produits (H<sub>2</sub>O · 104.5°)</b>\n<size=140%>{h2o}</size>\nMolécules formées";
            }

            if (conservationText != null && rm.ConservationTracker != null)
            {
                conservationText.text = rm.ConservationTracker.BuildSummaryText();
            }

            UpdateAlertBanner(rm, h2, o2, h2o, pH2, pO2, fH, fO, pendingWater);
            UpdatePredictionPanel(rm);

            if (autoBatchButton != null)
                autoBatchButton.interactable = !rm.IsAutoBatchRunning;
        }

        private void UpdateAlertBanner(ReactionManager rm, int h2, int o2, int h2o, int pH2, int pO2, int fH, int fO, int pendingWater)
        {
            if (alertBannerBackground == null || alertBannerText == null) return;

            if (rm.HasActiveInfoBanner)
            {
                _hadActiveInfoBanner = true;
                alertBannerBackground.color = new Color(0.08f, 0.34f, 0.56f, 0.94f);
                alertBannerText.text = $"<b>{rm.ActiveInfoTitle}</b> — {rm.ActiveInfoBody}";
                return;
            }
            _hadActiveInfoBanner = false;

            switch (rm.CurrentStatus)
            {
                case ReactionStatus.H2Limiting:
                    alertBannerBackground.color = ColH2Limiting;
                    alertBannerText.text = $"[!] RÉACTION TERMINÉE : <b>H<sub>2</sub> est le RÉACTIF LIMITANT</b> (Bol 1 = {h2})  |  <b>O<sub>2</sub> est en EXCÈS</b> (Bol 2 = {o2})  |  Bilan : <b>{h2o} H<sub>2</sub>O</b>";
                    break;
                case ReactionStatus.O2Limiting:
                    alertBannerBackground.color = ColO2Limiting;
                    alertBannerText.text = $"[!] RÉACTION TERMINÉE : <b>O<sub>2</sub> est le RÉACTIF LIMITANT</b> (Bol 2 = {o2})  |  <b>H<sub>2</sub> est en EXCÈS</b> (Bol 1 = {h2})  |  Bilan : <b>{h2o} H<sub>2</sub>O</b>";
                    break;
                case ReactionStatus.StoichiometricComplete:
                    alertBannerBackground.color = ColStoich;
                    alertBannerText.text = $"[OK] MÉLANGE STŒCHIOMÉTRIQUE COMPLET : H<sub>2</sub> et O<sub>2</sub> totalement consommés -> <b>{h2o} H<sub>2</sub>O</b> produites !";
                    break;
                default:
                    alertBannerBackground.color = ColNormalBanner;
                    if (pendingWater > 0)
                    {
                        alertBannerText.text = "[Étape 4/4] H<sub>2</sub>O (104.5°) formée sur le plateau ! Saisissez-la et déposez-la dans le <b>Bol Produits</b> (+10 pts).";
                    }
                    else if (fH >= 2 && fO >= 1)
                    {
                        alertBannerText.text = "[Étape 3/4] Rapprochez <b>1 O</b> et <b>2 H</b> à <b>2 mains</b> (ou sur le plateau) pour les souder en H<sub>2</sub>O !";
                    }
                    else if (pH2 > 0 || pO2 > 0)
                    {
                        alertBannerText.text = "[Étape 2/4] Tirez la molécule à <b>2 mains</b> pour séparer ses atomes (ou cliquez sur <b>Casser O<sub>2</sub>/H<sub>2</sub></b>).";
                    }
                    else
                    {
                        alertBannerText.text = "[Étape 1/4] Saisissez H<sub>2</sub> ou O<sub>2</sub> (tirez à <b>2 mains</b> pour séparer les atomes, ou déposez sur le Plateau).";
                    }
                    break;
            }
        }

        private void UpdatePredictionPanel(ReactionManager rm)
        {
            if (rm.Prediction == null) return;

            if (predictedH2OText != null)
                predictedH2OText.text = $"{rm.Prediction.PredictedTotalH2O} H<sub>2</sub>O";

            if (predictionVerdictText != null)
                predictionVerdictText.text = rm.Prediction.LastVerdictMessage;

            SetButtonTint(addH2ChoiceButton, rm.Prediction.PendingAddition == MoleculeSpecies.H2);
            SetButtonTint(addO2ChoiceButton, rm.Prediction.PendingAddition == MoleculeSpecies.O2);
            SetButtonTint(limitH2Button, rm.Prediction.PredictedLimiting == LimitingChoice.H2);
            SetButtonTint(limitO2Button, rm.Prediction.PredictedLimiting == LimitingChoice.O2);
            SetButtonTint(limitStoichButton, rm.Prediction.PredictedLimiting == LimitingChoice.Stoichiometric);
        }

        private static void SetButtonTint(Button btn, bool selected)
        {
            if (btn == null) return;
            Image img = btn.GetComponent<Image>();
            if (img != null) img.color = selected ? ColSelectedBtn : ColDefaultBtn;
        }
    }
}
