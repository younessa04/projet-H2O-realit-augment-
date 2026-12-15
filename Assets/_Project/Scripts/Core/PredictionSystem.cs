using UnityEngine;

namespace ReactifLimitant
{
    public enum LimitingChoice
    {
        H2,
        O2,
        Stoichiometric
    }

    /// <summary>
    /// Interactive Prediction Mode: lets students predict the final H2O count and limiting reagent
    /// before adding +1 H2 or +1 O2, then verifies their prediction against exact stoichiometry.
    /// </summary>
    [DisallowMultipleComponent]
    public class PredictionSystem : MonoBehaviour
    {
        [SerializeField] private ReactionManager reactionManager;

        public MoleculeSpecies PendingAddition { get; private set; } = MoleculeSpecies.H2;
        public int PredictedTotalH2O { get; private set; } = 6;
        public LimitingChoice PredictedLimiting { get; private set; } = LimitingChoice.H2;
        public string LastVerdictMessage { get; private set; } = "Choisissez un ajout (+1 H<sub>2</sub> ou +1 O<sub>2</sub>), entrez votre prédiction puis cliquez sur Vérifier.";
        public bool? LastPredictionCorrect { get; private set; }
        public int CorrectPredictions { get; private set; }
        public int TotalPredictions { get; private set; }
        public int Streak { get; private set; }

        public void InitializeReferences(ReactionManager manager)
        {
            reactionManager = manager;
        }

        public void SelectAddition(MoleculeSpecies species)
        {
            if (species == MoleculeSpecies.H2 || species == MoleculeSpecies.O2)
            {
                PendingAddition = species;
                LastPredictionCorrect = null;
                string sp = species == MoleculeSpecies.H2 ? "+1 H<sub>2</sub>" : "+1 O<sub>2</sub>";
                LastVerdictMessage = $"Ajout sélectionné : {sp}. Indiquez le bilan H<sub>2</sub>O attendu et le réactif limitant.";
                reactionManager?.NotifyStateChanged();
            }
        }

        public void AdjustPredictedH2O(int delta)
        {
            PredictedTotalH2O = Mathf.Clamp(PredictedTotalH2O + delta, 0, 30);
            reactionManager?.NotifyStateChanged();
        }

        public void SetPredictedLimiting(LimitingChoice choice)
        {
            PredictedLimiting = choice;
            reactionManager?.NotifyStateChanged();
        }

        public void ResetPredictionState(int currentBaselineH2O)
        {
            PredictedTotalH2O = Mathf.Max(0, currentBaselineH2O);
            PredictedLimiting = LimitingChoice.H2;
            LastPredictionCorrect = null;
            LastVerdictMessage = "Prédisez le nombre total de H<sub>2</sub>O et le réactif limitant avant d'ajouter +1 H<sub>2</sub> ou +1 O<sub>2</sub>.";
        }

        public void VerifyAndApplyAddition()
        {
            if (reactionManager == null) return;

            reactionManager.AddReactantMolecule(PendingAddition, 1);

            int totalEquivH2 = reactionManager.TotalEquivalentH2;
            int totalEquivO2 = reactionManager.TotalEquivalentO2;

            // Integer batch stoichiometry: 2 H2 + 1 O2 -> 2 H2O
            int maxBatches = Mathf.Min(totalEquivH2 / 2, totalEquivO2);
            int expectedTotalH2O = maxBatches * 2;

            float ratioH2 = totalEquivH2 / 2f;
            float ratioO2 = totalEquivO2;

            LimitingChoice actualLimiting;
            if (Mathf.Approximately(ratioH2, ratioO2))
                actualLimiting = LimitingChoice.Stoichiometric;
            else if (ratioH2 < ratioO2)
                actualLimiting = LimitingChoice.H2;
            else
                actualLimiting = LimitingChoice.O2;

            bool h2oCorrect = PredictedTotalH2O == expectedTotalH2O;
            bool limitingCorrect = PredictedLimiting == actualLimiting;
            LastPredictionCorrect = h2oCorrect && limitingCorrect;

            string limLabel = actualLimiting == LimitingChoice.H2
                ? "H<sub>2</sub> limitant"
                : (actualLimiting == LimitingChoice.O2 ? "O<sub>2</sub> limitant" : "Stœchiométrique (aucun limitant)");

            string addLabel = PendingAddition == MoleculeSpecies.H2 ? "+1 H<sub>2</sub>" : "+1 O<sub>2</sub>";
            int remH2 = totalEquivH2 - maxBatches * 2;
            int remO2 = totalEquivO2 - maxBatches;

            TotalPredictions++;
            if (LastPredictionCorrect == true)
            {
                CorrectPredictions++;
                Streak++;
                int bonus = 20 + Streak * 5;
                reactionManager.AddScore(bonus);
                LastVerdictMessage =
                    $"<color=#4ADE80>[OK] Prédiction EXACTE ! (+{bonus} pts · Série {Streak})</color> ({addLabel} -> total {totalEquivH2} H<sub>2</sub>, {totalEquivO2} O<sub>2</sub>)\n" +
                    $"Lots complets (2H<sub>2</sub> + O<sub>2</sub>) = {maxBatches} -> <b>{expectedTotalH2O} H<sub>2</sub>O</b> | <b>{limLabel}</b> " +
                    $"(restes : {remH2} H<sub>2</sub>, {remO2} O<sub>2</sub>).";
            }
            else
            {
                Streak = 0;
                LastVerdictMessage =
                    $"<color=#F87171>[X] À revoir.</color> ({addLabel} -> total {totalEquivH2} H<sub>2</sub>, {totalEquivO2} O<sub>2</sub>)\n" +
                    $"Attendu : <b>{expectedTotalH2O} H<sub>2</sub>O</b> et <b>{limLabel}</b> " +
                    $"(n(H<sub>2</sub>)/2 = {ratioH2:0.#} vs n(O<sub>2</sub>) = {ratioO2:0.#} -> restes : {remH2} H<sub>2</sub>, {remO2} O<sub>2</sub>).";
            }

            reactionManager.NotifyStateChanged();
        }
    }
}
