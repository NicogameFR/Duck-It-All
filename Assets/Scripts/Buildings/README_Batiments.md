# Système de bâtiments — Duck It All!

Implémentation du document *Récapitulatif des bâtiments* (5 bâtiments, 6 paliers chacun).

## Fichiers ajoutés

**Scripts** (`Assets/Scripts/Buildings/`)
- `BuildingData.cs` — ScriptableObject : table des 6 paliers (nom / coût / production), type (clic/idle), seuil de déblocage.
- `Building.cs` — composant à mettre sur le bâtiment : déblocage, construction, amélioration, production (clic ou idle), persistance.
- `BuildingManager.cs` — singleton `DontDestroyOnLoad` qui conserve le palier de chaque bâtiment **entre les scènes** (créé automatiquement, rien à placer).
- `BuildingUpgradeUI.cs` — pilote le panneau d'amélioration (TMP) quand le joueur est à portée.
- `NumberFormatter.cs` — affichage des grands nombres (K, M, Md, Bd, Td).

**Données** (`Assets/Data/Buildings/`) — un asset par bâtiment, valeurs exactes du PDF :
QuackOMatic, MareACanards, Poulailler, DerrickACanards, SaloonACanards.

**Prefab** : `Assets/Prefabs/Building.prefab` (réutilisable).

`DuckCounter.cs` a reçu `TotalProduced` (canards produits cumulés, jamais décrémentés) qui sert aux seuils de déblocage.

## Persistance entre scènes (ta contrainte)

`BuildingManager` garde en mémoire le palier de chaque bâtiment (clé = `buildingId` de l'asset).
Quand tu changes de scène puis reviens, `Building` relit son palier → **aucune stat perdue**.
La clé vient de l'asset de données, donc le même bâtiment partage son état entre toutes les scènes
où tu poses son prefab. (Sauvegarde sur disque = v1.2, pas encore incluse.)

## Comment poser un bâtiment dans la Ferme

1. Glisse `Building.prefab` dans la scène **Ferme**.
2. Dans l'Inspector du composant **Building**, champ **Data** : assigne l'asset voulu
   (ex. `MareACanards`). C'est la seule chose obligatoire par instance.
3. Assigne le **Sprite** du bâtiment sur le `SpriteRenderer`.
4. Ajuste la taille du **BoxCollider2D (trigger)** = zone d'interaction, et du second collider = collision.
5. Répète pour chaque bâtiment (un asset Data différent à chaque fois).

> Astuce : tu peux créer des *Prefab Variants* (un par bâtiment) avec le bon Data + sprite déjà réglés.

## Règles de gameplay implémentées

- **Quack-O-Matic** (type *Manual*) : construit gratuitement au démarrage, produit à chaque clic
  (touche **E** à portée, ou clic souris sur le bâtiment).
- **Mare / Poulailler / Derrick / Saloon** (type *Idle*) : se débloquent au seuil de canards produits,
  se construisent en payant le palier 0, puis produisent automatiquement chaque seconde.
- **Amélioration** : un seul bouton ; il passe le bâtiment au palier suivant (coût/production = table du PDF).
  Bouton grisé si pas assez de canards, « Niveau max » au palier 5.

## Sprites animés (ajout)

30 paliers (5 bâtiments × 6) ont chacun **4 frames d'animation** dans `Assets/Sprites/Buildings/<Bâtiment>/`
(`<Nom>_t<palier>_f<frame>.png`, 48×48, PPU 16, filtre point — thème Texas pixel art).

- `SpriteAnimator.cs` (sur le prefab) fait défiler les frames en boucle (6 fps par défaut).
- À chaque construction/amélioration, `Building` appelle `SetFrames` avec les frames du palier courant
  → l'animation **change avec le niveau** (ex. le derrick passe de la pompe à balancier au geyser cosmique).
- Les frames sont stockées par palier dans `BuildingData.tiers[i].frames`.

Animations par bâtiment : Quack-O-Matic (piston + canard qui sort), Mare (eau qui ondule + canard qui flotte),
Poulailler (tête de canard à la porte / girouette), Derrick (balancier qui pompe / geyser), Saloon (néons + portes battantes).

Pour remplacer un sprite : écrase le PNG correspondant (même nom) — les références sont conservées.
