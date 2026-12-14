# ReactifLimitant_AR — Identifier le Réactif Limitant (2 H₂ + O₂ → 2 H₂O)

Application éducative de Réalité Augmentée (Passthrough AR) / Mixte réalisée sous **Unity 6.3 LTS (`6000.3.30f1`)** avec **OpenXR** et **Meta OpenXR (`com.unity.xr.meta-openxr 2.7.0`)** pour **Meta Quest 3**, également testable directement sur PC Windows (Souris/Clavier et Meta Quest Link).

## Objectif pédagogique
Illustrer la notion de **réactif limitant**, de **réactif en excès**, la **géométrie de l'eau (angle 104,5°)** et la **conservation des atomes** sur la réaction :

$$2\,\text{H}_2 + \text{O}_2 \rightarrow 2\,\text{H}_2\text{O}$$

Avec un stock initial de **6 H₂** et **4 O₂** :
- Production maximale : **6 H₂O**
- **H₂** : **0 restant** → Réactif limitant
- **O₂** : **1 restant** → Réactif en excès

## Fonctionnalités principales
- **Mode Passthrough AR (Meta Quest 3)** : caméra transparente (`RGBA = (0,0,0,0)`) avec `ARCameraManager` (`ARCameraFeature`) pour manipuler les molécules sur votre table réelle.
- **Portail Hybride vers le Centre de Recherche 3D** : traverser le portail (ou cliquer sur *Entrer Labo 3D*) désactive le Passthrough et vous immerge dans un laboratoire complet de 4 ailes (Hall Central de Synthèse, Aile Spectroscopie/Analyse, Aile Électrolyse/Cryogénie, Aile Contrôle/Conférence) animé par des chercheurs.
- **Interaction complète** :
  - **Meta Quest 3 / Quest Link** : manettes Touch Plus / Touch Pro (`Grip`/`Trigger`/Joystick + Téléportation) et suivi des mains (`XR Hands` + `MetaHandTrackingAim`).
  - **PC Windows (Souris & Clavier)** : glisser-déposer à la souris, cassure des liaisons par clic, navigation `ZQSD` / `WASD` / molette et caméra clic droit.
- **Mode Prédiction** : permet aux étudiants de prédire la quantité d'eau produite et le réactif limitant avant de lancer la réaction ou d'ajouter `+1 H₂` / `+1 O₂`.

## Structure du projet (`Assets/_Project/`)
- `Scripts/Core/` : `ReactionManager.cs`, `AtomConservationTracker.cs`, `PredictionSystem.cs`
- `Scripts/Chemistry/` : `MoleculeController.cs`, `AtomNode.cs`, `BondVisual.cs`
- `Scripts/Interaction/` : `BowlContainer.cs`, `AssemblyPlateau.cs`, `XRGrabAdapter.cs`, `MouseDragFallback.cs`, `TableAnchorPlacer.cs`, `LabEnvironmentController.cs`, `LabPortalTrigger.cs`, `ResearcherNPC.cs`, `LabPropSpinner.cs`
- `Scripts/UI/` : `SpatialUIManager.cs`, `FloatingLabel.cs`
- `Scripts/AudioVFX/` : `ReactionFeedback.cs`
- `Scripts/Editor/` : `Quest3BuildTool.cs` (menu *Tools > ReactifLimitant > Build Meta Quest 3 APK*)
- `Scenes/ReactifLimitant_AR.unity` : Scène principale.

## Prérequis & Build
- **Unity Editor** : `6000.3.30f1` avec module **Android Build Support**.
- **Meta Quest 3 (APK autonome)** : Profil actif `Android_Quest3` (`Android`, `ARM64`, `IL2CPP`, `Vulkan`, `API Level 32`, `GameActivity`). *(Sous Windows, ouvrez le projet depuis un chemin sans accents pour les outils Android NDK/Gradle).*
- **Test PC / Meta Quest Link** : `InitManagerOnStart` activé sur Standalone OpenXR ; lancez Play Mode avec Quest Link / Air Link connecté ou directement à la souris/clavier.
