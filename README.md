# ReactifLimitant_AR — Identifier le Réactif Limitant (2 H₂ + O₂ → 2 H₂O)

Application éducative de Réalité Augmentée / Mixte et Virtuelle réalisée sous **Unity 6 (`6000.0.85f2`)** avec **OpenXR**, **Unity OpenXR Meta (`com.unity.xr.meta-openxr 2.7.0`)**, **XR Interaction Toolkit** et **XR Hands**, compatible **Meta Quest 3** (APK autonome Passthrough AR + Meta Horizon Link PC VR) et **PC Souris / Clavier**.

## Objectif pédagogique
Illustrer la notion de **réactif limitant**, de **réactif en excès**, la **géométrie coudée de l'eau (angle 104,5°)** et la **loi de conservation des atomes** sur la réaction :

$$2\,\text{H}_2 + \text{O}_2 \rightarrow 2\,\text{H}_2\text{O}$$

Scénario initial (**Défi 1 : 6 H₂ + 4 O₂**) :
- Production maximale : **6 H₂O**
- **H₂** : **0 restant** → **Réactif limitant**
- **O₂** : **1 restant** → **Réactif en excès**
- **4 défis stœchiométriques cyclables** : `6 H₂ + 4 O₂`, `6 H₂ + 2 O₂`, `4 H₂ + 2 O₂` (stœchiométrique), `5 H₂ + 3 O₂`.

## Fonctionnalités principales
- **Synthèse moléculaire interactive & manipulation à 2 mains** :
  - Saisie de `H₂` et `O₂` depuis leurs bols respectifs (placement automatique à plat sans superposition).
  - **Cassure à 2 mains (Manettes Quest 3 ou Hand Tracking)** : saisissez les deux extrémités d'une molécule `H₂` ou `O₂` avec vos **deux mains** et écartez-les → la liaison (`H-H` ou `O=O`) s'étire visuellement avec retour haptique puis se brise en plaçant directement **1 atome libre dans chaque main** !
  - **Soudure / Liaison à 2 mains** : tenez `O` dans une main et `H` dans l'autre puis rapprochez vos mains → ils se soudent magnétiquement en un radical `O–H` relié par une liaison 3D dans votre main ; approchez un 2ᵉ atome `H` avec l'autre main pour former instantanément la molécule coudée `H₂O (104,5°)` dans votre main, prête à déposer dans le **Bol Produits** (`+10 pts`).
  - Coaching étape par étape (`[Étape 1/4]` à `[Étape 4/4]`), **Lot Auto** de démonstration, **Mode Prédiction / Quiz** avec score et série.
- **Portail Hybride AR ↔ Centre de Recherche 3D (4 ailes)** :
  - Démarrage en **Passthrough AR** devant le portail du laboratoire.
  - Traverser le portail (ou cliquer sur *Entrer Labo 3D*) ouvre un centre scientifique complet avec **5 chercheurs interactifs** (`Dr. Youssef`, `Prof. Karim`, `Sara`, `Ing. Amine`, `Dr. Salma`) et **5 équipements de laboratoire interactifs** (*Spectromètre UV-Vis / Raman*, *Microscope Moléculaire*, *Colonne d'Électrolyse*, *Moniteur de Contrôle*, *Modèle Géant H₂O*).

---

## Guide de test rapide

### 1. Récupérer et ouvrir le projet
```bash
git clone https://github.com/younessa04/projet-H2O-realit-augment-.git
```
1. Ouvrir le dossier dans **Unity Hub** avec **Unity 6 (`6000.0.85f2`)** (module *Android Build Support* installé si génération d'APK souhaitée).
2. Ouvrir la scène principale : `Assets/_Project/Scenes/ReactifLimitant_AR.unity`.

### 2. Tester en direct sur Meta Quest 3 via **Meta Horizon Link / Air Link** (PC compatible VR)
1. Sur le PC, ouvrir l'application **Meta Horizon Link** → *Paramètres → Général* → vérifier que **Exécution OpenXR (OpenXR Runtime)** est défini sur Meta.
2. Connecter le **Meta Quest 3** au PC via **Quest Link** (câble) ou **Air Link** (Wi-Fi).
3. Dans Unity, cliquer dans la barre de menu supérieure sur :
   `Tools → ReactifLimitant → Activer Meta Horizon Link (PC VR Play Mode)`
4. Cliquer sur **Play ▶** dans Unity : la scène s'affiche directement dans le casque avec suivi des manettes Quest 3 Touch Plus et des mains !

### 3. Générer et installer l'APK autonome Meta Quest 3 (Vrai Passthrough AR sans PC)
1. *(Note Windows : assurez-vous que le chemin du dossier projet ne contient pas d'accents comme `é` lors d'un build Android Gradle).*
2. Dans Unity, cliquer sur :
   `Tools → ReactifLimitant → Build Meta Quest 3 APK`
3. L'APK `Builds/ReactifLimitant_Quest3.apk` (`ARM64`, `Android API 32`, `GameActivity`, `OpenXR Meta Passthrough`) est générée.
4. Installer sur le casque en Mode Développeur via **SideQuest** ou `adb install -r Builds/ReactifLimitant_Quest3.apk`.

### 4. Tester sur PC sans casque (Souris + Clavier)
1. Dans Unity, cliquer sur :
   `Tools → ReactifLimitant → Mode PC Souris-Clavier (Sans Casque)`
2. Cliquer sur **Play ▶** :
   - **Clic gauche maintenu** : saisir et déplacer les molécules / atomes / `H₂O` vers le plateau ou les bols.
   - **Clic gauche simple** : casser une liaison sur le plateau, activer le portail, parler à un chercheur ou inspecter un équipement.
   - **Touche `E`** : interagir avec le chercheur ou l'équipement le plus proche dans le labo 3D.
   - **`ZQSD` / `WASD` / Flèches** : se déplacer dans le laboratoire ; **Clic droit maintenu** : orienter la caméra.

---

## Structure du projet (`Assets/_Project/`)
- `Scripts/Core/` : `ReactionManager.cs`, `AtomConservationTracker.cs`, `PredictionSystem.cs`
- `Scripts/Chemistry/` : `MoleculeController.cs`, `AtomNode.cs`, `BondVisual.cs`
- `Scripts/Interaction/` : `BowlContainer.cs`, `AssemblyPlateau.cs`, `XRGrabAdapter.cs`, `MouseDragFallback.cs`, `TableAnchorPlacer.cs`, `LabEnvironmentController.cs`, `LabPortalTrigger.cs`, `ResearcherNPC.cs`, `LabEquipmentInteractive.cs`, `LabPropSpinner.cs`
- `Scripts/UI/` : `SpatialUIManager.cs`, `FloatingLabel.cs`
- `Scripts/AudioVFX/` : `ReactionFeedback.cs`
- `Scripts/Editor/` : `MetaQuest3BuildTool.cs`, `MagicLeap2BuildTool.cs`
- `Scenes/ReactifLimitant_AR.unity` : Scène principale.
