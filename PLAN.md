# PLAN.md — Couche logique « Duck It All! »

> Passe autonome (Claude Code) — branche `feat/couche-logique-idle` — 2026-06-12
> Objectif : livrer l'intégralité de la couche logique de l'idle clicker en C#, balancée par
> simulation, sauvegardée, avec feedback, et documenter les seules actions manuelles restantes
> dans `SETUP_UNITY.md`.

---

## 0. État des lieux & correspondance des noms

Le code réel a évolué depuis la rédaction du CLAUDE.md. Les noms « historiques » de la mission
correspondent aux fichiers suivants — **on étend l'existant, on ne crée pas de doublon** :

| Nom mission / CLAUDE.md | Fichier réel | État |
|---|---|---|
| `MachineData` | `Assets/Scripts/Buildings/BuildingData.cs` (ScriptableObject) | ✅ existant, 5 assets remplis |
| `DuckMachine.cs` | `Assets/Scripts/Buildings/Building.cs` | ✅ existant → étendu |
| `PlayerDuckCounter.cs` | `Assets/Scripts/DuckCounter.cs` | ✅ existant → étendu |
| `MachineUI.cs` | `Assets/Scripts/Buildings/BuildingUpgradeUI.cs` (embarqué dans `Building.prefab`) | ✅ existant → enrichi |
| — | `Assets/Scripts/Buildings/BuildingManager.cs` (paliers + production idle inter-scènes) | ✅ existant → étendu |
| `Machine.cs` + `UpgradeMenuUI.cs` | ancien prototype | ⚠️ référencés par **aucune** scène (vérifié par GUID) → laissés intacts, suppression = décision d'équipe |

Les 5 machines (Quack-O-Matic, Mare, Poulailler, Derrick, Saloon) ont déjà leurs
`BuildingData` (6 paliers × 4 frames chacun) et sont placées dans `Ferme.unity`.

## 1. Ordre d'implémentation (1 commit par système)

| # | Système | Fichiers | Commit |
|---|---|---|---|
| 1 | Plan | `PLAN.md` | `docs(plan): add autonomous build plan` |
| 2 | Compteur global | `DuckCounter.cs` (événements, API de restauration) | `feat(counter): …` |
| 3 | Machines | `Building.cs`, `BuildingManager.cs` (événements, API save, plus d'input local) | `feat(machines): …` |
| 4 | Clic | `ClickController.cs` *(nouveau)* | `feat(click): …` |
| 5 | Déblocage | `UnlockManager.cs` *(nouveau)* + move data → `Resources/` | `feat(unlock): …` |
| 6 | Sauvegarde | `SaveManager.cs` *(nouveau)* | `feat(save): …` |
| 7 | UI | `DuckCounterUI.cs` *(nouveau)*, `BuildingUpgradeUI.cs` | `feat(ui): …` |
| 8 | Feedback | `FeedbackManager.cs` *(nouveau, + CameraShake2D)* | `feat(feedback): …` |
| 9 | Balancing | `tools/balance_sim.py`, `tools/apply_balance.py`, `BALANCING.md`, 5 × `.asset` | `feat(balance): tuned progression curve verified by simulation` |
| 10 | Livraison | `SETUP_UNITY.md` | `docs(setup): …` |

## 2. Décisions de design (prises en autonomie)

1. **Branche dédiée** `feat/couche-logique-idle` : `main` reste stable ; merge en un clic via GitHub Desktop.
2. **Étendre `Building`/`BuildingData`/`BuildingManager`** plutôt que créer des classes `DuckMachine`/`MachineData` parallèles : les GUID des scripts sont référencés par `Building.prefab`, la scène `Ferme` et les 5 assets — renommer casserait tout.
3. **Coûts par palier explicites** (tableau de 6 entrées) plutôt qu'un multiplicateur unique : strictement plus flexible ; le multiplicateur effectif (~×9/palier) est documenté dans `BALANCING.md`.
4. **Tout l'input de production manuelle dans `ClickController`** (clic souris *et* touche E avec spam au maintien) : `Building` n'a plus aucun code d'input ; il expose `ProduceManual(multiplier)`.
5. **Multiplicateur de clic global** (`ClickController.ClickMultiplier`, défaut 1, `long`) : la valeur du clic évolue déjà via les paliers de la Quack-O-Matic (1 → 32 768 c/clic) ; le multiplicateur est l'API d'évolution future (bonus, prestige…).
6. **Événements statiques C#** (`OnDuckCountChanged`, `OnAnyProduced`, `OnBuildingUnlocked`, `OnOfflineProgressApplied`…) : l'UI et le feedback s'abonnent sans dépendre du cycle de vie des singletons inter-scènes.
7. **Singletons auto-bootstrappés** via `[RuntimeInitializeOnLoadMethod(BeforeSceneLoad)]` : **aucun GameObject de manager à créer dans les scènes** ; chaque système est actif dès son commit.
8. **Sauvegarde JSON** dans `Application.persistentDataPath/duckitall_save.json` (pas PlayerPrefs : pas de `long` natif, illisible, indéboggable). Sérialisation par tableaux parallèles (JsonUtility ne gère pas les dictionnaires).
9. **Auto-save 30 s** + `OnApplicationQuit` + `OnApplicationPause(true)`.
10. **Gains hors-ligne** : 100 % du taux idle sauvegardé, plafonnés à **4 h** (standard idle game) ; appliqués via `AddDucks` → les seuils franchis hors-ligne déclenchent leurs annonces ; popup récapitulative.
11. **Déblocages dérivés de `totalProduced`** (monotone, ne diminue jamais) — aucun set persisté : `UnlockManager` n'annonce que les seuils franchis dans `(dernierTotalVu, nouveauTotal]`, la baseline étant initialisée au total restauré → pas de re-popup au chargement.
12. **Sémantique des paliers conservée** : `currentTier = -1` = pas construit (visuel du palier 0 = état verrouillé/cassé) ; palier 0 = construction ; paliers 1–5 = upgrades. Conforme aux 6 jeux de sprites existants.
13. **UI de feedback générée au runtime** (canvas overlay construit par `FeedbackManager`) : pas de prefab UI YAML fragile écrit à la main ; le câblage du HUD (3 champs) est documenté dans `SETUP_UNITY.md`.
14. **`BuildingData` déplacés vers `Assets/Resources/Buildings/`** (GUID conservés via déplacement des `.meta` → aucune référence cassée) pour la découverte runtime par `Resources.LoadAll` (UnlockManager, barre de progression hors de la Ferme).
15. **Reset caché Ctrl+Shift+R** : supprime le fichier de sauvegarde, remet l'état runtime à zéro et recharge la scène active.
16. **Balancing** : ratio **×70** entre bâtiments successifs (dans la fourchette 60–80), production **×8** par palier, coût **~×9** par palier ; cible : `totalProduced = 8 × 10⁹` atteint à **1800 s ± 10 %**, hypothèse de jeu actif **7 productions manuelles/s** (E maintenue = 10/s × ~70 % d'uptime). Vérifié par `tools/balance_sim.py` (stratégie d'achat gloutonne au meilleur retour sur investissement), sensibilité testée à 3 et 12 clics/s.
17. **Cible mesurée sur `totalProduced`** (et non le solde) : dépenser ne fait pas reculer l'objectif des 8 milliards — cohérent avec les seuils de déblocage existants.
18. **Compteur affiché avec suffixes** via le `NumberFormatter` existant (K, M, Md, Bd, Td — unités du GDD).

## 3. Architecture événementielle

```
ClickController ──ProduceManual()──▶ Building ──AddDucks()──▶ DuckCounter
      │                                 │                        │
      │ (souris + touche E)             ├─ OnAnyProduced ──────▶ FeedbackManager (+N, son, shake)
      │                                 └─ OnAnyTierChanged ───▶ FeedbackManager (niveau !, son)
      │                                                          │
BuildingManager (idle/s, inter-scènes) ──AddDucks()──▶ DuckCounter
                                                          │
        DuckCounter ── OnDuckCountChanged ──▶ HUD (texte), BuildingUpgradeUI (boutons)
        DuckCounter ── OnTotalProducedChanged ──▶ UnlockManager ── OnBuildingUnlocked ──▶ FeedbackManager (popup)
        DuckCounter ── OnInstanceReady ──▶ SaveManager (restauration + gains hors-ligne)
        SaveManager ── OnOfflineProgressApplied ──▶ FeedbackManager (popup récap)
```

## 4. Livrables documentation

- `BALANCING.md` — tableaux finaux (coûts, productions, seuils) + sorties de simulation.
- `SETUP_UNITY.md` — uniquement les actions manuelles restantes dans l'éditeur, numérotées.
