# 🦆 Duck It All!

> *« Collect ducks. Forget everything else. »*

Un idle clicker 2D en pixel art, se déroulant dans une ferme texane. Incarnez **James Ducker**, un fermier qui, accompagné de son fidèle canard **Frédéric**, va faire de la collection de canards son unique obsession.

![Unity](https://img.shields.io/badge/Unity-2022.3.62f3-black?logo=unity)
![URP](https://img.shields.io/badge/Render-URP%202D-blue)
![Status](https://img.shields.io/badge/status-MVP%20in%20development-orange)
![License](https://img.shields.io/badge/license-Academic-lightgrey)

---

## 📖 Sommaire

- [À propos](#-à-propos)
- [Gameplay](#-gameplay)
- [Équipe](#-équipe)
- [Stack technique](#%EF%B8%8F-stack-technique)
- [Installation](#-installation)
- [Workflow Git](#-workflow-git)
- [Structure du projet](#-structure-du-projet)
- [Roadmap](#%EF%B8%8F-roadmap)
- [Documentation](#-documentation)
- [Contact](#-contact)

---

## 🎯 À propos

**Duck It All!** est développé dans le cadre du cours **GL01** (Génie Logiciel) à l'UTT. Le projet combine :

- Un **développement de jeu vidéo** complet (du concept au MVP jouable)
- Une **démarche de gestion de projet** rigoureuse (RACI, OBS, WBS, planning)

Le jeu est un clin d'œil humoristique au *« F\*ck It All! »* : une satire de la société de productivité où la seule chose qui compte finit par être la collection de canards.

### Pitch narratif

James Ducker, fermier texan ayant tout perdu après la tempête, trouve un réconfort inattendu dans la présence d'un petit canard abandonné : **Frédéric**. Au fil du temps, sa passion pour les canards devient une obsession absorbante, transformant sa ferme en empire avicole.

---

## 🎮 Gameplay

### Boucle principale (MVP v1.0)

1. **Cliquer** pour collecter des canards (un canard = un clic)
2. **Acheter des machines** qui produisent des canards automatiquement
3. **Améliorer** les machines pour augmenter la production
4. **Débloquer** de nouveaux types de canards (rareté croissante)
5. **Progresser** à travers différents paliers de ferme

### Fonctionnalités MVP

- 🖱️ Système de clic avec feedback visuel et sonore
- 🏭 3 paliers de machines de production
- 🦆 1 canard standard + 6 variants rares
- 💰 Compteur de canards et de ressources (HUD)
- 🎵 Musique d'ambiance et bruitages
- 🎬 Cinématique d'introduction (7 tableaux)
- 🗺️ Intérieur de ferme + map extérieure

### Post-MVP (v1.1+)

- ⚙️ **Auto-production / Idle** (priorité n°1 post-MVP)
- 🌙 Cycle jour/nuit
- 🏆 Succès et progression
- 💾 Sauvegarde locale

---

## 👥 Équipe

| Rôle | Membre | Responsabilités principales |
|------|--------|------------------------------|
| 🎯 **Lead & Référent pédagogique** | **Baptiste** | Coordination équipe, contact professeur, gestion projet, GDD |
| 🎨 **Artiste** | **Mathis Duchastellle** | Graphismes, tilesets, UI |
| 💻 **Développeur** | **Khalifa NEBTI** | Scripts Unity, mécaniques de jeu |
| 🎵 **Sound & QA** | **Arnaud COURTINE** | Musique, bruitages, tests et debug |

> *La répartition complète des tâches est détaillée dans la matrice RACI et l'OBS du projet.*

---

## 🛠️ Stack technique

### Moteur & rendu

- **Unity 2022.3.62f3 LTS** (obligatoire — même version pour toute l'équipe)
- **Universal Render Pipeline (URP)** — template 2D
- **2D Lights** pour les effets atmosphériques (glow, ambiance, cycle jour/nuit à terme)

### Outils

| Usage | Outil |
|-------|-------|
| Versioning | **Git + GitHub** (+ Git LFS pour les assets) |
| Client Git | **GitHub Desktop** |
| Gestion de tâches | **Trello** |
| Documentation | **Markdown** + Google Docs |
| Graphismes | **Aseprite**, **Gemini** (prompts assets) |
| Audio | *À définir* |
| Livrables projet | **Python + openpyxl** (Excel RACI/OBS) |

---

## 🚀 Installation

### Prérequis

- **Unity Hub** avec **Unity 2022.3.62f3 LTS** installé
- **Git** (≥ 2.14)
- **Git LFS** (inclus dans GitHub Desktop)
- **GitHub Desktop** (recommandé) — [desktop.github.com](https://desktop.github.com)

### Cloner le projet

#### Option A — avec GitHub Desktop (recommandé)

1. Ouvrir GitHub Desktop
2. `File → Clone repository → URL`
3. Coller : `https://github.com/<pseudo>/duck-it-all.git`
4. Choisir un dossier local
5. Attendre le téléchargement (y compris les fichiers LFS)

#### Option B — en ligne de commande

```bash
git clone https://github.com/<pseudo>/duck-it-all.git
cd duck-it-all
git lfs pull
```

### Ouvrir le projet dans Unity

1. Lancer **Unity Hub**
2. `Open → Add project from disk`
3. Sélectionner le dossier `duck-it-all`
4. Vérifier que Unity **2022.3.62f3** est bien utilisée
5. Ouvrir la scène principale : `Assets/Scenes/Main.unity`

> ⚠️ Le premier chargement est long : Unity réimporte tous les assets et génère le dossier `Library/` localement.

### Configuration Unity à vérifier

`Edit → Project Settings → Editor`

- **Version Control Mode** → `Visible Meta Files`
- **Asset Serialization Mode** → `Force Text`

Ces réglages sont **obligatoires** pour le versioning : sans eux, les scènes et meta-files deviennent impossibles à merger.

---

## 🔀 Workflow Git

### Règle d'or

> **Toujours `Pull` avant d'ouvrir Unity. Toujours `Commit + Push` avant de fermer.**

### Branches

- `main` → branche stable (version démontrable au prof)
- `dev` → branche d'intégration
- `feature/<nom>` → développements individuels
- `fix/<nom>` → corrections de bugs

### Règles pour éviter les conflits

1. **Une scène `.unity` = une personne à la fois**
   Les scènes se mergent très mal. Découper le jeu en plusieurs scènes (menu, ferme, UI) pour que chacun travaille sur la sienne.

2. **Travailler sur sa branche `feature/*`**
   Ne jamais commit directement sur `main`.

3. **Commits atomiques et messages clairs**
   - ✅ `feat(duck): add rare golden duck spawn logic`
   - ❌ `updates`

4. **Pull Request pour merger vers `dev` / `main`**
   Relecture par un autre membre avant validation.

5. **Git LFS** est activé pour :
   `.psd` `.png` `.jpg` `.wav` `.mp3` `.ogg` `.fbx` `.aseprite` `.unity` `.asset` `.anim` `.mp4`

### Convention de commit

Format recommandé : [Conventional Commits](https://www.conventionalcommits.org/)

```
<type>(<scope>): <description courte>

[corps optionnel]
```

**Types utilisés :**
- `feat` : nouvelle fonctionnalité
- `fix` : correction de bug
- `art` : assets graphiques
- `audio` : ajout/modif audio
- `docs` : documentation
- `refactor` : refactoring code
- `chore` : configuration, outillage

**Exemples :**
```
feat(ui): add duck counter to HUD
art(machines): add tier 2 production machine sprite
fix(click): prevent double-click counting twice
docs(readme): update install instructions
```

---

## 📁 Structure du projet

```
duck-it-all/
├── Assets/
│   ├── Animations/        # Animations Unity
│   ├── Audio/             # Musiques et bruitages
│   │   ├── Music/
│   │   └── SFX/
│   ├── Materials/         # Matériaux URP
│   ├── Prefabs/           # Préfabs (canards, machines, UI)
│   ├── Scenes/            # Scènes du jeu
│   │   ├── MainMenu.unity
│   │   ├── Farm.unity
│   │   └── Cinematic.unity
│   ├── Scripts/           # Code C#
│   │   ├── Core/
│   │   ├── Gameplay/
│   │   ├── UI/
│   │   └── Audio/
│   ├── Sprites/           # Sprites et tilesets
│   │   ├── Characters/
│   │   ├── Ducks/
│   │   ├── Machines/
│   │   ├── Tilesets/
│   │   └── UI/
│   └── Settings/          # Config URP
├── Packages/              # Dépendances Unity
├── ProjectSettings/       # Paramètres du projet
├── Docs/                  # Documentation projet (GDD, RACI, OBS…)
├── .gitignore
├── .gitattributes         # Config Git LFS
└── README.md
```

---

## 🗺️ Roadmap

### ✅ v0.5 — Pré-production *(en cours)*

- Rédaction du **GDD** (Game Design Document)
- Livrables PM : **RACI**, **OBS**, **WBS**
- Prompts assets (Gemini)
- **Storyboard** MVP
- **Cinématique** : 7 tableaux structurés

### 🚧 v1.0 — MVP *(objectif GL01)*

- [ ] Setup projet Unity + URP
- [ ] Assets graphiques (canards + James Ducker)
- [ ] Assets graphiques (machines + tilesets)
- [ ] HUD / UI / Compteur
- [ ] Déplacement et gestion des écrans
- [ ] Interaction (clic + achat machines)
- [ ] Musique et bruitages
- [ ] Cinématique d'introduction intégrée
- [ ] Tests et debug

### 🔮 v1.1 — Post-MVP (priorité)

- [ ] Système d'**auto-production (idle)**
- [ ] Sauvegarde locale

### 🌙 v1.2+

- [ ] Cycle jour/nuit (utilisation des 2D Lights URP)
- [ ] Canards rares supplémentaires
- [ ] Succès et progression

### 🐔 v2.0 — Vision long terme

- Extension de la ferme (nouvelles zones)
- Événements aléatoires
- Skins et personnalisation

---

## 📚 Documentation

Toute la documentation projet est dans le dossier `Docs/` ou sur le Drive de l'équipe :

| Document | Description |
|----------|-------------|
| **GDD** | Game Design Document complet (TOP / MVP / Roadmap) |
| **RACI** | Matrice de responsabilités (11 lots) |
| **OBS** | Organizational Breakdown Structure |
| **WBS** | Work Breakdown Structure |
| **Storyboard** | Parcours joueur MVP |
| **Cinematic** | 7 tableaux de l'intro |

---

## 📜 Licence

Projet académique réalisé dans le cadre du cours **GL01** à l'UTT.
Tous les assets graphiques et audio sont la propriété de leurs auteurs respectifs au sein de l'équipe.

---

## 📞 Contact

Pour toute question concernant le projet :

- **Référent équipe** : Baptiste *(contact principal avec le professeur)*
- **Repository** : [github.com/\<pseudo\>/duck-it-all](https://github.com/)

---

<p align="center">
  <i>Made with 🦆 by l'équipe Duck It All! — UTT GL01</i>
</p>