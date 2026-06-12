# SETUP_UNITY.md — Actions manuelles restantes dans l'éditeur

> Branche : `feat/couche-logique-idle`. Tout le reste est déjà fait par le code :
> **aucun manager à poser dans les scènes** (`BuildingManager`, `ClickController`,
> `UnlockManager`, `SaveManager`, `FeedbackManager` s'auto-créent au lancement).
> Suis les étapes dans l'ordre, c'est tout.

---

## A. Ouverture du projet

1. **Récupérer la branche** : GitHub Desktop → branche `feat/couche-logique-idle` (ou merger dans `main`).
2. **Ouvrir le projet** dans Unity 2022.3.62f1 et laisser la réimportation se terminer
   (nouveaux scripts + dossier `Assets/Resources/Buildings/` — les `BuildingData` y ont été
   déplacés depuis `Assets/Data/Buildings/`, **références conservées**, c'est normal).
3. **Vérifier la console** : 0 erreur attendue. (S'il y a une erreur de compilation, me la copier.)

## B. Câblage du HUD (5 min — la seule vraie étape)

Le prefab `Assets/Prefabs/DuckCounterHUD.prefab` (présent dans la scène **Maison**) affiche déjà
le compteur. On lui ajoute la production/seconde et la barre de progression du prochain déblocage :

4. Ouvrir le prefab `DuckCounterHUD` en double-cliquant dessus (mode Prefab).
5. Sur l'objet racine `DuckCounterHUD` (celui qui porte déjà le script `DuckCounter`) :
   **Add Component → Duck Counter UI**.
6. Créer le texte de production : clic droit sur `DuckCounterPanel` → **UI → Text - TextMeshPro**,
   le nommer `ProductionText`, le placer sous `DuckCounterText` (même style, taille de police ~20).
   Texte par défaut : `0 c/s`.
7. Créer le texte du prochain déblocage : pareil, le nommer `NextUnlockText` (taille ~16),
   le placer sous `ProductionText`.
8. Créer la barre de progression :
   a. Clic droit sur `DuckCounterPanel` → **UI → Image**, nommer `NextUnlockBarBg`,
      largeur ~260, hauteur ~12, couleur sombre (ex. `#2B110A`).
   b. Clic droit sur `NextUnlockBarBg` → **UI → Image**, nommer `NextUnlockBarFill`,
      ancres étirées (stretch/stretch, offsets 0), couleur chaude (ex. `#C37C14`).
   c. Sur `NextUnlockBarFill` : **Image Type = Filled**, **Fill Method = Horizontal**,
      **Fill Origin = Left**.
9. Câbler le composant `Duck Counter UI` (sur la racine) :
   - `Per Second Text`  → `ProductionText`
   - `Next Unlock Text` → `NextUnlockText`
   - `Next Unlock Fill` → `NextUnlockBarFill`
   *(Chaque champ est optionnel : tu peux n'en câbler qu'une partie.)*
10. Sauvegarder le prefab (Ctrl+S) et sortir du mode Prefab.

## C. Sons de feedback (optionnel, 2 min)

Les bâtiments ont déjà leurs sons (`produceSound`, `upgradeSound`, `unlockSound` câblés dans
`Building.prefab`). Les hooks supplémentaires du `FeedbackManager` chargent automatiquement,
s'ils existent :

11. Créer le dossier `Assets/Resources/Audio/` et y déposer (copies renommées, par exemple
    depuis `Assets/Audio/`) :
    - `feedback_click`   (ex. copie de `duck quack single.wav`) — joué à chaque production manuelle ;
    - `feedback_unlock`  — joué à l'annonce d'un déblocage ;
    - `feedback_upgrade` (ex. copie de `menu click sfx.mp3`) — joué à chaque amélioration.
    *(Sans ces fichiers, les hooks restent silencieux — aucun bug.)*

## D. Vérifications rapides (rien à créer)

12. Scène **Ferme** : sélectionner les 5 machines et vérifier que le champ `Data` de chaque
    `Building` pointe bien vers son `BuildingData` (QuackOMatic, MareACanards, Poulailler,
    DerrickACanards, SaloonACanards). Le déplacement vers `Resources/` conserve les références,
    donc rien ne devrait être vide.
13. Rappels imports si de nouveaux sprites arrivent (les existants sont déjà réglés) :
    **Filter Mode = Point**, **Compression = None**, **PPU = 16**, pivot **Bottom** et
    sorting layer **Entities** pour les objets décoratifs (Y-sort).
14. Build Settings : inchangés (les 6 scènes sont déjà listées, `mainMenu` en premier).

## E. Checklist de test (Play depuis `mainMenu`)

15. **Clic souris** sur la Quack-O-Matic → `+1` flottant jaune + léger shake + son de quack.
16. **Maintenir E** à côté de la Quack-O-Matic → ~10 productions/s.
17. Acheter le palier 1 de la Quack-O-Matic (450) → texte vert `Niveau 2 !` + sprite animé qui change.
18. À 1 000 canards produits → **popup** « Nouveau batiment debloque : Mare a canards ! ».
19. Le panneau d'une machine verrouillée affiche `Verrouille - X%` avec la progression.
20. Le HUD affiche la production passive (`X c/s`) et la barre du prochain déblocage.
21. Attendre 30 s → vérifier que le fichier de sauvegarde existe :
    `C:\Users\<toi>\AppData\LocalLow\DefaultCompany\Duck It All!\duckitall_save.json`.
22. Arrêter Play, relancer → solde restauré, et popup
    « Pendant ton absence : +N canards (…) » si la production idle a tourné.
23. **Ctrl+Shift+R** en jeu → reset complet (fichier supprimé + scène rechargée). À garder secret 😉
24. Session complète : ~30 min de jeu actif pour atteindre les 8 milliards
    (voir `BALANCING.md` pour le déroulé minute par minute attendu).

---

### En cas de souci

| Symptôme | Cause probable | Solution |
|---|---|---|
| Le clic ne produit rien | clic passé à travers l'UI ? caméra sans tag `MainCamera` ? | vérifier le tag de la caméra de la scène |
| Pas de popup de déblocage | seuil déjà franchi par une vieille sauvegarde | Ctrl+Shift+R puis rejouer |
| Solde non restauré | la scène jouée ne contient pas le HUD (`DuckCounter`) | lancer depuis `mainMenu`/`Maison` (le HUD est DontDestroyOnLoad) |
| Textes flottants invisibles | pas de `Camera.main` dans la scène | idem : tag `MainCamera` |
