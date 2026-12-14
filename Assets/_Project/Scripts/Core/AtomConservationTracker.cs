using UnityEngine;

namespace ReactifLimitant
{
    /// <summary>
    /// Tracks conservation of Hydrogen and Oxygen atoms across initial reactants, bowls, plateau, and H2O products.
    /// </summary>
    [DisallowMultipleComponent]
    public class AtomConservationTracker : MonoBehaviour
    {
        [SerializeField] private BowlContainer bowlH2;
        [SerializeField] private BowlContainer bowlO2;
        [SerializeField] private BowlContainer bowlProductsH2O;
        [SerializeField] private AssemblyPlateau plateau;

        public int InitialHAtoms { get; private set; }
        public int InitialOAtoms { get; private set; }

        public int CurrentHInBowls => bowlH2 != null ? bowlH2.Count * 2 : 0;
        public int CurrentOInBowls => bowlO2 != null ? bowlO2.Count * 2 : 0;

        public int CurrentHOnPlateau => plateau != null ? plateau.TotalPlateauHAtoms : 0;
        public int CurrentOOnPlateau => plateau != null ? plateau.TotalPlateauOAtoms : 0;

        public int CurrentHInProducts => bowlProductsH2O != null ? bowlProductsH2O.Count * 2 : 0;
        public int CurrentOInProducts => bowlProductsH2O != null ? bowlProductsH2O.Count : 0;

        public int CurrentTotalH => CurrentHInBowls + CurrentHOnPlateau + CurrentHInProducts;
        public int CurrentTotalO => CurrentOInBowls + CurrentOOnPlateau + CurrentOInProducts;

        public bool IsConserved => CurrentTotalH == InitialHAtoms && CurrentTotalO == InitialOAtoms;

        public void InitializeReferences(BowlContainer h2, BowlContainer o2, BowlContainer h2o, AssemblyPlateau assemblyPlateau)
        {
            bowlH2 = h2;
            bowlO2 = o2;
            bowlProductsH2O = h2o;
            plateau = assemblyPlateau;
        }

        public void SetInitialTotals(int h2Molecules, int o2Molecules)
        {
            InitialHAtoms = Mathf.Max(0, h2Molecules) * 2;
            InitialOAtoms = Mathf.Max(0, o2Molecules) * 2;
        }

        public void AddInitialAtoms(MoleculeSpecies species, int moleculeCount = 1)
        {
            if (species == MoleculeSpecies.H2)
                InitialHAtoms += moleculeCount * 2;
            else if (species == MoleculeSpecies.O2)
                InitialOAtoms += moleculeCount * 2;
        }

        public string BuildSummaryText()
        {
            string status = IsConserved
                ? "<color=#4ADE80>[OK] Conservation vérifiée</color>"
                : "<color=#FBBF24>[!] En transition</color>";

            return
                $"<b>Bilan de conservation des atomes</b>  {status}\n" +
                $"• Hydrogène (H) : Avant = <b>{InitialHAtoms}</b>  |  Actuel = <b>{CurrentTotalH}</b> " +
                $"(Bol: {CurrentHInBowls}, Plateau: {CurrentHOnPlateau}, H<sub>2</sub>O: {CurrentHInProducts})\n" +
                $"• Oxygène (O)   : Avant = <b>{InitialOAtoms}</b>  |  Actuel = <b>{CurrentTotalO}</b> " +
                $"(Bol: {CurrentOInBowls}, Plateau: {CurrentOOnPlateau}, H<sub>2</sub>O: {CurrentOInProducts})";
        }
    }
}
