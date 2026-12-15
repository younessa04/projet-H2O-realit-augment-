using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace ReactifLimitant
{
    public enum ReactionStatus
    {
        InProgress,
        H2Limiting,
        O2Limiting,
        StoichiometricComplete
    }

    /// <summary>
    /// Central orchestrator for 2 H2 + O2 -> 2 H2O (default 6 H2 + 4 O2):
    /// manages bowls, plateau, step-by-step Auto Batch demo, limiting reagent detection, and scenario resets.
    /// </summary>
    [DisallowMultipleComponent]
    public class ReactionManager : MonoBehaviour
    {
        public static ReactionManager Instance { get; private set; }

        [Header("Default Initial Composition")]
        [SerializeField] private int initialH2Count = 6;
        [SerializeField] private int initialO2Count = 4;

        [Header("Prefabs")]
        [SerializeField] private MoleculeController prefabMoleculeH2;
        [SerializeField] private MoleculeController prefabMoleculeO2;
        [SerializeField] private MoleculeController prefabMoleculeH2O;

        [Header("Lab Containers")]
        [SerializeField] private BowlContainer bowlH2;
        [SerializeField] private BowlContainer bowlO2;
        [SerializeField] private BowlContainer bowlProductsH2O;
        [SerializeField] private AssemblyPlateau plateau;

        [Header("Subsystems")]
        [SerializeField] private AtomConservationTracker conservationTracker;
        [SerializeField] private PredictionSystem predictionSystem;
        [SerializeField] private SpatialUIManager uiManager;
        [SerializeField] private ReactionFeedback feedback;
        [SerializeField] private TableAnchorPlacer tablePlacer;
        [SerializeField] private LabEnvironmentController labEnvironment;

        public BowlContainer BowlH2 => bowlH2;
        public BowlContainer BowlO2 => bowlO2;
        public BowlContainer BowlProductsH2O => bowlProductsH2O;
        public AssemblyPlateau Plateau => plateau;
        public AtomConservationTracker ConservationTracker => conservationTracker;
        public PredictionSystem Prediction => predictionSystem;
        public TableAnchorPlacer TablePlacer => tablePlacer;
        public LabEnvironmentController LabEnvironment => labEnvironment;

        public ReactionStatus CurrentStatus { get; private set; } = ReactionStatus.InProgress;
        public bool IsAutoBatchRunning { get; private set; }
        public int CurrentInitialH2 => initialH2Count;
        public int CurrentInitialO2 => initialO2Count;
        public int Score { get; private set; }
        public int ManualWaterCount { get; private set; }
        public int ChallengeIndex { get; private set; }
        public string ActiveInfoTitle { get; private set; }
        public string ActiveInfoBody { get; private set; }
        public bool HasActiveInfoBanner => !string.IsNullOrEmpty(ActiveInfoTitle) && Time.unscaledTime < _infoBannerExpireTime;

        private float _infoBannerExpireTime;

        private static readonly (int h2, int o2, string label)[] ChallengeScenarios =
        {
            (6, 4, "Défi 1: 6 H<sub>2</sub> + 4 O<sub>2</sub>"),
            (6, 2, "Défi 2: 6 H<sub>2</sub> + 2 O<sub>2</sub>"),
            (4, 2, "Défi 3: 4 H<sub>2</sub> + 2 O<sub>2</sub>"),
            (5, 3, "Défi 4: 5 H<sub>2</sub> + 3 O<sub>2</sub>")
        };

        public string CurrentChallengeLabel => ChallengeScenarios[Mathf.Clamp(ChallengeIndex, 0, ChallengeScenarios.Length - 1)].label;
        public string NextChallengeLabel => ChallengeScenarios[(ChallengeIndex + 1) % ChallengeScenarios.Length].label;

        // Total molecule-equivalents across the entire lab (for PredictionSystem)
        public int TotalEquivalentH2 => (conservationTracker != null ? conservationTracker.InitialHAtoms : initialH2Count * 2) / 2;
        public int TotalEquivalentO2 => (conservationTracker != null ? conservationTracker.InitialOAtoms : initialO2Count * 2) / 2;

        private bool _hasAlertedCompletion;

        public void InitializeReferences(
            MoleculeController h2Prefab,
            MoleculeController o2Prefab,
            MoleculeController h2oPrefab,
            BowlContainer h2Bowl,
            BowlContainer o2Bowl,
            BowlContainer productsBowl,
            AssemblyPlateau centralPlateau,
            AtomConservationTracker tracker,
            PredictionSystem prediction,
            SpatialUIManager ui,
            ReactionFeedback rxFeedback,
            TableAnchorPlacer placer,
            LabEnvironmentController envController = null)
        {
            prefabMoleculeH2 = h2Prefab;
            prefabMoleculeO2 = o2Prefab;
            prefabMoleculeH2O = h2oPrefab;
            bowlH2 = h2Bowl;
            bowlO2 = o2Bowl;
            bowlProductsH2O = productsBowl;
            plateau = centralPlateau;
            conservationTracker = tracker;
            predictionSystem = prediction;
            uiManager = ui;
            feedback = rxFeedback;
            tablePlacer = placer;
            labEnvironment = envController;
        }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
        }

        private void Start()
        {
            // Adopt pre-placed molecules in the scene if they match (6 H2, 4 O2); otherwise cleanly spawn.
            if (bowlH2 != null) bowlH2.AdoptExistingSceneMolecules();
            if (bowlO2 != null) bowlO2.AdoptExistingSceneMolecules();
            if (bowlProductsH2O != null) bowlProductsH2O.AdoptExistingSceneMolecules();

            int existingH2 = bowlH2 != null ? bowlH2.Count : 0;
            int existingO2 = bowlO2 != null ? bowlO2.Count : 0;

            if (existingH2 != initialH2Count || existingO2 != initialO2Count)
            {
                ResetReaction();
            }
            else
            {
                if (conservationTracker != null)
                    conservationTracker.SetInitialTotals(initialH2Count, initialO2Count);
                if (predictionSystem != null)
                    predictionSystem.ResetPredictionState(Mathf.Min(initialH2Count / 2, initialO2Count) * 2);
                EvaluateReactionState();
            }
        }

        public BowlContainer GetBowlForSpecies(MoleculeSpecies species)
        {
            switch (species)
            {
                case MoleculeSpecies.H2: return bowlH2;
                case MoleculeSpecies.O2: return bowlO2;
                case MoleculeSpecies.H2O: return bowlProductsH2O;
                default: return null;
            }
        }

        public void LoadScenario(int h2Count, int o2Count)
        {
            initialH2Count = Mathf.Clamp(h2Count, 0, 12);
            initialO2Count = Mathf.Clamp(o2Count, 0, 12);
            for (int i = 0; i < ChallengeScenarios.Length; i++)
            {
                if (ChallengeScenarios[i].h2 == initialH2Count && ChallengeScenarios[i].o2 == initialO2Count)
                {
                    ChallengeIndex = i;
                    break;
                }
            }
            ResetReaction();
        }

        public void CycleChallengeScenario()
        {
            ChallengeIndex = (ChallengeIndex + 1) % ChallengeScenarios.Length;
            var next = ChallengeScenarios[ChallengeIndex];
            LoadScenario(next.h2, next.o2);
        }

        public void AddScore(int delta)
        {
            Score = Mathf.Max(0, Score + delta);
            uiManager?.RefreshUI(this);
        }

        public void NotifyWaterPlacedManually(Vector3 bowlWorldPos)
        {
            ManualWaterCount++;
            Score += 10;
            feedback?.PlayWaterPlacedInBowl(bowlWorldPos);
            EvaluateReactionState();
        }

        public void NotifyEquipmentInspected(string title, string detail)
        {
            ActiveInfoTitle = title;
            ActiveInfoBody = detail;
            _infoBannerExpireTime = Time.unscaledTime + 7.5f;
            feedback?.PlayEquipmentInspect();
            uiManager?.RefreshUI(this);
        }

        public void ResetReaction()
        {
            StopAllCoroutines();
            IsAutoBatchRunning = false;
            _hasAlertedCompletion = false;
            CurrentStatus = ReactionStatus.InProgress;

            if (plateau != null) plateau.ClearAll();
            if (bowlH2 != null) bowlH2.ClearAll();
            if (bowlO2 != null) bowlO2.ClearAll();
            if (bowlProductsH2O != null) bowlProductsH2O.ClearAll();

            SpawnMoleculesIntoBowl(prefabMoleculeH2, bowlH2, initialH2Count);
            SpawnMoleculesIntoBowl(prefabMoleculeO2, bowlO2, initialO2Count);

            if (conservationTracker != null)
                conservationTracker.SetInitialTotals(initialH2Count, initialO2Count);

            if (predictionSystem != null)
                predictionSystem.ResetPredictionState(Mathf.Min(initialH2Count / 2, initialO2Count) * 2);

            EvaluateReactionState();
        }

        public void AddReactantMolecule(MoleculeSpecies species, int count = 1)
        {
            if (count <= 0) return;

            if (species == MoleculeSpecies.H2 && prefabMoleculeH2 != null && bowlH2 != null)
            {
                SpawnMoleculesIntoBowl(prefabMoleculeH2, bowlH2, count);
                conservationTracker?.AddInitialAtoms(MoleculeSpecies.H2, count);
            }
            else if (species == MoleculeSpecies.O2 && prefabMoleculeO2 != null && bowlO2 != null)
            {
                SpawnMoleculesIntoBowl(prefabMoleculeO2, bowlO2, count);
                conservationTracker?.AddInitialAtoms(MoleculeSpecies.O2, count);
            }

            _hasAlertedCompletion = false;
            feedback?.PlaySoftTick();
            EvaluateReactionState();
        }

        public void DissociatePlateauMolecules()
        {
            if (plateau == null) return;
            int broken = plateau.DissociateAllOnPlateau();
            if (broken == 0)
            {
                feedback?.PlaySoftTick();
            }
            EvaluateReactionState();
        }

        public void RunAutoBatch()
        {
            if (IsAutoBatchRunning) return;
            StartCoroutine(ExecuteAutoBatchCoroutine());
        }

        private IEnumerator ExecuteAutoBatchCoroutine()
        {
            // Determine whether we can assemble 2 H2 + 1 O2 from bowls + plateau
            int availH = (bowlH2 != null ? bowlH2.Count * 2 : 0) + (plateau != null ? plateau.TotalPlateauHAtoms : 0);
            int availO = (bowlO2 != null ? bowlO2.Count * 2 : 0) + (plateau != null ? plateau.TotalPlateauOAtoms : 0);

            if (availH < 4 || availO < 2)
            {
                EvaluateReactionState();
                yield break;
            }

            IsAutoBatchRunning = true;
            NotifyStateChanged();

            // 1. Pull up to 2 H2 and 1 O2 onto the plateau if not already there
            List<MoleculeController> moved = new List<MoleculeController>();

            while ((plateau.IntactH2Count * 2 + plateau.FreeHCount) < 4 && bowlH2 != null && bowlH2.Count > 0)
            {
                MoleculeController h2 = bowlH2.TakeOne();
                if (h2 != null)
                {
                    plateau.AcceptMolecule(h2);
                    moved.Add(h2);
                }
            }

            while ((plateau.IntactO2Count * 2 + plateau.FreeOCount) < 2 && bowlO2 != null && bowlO2.Count > 0)
            {
                MoleculeController o2 = bowlO2.TakeOne();
                if (o2 != null)
                {
                    plateau.AcceptMolecule(o2);
                    moved.Add(o2);
                }
            }

            bowlH2?.RefreshLayout();
            bowlO2?.RefreshLayout();
            NotifyStateChanged();

            yield return new WaitForSeconds(0.55f);

            // 2. Break bonds step by step (O=O and H-H -> 2 O + 4 H)
            plateau.DissociateAllOnPlateau();
            NotifyStateChanged();

            yield return new WaitForSeconds(0.65f);

            // 3. Recombine into two bent 104.5° H2O molecules
            int formed = 0;
            while (formed < 2 && plateau.TrySynthesizeOneWaterFromFreeAtoms())
            {
                formed++;
                yield return new WaitForSeconds(0.32f);
            }

            IsAutoBatchRunning = false;
            EvaluateReactionState();
        }

        public void OnWaterMoleculeFormed(MoleculeController water)
        {
            if (water == null || bowlProductsH2O == null) return;
            if (IsAutoBatchRunning)
            {
                StartCoroutine(ArcWaterToProductBowlCoroutine(water));
            }
            else
            {
                // Manual synthesis: keep H2O grabbable (or in user's hand) so they place it in the H2O bowl.
                water.SetAnimating(false);
                water.SetGrabbable(true);
                if (!water.IsGrabbed)
                    water.GlideTo(water.transform.position, water.transform.rotation, 10f);
                EvaluateReactionState();
            }
        }

        private IEnumerator ArcWaterToProductBowlCoroutine(MoleculeController water)
        {
            if (water == null || bowlProductsH2O == null) yield break;

            water.SetAnimating(true);
            Vector3 startPos = water.transform.position;
            Quaternion startRot = water.transform.rotation;
            Vector3 endPos = bowlProductsH2O.GetNextSlotWorldPosition();

            float duration = 0.55f;
            float t = 0f;
            while (t < duration)
            {
                if (water == null) yield break;
                t += Time.deltaTime;
                float u = Mathf.Clamp01(t / duration);
                float smooth = u * u * (3f - 2f * u);
                Vector3 pos = Vector3.Lerp(startPos, endPos, smooth);
                pos.y += Mathf.Sin(smooth * Mathf.PI) * 0.14f;
                water.transform.position = pos;
                water.transform.rotation = Quaternion.Slerp(startRot, bowlProductsH2O.transform.rotation, smooth);
                yield return null;
            }

            if (water != null)
            {
                water.SetAnimating(false);
                bowlProductsH2O.AddMolecule(water, instant: false);
            }
            EvaluateReactionState();
        }

        public void NotifyStateChanged()
        {
            EvaluateReactionState();
        }

        public void EvaluateReactionState()
        {
            int bowlH2Count = bowlH2 != null ? bowlH2.Count : 0;
            int bowlO2Count = bowlO2 != null ? bowlO2.Count : 0;
            int productsCount = bowlProductsH2O != null ? bowlProductsH2O.Count : 0;

            int remHAtoms = bowlH2Count * 2 + (plateau != null ? plateau.TotalPlateauHAtoms : 0);
            int remOAtoms = bowlO2Count * 2 + (plateau != null ? plateau.TotalPlateauOAtoms : 0);

            bool canMakeAnotherH2O = remHAtoms >= 2 && remOAtoms >= 1;
            bool canMakeFullBatch = remHAtoms >= 4 && remOAtoms >= 2;

            bool noPendingWater = plateau == null || plateau.PendingH2OCount == 0;
            if (productsCount > 0 && noPendingWater && !canMakeAnotherH2O && !canMakeFullBatch)
            {
                if (remHAtoms == 0 && remOAtoms == 0)
                {
                    CurrentStatus = ReactionStatus.StoichiometricComplete;
                    bowlH2?.UpdateLabel("Épuisé");
                    bowlO2?.UpdateLabel("Épuisé");
                }
                else if (remHAtoms < 2 && remOAtoms >= 1)
                {
                    CurrentStatus = ReactionStatus.H2Limiting;
                    bowlH2?.UpdateLabel("LIMITANT");
                    bowlO2?.UpdateLabel("EXCÈS");
                }
                else if (remOAtoms < 1 && remHAtoms >= 2)
                {
                    CurrentStatus = ReactionStatus.O2Limiting;
                    bowlH2?.UpdateLabel("EXCÈS");
                    bowlO2?.UpdateLabel("LIMITANT");
                }
                else
                {
                    CurrentStatus = ReactionStatus.InProgress;
                }

                if (CurrentStatus != ReactionStatus.InProgress && !_hasAlertedCompletion)
                {
                    _hasAlertedCompletion = true;
                    feedback?.PlayLimitingAlert();
                }
            }
            else
            {
                CurrentStatus = ReactionStatus.InProgress;
                bowlH2?.UpdateLabel();
                bowlO2?.UpdateLabel();
            }

            bowlProductsH2O?.UpdateLabel();
            plateau?.UpdateLabel();
            uiManager?.RefreshUI(this);
        }

        private void SpawnMoleculesIntoBowl(MoleculeController prefab, BowlContainer bowl, int count)
        {
            if (prefab == null || bowl == null) return;
            for (int i = 0; i < count; i++)
            {
                MoleculeController mol = Instantiate(prefab, bowl.transform);
                bowl.AddMolecule(mol, instant: true);
            }
        }
    }
}
