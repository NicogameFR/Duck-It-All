# Duck It All! — Contexte projet pour Claude Code

## Vue d'ensemble
Jeu idle clicker 2D pixel art sur une ferme de canards texane. Le joueur incarne James Ducker et accumule des canards (jusqu'à 8 milliards) en cliquant et en améliorant des machines de production.

Cours : GL01 — UTT  
Équipe : Baptiste (lead/PM), Mathis Duchastellier (art), Khalifa NEBTI (dev), Arnaud COURTINE (son/QA)

---

## Stack technique

- **Moteur** : Unity 2022.3.62f1–62f3, **Built-In Render Pipeline** (jamais URP)
- **Scripting** : Visual Scripting 1.9.11 (prioritaire) + C# autorisé
- **Contrôle de version** : Git + Git LFS, GitHub Desktop
- **Art** : Aseprite / LibreSprite, Python + Pillow pour génération programmatique
- **PDF/docs** : ReportLab

---

## Conventions de code

### Commits (Conventional Commits)
```
<type>(<scope>): <description>
```
Types : `feat`, `fix`, `docs`, `style`, `refactor`, `test`, `chore`  
Exemple : `feat(machines): add DuckMachine upgrade system`

### C#
- `[SerializeField]` pour exposer les champs privés à l'Inspector
- `long` pour le compteur de canards (pas `int` — overflow à 2 milliards)
- Scripts principaux : `DuckMachine.cs`, `PlayerDuckCounter.cs`
- Singleton `DontDestroyOnLoad` pour `DuckCounter` et audio

### Unity
- **Tri Y** : Custom Axis, pivots Bottom sur les GameObjects décoratifs
- **Sorting layers** : `Entities` pour les objets décoratifs extraits du Tilemap
- **Tilemaps** : ne participent pas au Y-sorting — extraire les objets hauts en GameObjects
- **Input** : Active Input Handling = "Both" (legacy `GetAxis` + nouveau système)
- **Colliders** : `Is Trigger` → utiliser `On Trigger Enter 2D` (pas Collision)
- **Préfabs** : utiliser pour tout objet réutilisable

---

## Architecture du jeu

### Bâtiments (5 machines)
1. Quack-O-Matic
2. Mare à canards
3. Poulailler
4. Derrick à canards
5. Saloon à canards

Chaque bâtiment a **6 tiers visuels** :
- Palier 0 : état verrouillé/cassé
- Paliers 1–5 : upgrades progressives

### Production
- Ratio ×60–80 entre chaque bâtiment
- Objectif : 8 milliards de canards en ~30 minutes de session
- Type `long` obligatoire pour le compteur

### Sprites pixel art
- Taille native : 52×56 px (Quack-O-Matic)
- PPU : 16, Filter Mode : Point, Compression : None
- Palette : tons chauds (bois `#794400 → #975F2E → #C37C14`, contours `#2B110A`)
- Style : Stardew Valley-inspired, contours fins sombres

---

## Pièges connus

| Problème | Solution |
|---|---|
| Tile bleeding | Filter Mode = Point, puis Pixel Perfect Camera |
| Y-sort cassé sur Tilemap | Extraire en GameObject avec pivot Bottom |
| `GetAxis` ne marche pas | Active Input Handling = "Both" |
| Audio perdu entre scènes | `DontDestroyOnLoad` + destroy après durée du clip |
| Overflow compteur canards | Utiliser `long`, jamais `int` |
| Visual Scripting planté | Sauvegarder les graphs fréquemment |

---

## Roadmap versions
- **v1.0** : MVP — clic, production, 5 machines
- **v1.1** : Machines visuelles complètes (tous tiers)
- **v1.2** : Système de sauvegarde
- **v1.3** : Feedback & déblocage
- **v1.4** : Cinématique d'intro (7 tableaux, histoire de James Ducker)

---

## Une scène par personne à la fois
Éviter les conflits Git : ne pas éditer la même scène simultanément.
