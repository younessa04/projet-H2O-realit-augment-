# ReactifLimitant_AR — Identifier le Réactif Limitant (2 H₂ + O₂ → 2 H₂O)

Application éducative de Réalité Augmentée / Mixte réalisée sous **Unity 6.3 LTS (`6000.3.30f1`)** avec **OpenXR** et le **Magic Leap 2 SDK (`com.magicleap.unitysdk 2.6.0`)**.

## Objectif pédagogique
Illustrer la notion de **réactif limitant**, de **réactif en excès**, la **géométrie de l'eau (angle 104,5°)** et la **conservation des atomes** sur la réaction :

$$2\,\text{H}_2 + \text{O}_2 \rightarrow 2\,\text{H}_2\text{O}$$

Avec un stock initial de **6 H₂** et **4 O₂** :
- Production maximale : **6 H₂O**
- **H₂** : **0 restant** → Réactif limitant
- **O₂** : **1 restant** → Réactif en excès

## Fonctionnalités principales
- **Mode AR Optique (Magic Leap 2)** : affichage transparent (`RGBA = (0,0,0,0)`) avec **Segmented Dimmer (`AlphaBlend`)** et table de manipulation moléculaire.
- **Portail Hybride vers le Centre de Recherche 3D** : traverser le portail (ou cliquer sur *Entrer Labo 3D*) active le **Global Dimmer** et ouvre un laboratoire complet de 4 ailes (Hall Central de Synthèse, Aile Spectroscopie/Analyse, Aile Électrolyse/Cryogénie, Aile Contrôle/Conférence) animé par des chercheurs.
- **Interaction complète** :
  - **Magic Leap 2** : Manette (`MagicLeapControllerProfile`) et suivi des mains (`XR Hands`).
  - **PC Windows (Souris & Clavier)** : glisser-déposer à la souris, cassure des liaisons par clic, navigation `ZQSD` / `WASD` / molette et caméra clic droit.
- **Mode Prédiction** : permet aux étudiants de prédire la quantité d'eau produite et le réactif limitant avant de lancer la réaction ou d'ajouter `+1 H₂` / `+1 O₂`.

## Structure du projet (`Assets/_Project/`)
- `Scripts/Core/` : `ReactionManager.cs`, `AtomConservationTracker.cs`, `PredictionSystem.cs`
- `Scripts/Chemistry/` : `MoleculeController.cs`, `AtomNode.cs`, `BondVisual.cs`
- `Scripts/Interaction/` : `BowlContainer.cs`, `AssemblyPlateau.cs`, `XRGrabAdapter.cs`, `MouseDragFallback.cs`, `TableAnchorPlacer.cs`, `LabEnvironmentController.cs`, `LabPortalTrigger.cs`, `ResearcherNPC.cs`, `LabPropSpinner.cs`
- `Scripts/UI/` : `SpatialUIManager.cs`, `FloatingLabel.cs`
- `Scripts/AudioVFX/` : `ReactionFeedback.cs`
- `Scenes/ReactifLimitant_AR.unity` : Scène principale.

## Prérequis & Build
- **Unity Editor** : `6000.3.30f1` avec module **Android Build Support**.
- **Magic Leap 2** : Profil actif `Android_MagicLeap2` (`Android`, `X86_64`, `IL2CPP`, `Vulkan`, `API Level 29`, Entry Point `Activity`).
- **PC Windows** : compatible Play Mode et export Standalone 64 bits via `MouseDragFallback`.
