# BALANCING.md — Courbe de progression « Duck It All! »

> Générée et **vérifiée par simulation** (`tools/balance_sim.py`) — branche `feat/couche-logique-idle`.
> Valeurs appliquées aux 5 `BuildingData` par `tools/apply_balance.py`.

## Cible & résultat

| Critère | Cible | Résultat simulé |
|---|---|---|
| Objectif | 8 000 000 000 canards produits | ✅ |
| Durée (joueur actif, 7 clics/s) | ~30 min (fenêtre 27–33 min) | **28:46** |
| Ratio de production entre bâtiments successifs | ×60–80 | ×70 / ×71,4 / ×70 / ×68,6 |
| Tous les bâtiments construits dans la partie | oui | ✅ 18 achats, Saloon à 26:43 |

Sensibilité au style de jeu (mêmes valeurs) :

| Joueur | Clics manuels/s | 8 Md atteints à |
|---|---|---|
| Passif | 3 | 39:45 |
| **Actif (référence)** | **7** | **28:46** |
| Intensif | 12 | 23:45 |

## Hypothèses du modèle joueur

- **Production manuelle** : E maintenue = 10 productions/s (cadence `holdRepeatInterval = 0.1 s`
  du `ClickController`), pondérée par ~70 % d'uptime (déplacements, achats) → **7/s** en référence.
- **Achats gloutons** : à chaque instant, l'amélioration abordable et débloquée au meilleur
  retour sur investissement (coût / gain de débit) est achetée. C'est l'optimum simple qu'un
  joueur attentif approxime naturellement.
- La cible est mesurée sur **`totalProduced`** (cumul historique) : dépenser ne fait pas
  reculer l'objectif — cohérent avec les seuils de déblocage du jeu.

## Structure mathématique

- **Production** : ×8 par palier (exact) ; bases idle dans un ratio ≈ ×70 entre bâtiments.
- **Coût** : ×9 par palier (exact) → le temps de retour sur investissement croît de ×1,125
  par palier : chaque amélioration reste désirable mais de moins en moins « gratuite ».
- **Seuils de déblocage** : ~22–25 % du coût du palier 0 du bâtiment → on voit le bâtiment
  verrouillé, on économise, on l'achète peu après.
- **Exception assumée** : le Saloon ne suit pas le ×9 jusqu'au bout — son palier 0 est
  plafonné à 2,2 Md pour rester achetable avant la fin (un scaling uniforme l'aurait mis
  à 12 Md > objectif). Ses paliers 1–5 sont du contenu « post-objectif » assumé.

## Tables finales

### Quack-O-Matic (manuelle — c/clic) — débloquée d'office, palier 0 gratuit

| Palier | Nom | Coût | Production (c/clic) |
|---|---|---:|---:|
| 0 | Quack-O-Matic Mk.I | 0 | 1 |
| 1 | Quack-O-Matic Mk.II | 450 | 8 |
| 2 | Quack-O-Matic Mk.III | 4 050 | 64 |
| 3 | Quack-O-Matic 3000 | 36 450 | 512 |
| 4 | Quack-O-Matic Divine | 328 050 | 4 096 |
| 5 | Quack-O-Matic Infini | 2 952 450 | 32 768 |

### Mare à canards (idle — c/s) — seuil de déblocage : 1 000

| Palier | Nom | Coût | Production (c/s) |
|---|---|---:|---:|
| 0 | Flaque | 4 500 | 70 |
| 1 | Mare propre | 40 500 | 560 |
| 2 | Etang aménagé | 364 500 | 4 480 |
| 3 | Lac à canards | 3 280 500 | 35 840 |
| 4 | Bassin sacré | 29 524 500 | 286 720 |
| 5 | Océan canardesque | 265 720 500 | 2 293 760 |

### Poulailler (idle — c/s) — seuil de déblocage : 160 000

| Palier | Nom | Coût | Production (c/s) |
|---|---|---:|---:|
| 0 | Cabane simple | 700 000 | 5 000 |
| 1 | Poulailler double | 6 300 000 | 40 000 |
| 2 | Grange texane | 56 700 000 | 320 000 |
| 3 | Méga-poulailler | 510 300 000 | 2 560 000 |
| 4 | Complexe avicole | 4 592 700 000 | 20 480 000 |
| 5 | Empire des poulaillers | 41 334 300 000 | 163 840 000 |

### Derrick à canards (idle — c/s) — seuil de déblocage : 25 000 000

| Palier | Nom | Coût | Production (c/s) |
|---|---|---:|---:|
| 0 | Pompe à balancier | 100 000 000 | 350 000 |
| 1 | Derrick complet | 900 000 000 | 2 800 000 |
| 2 | Champ pétrolier | 8 100 000 000 | 22 400 000 |
| 3 | Complexe industriel | 72 900 000 000 | 179 200 000 |
| 4 | Empire du Quack-Oil | 656 100 000 000 | 1 433 600 000 |
| 5 | Geyser cosmique | 5 904 900 000 000 | 11 468 800 000 |

### Saloon à canards (idle — c/s) — seuil de déblocage : 550 000 000

| Palier | Nom | Coût | Production (c/s) |
|---|---|---:|---:|
| 0 | Saloon de bois | 2 200 000 000 | 24 000 000 |
| 1 | Saloon avec balcon | 19 800 000 000 | 192 000 000 |
| 2 | Casino-saloon | 178 200 000 000 | 1 536 000 000 |
| 3 | Las Quackas | 1 603 800 000 000 | 12 288 000 000 |
| 4 | Strip des canards | 14 434 200 000 000 | 98 304 000 000 |
| 5 | Empire du Quackjack | 129 907 800 000 000 | 786 432 000 000 |

> Valeur maximale du jeu ≈ 1,3 × 10¹⁴ : très loin du plafond du `long` (9,2 × 10¹⁸) ✅.

## Déroulé d'une partie de référence (7 clics/s)

```
01:04  Quack-O-Matic -> T1  (450)          09:12  Mare a canards -> T4  (29.52 M)
02:16  Quack-O-Matic -> T2  (4.05 K)       10:54  Poulailler -> T2  (56.70 M)
02:27  Mare a canards -> T0  (4.50 K)      12:54  Derrick a canards -> T0  (100 M)
03:37  Quack-O-Matic -> T3  (36.45 K)      16:38  Mare a canards -> T5  (265.72 M)
03:48  Mare a canards -> T1  (40.50 K)     19:18  Poulailler -> T3  (510.30 M)
05:07  Quack-O-Matic -> T4  (328.05 K)     22:04  Derrick a canards -> T1  (900 M)
05:20  Mare a canards -> T2  (364.50 K)    26:43  Saloon a canards -> T0  (2.20 Md)
05:41  Poulailler -> T0  (700 K)           ------
06:58  Quack-O-Matic -> T5  (2.95 M)       28:46  *** 8 Md de canards produits ***
07:12  Mare a canards -> T3  (3.28 M)             (debit final ~31.9 M/s)
07:36  Poulailler -> T1  (6.30 M)
```

Lecture : minute 0–8 = jeu actif (Quack-O-Matic + Mare), minute 8–20 = transition vers
l'idle (Poulailler, Derrick), minute 20–29 = course finale vers le Saloon puis l'objectif.

## Reproduire / re-régler

```bash
python tools/balance_sim.py            # vérifie la table courante (+ sensibilité 3 et 12 cps)
python tools/balance_sim.py --log      # journal des achats
python tools/balance_sim.py --check    # code retour ≠ 0 si hors fenêtre 27–33 min
python tools/balance_sim.py --auto     # recherche un facteur d'échelle global des coûts
python tools/apply_balance.py          # réinjecte la table dans les .asset Unity
```

Toute modification de la table dans `balance_sim.py` doit passer `--check` avant
`apply_balance.py`.
