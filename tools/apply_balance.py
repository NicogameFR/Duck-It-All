#!/usr/bin/env python3
"""Applique la table de balancing (balance_sim.BUILDINGS) aux BuildingData Unity.

Remplace uniquement les valeurs numeriques (unlockThreshold, upgradeCost,
production) dans les .asset, dans l'ordre des paliers ; noms de paliers et
references de sprites (GUID) sont preserves. Les fins de ligne sont conservees.

Usage : python tools/apply_balance.py
"""
import os
import re
import sys

sys.path.insert(0, os.path.dirname(__file__))
from balance_sim import BUILDINGS  # noqa: E402

# id de la table -> fichier .asset correspondant
ASSET_FILES = {
    "quack_o_matic": "QuackOMatic.asset",
    "mare_a_canards": "MareACanards.asset",
    "poulailler": "Poulailler.asset",
    "derrick_a_canards": "DerrickACanards.asset",
    "saloon_a_canards": "SaloonACanards.asset",
}

ASSET_DIR = os.path.join(os.path.dirname(__file__), "..", "Assets", "Resources", "Buildings")


def patch_asset(path: str, unlock: int, costs: list, prods: list) -> None:
    with open(path, "r", encoding="utf-8", newline="") as f:
        text = f.read()

    n_costs = len(re.findall(r"upgradeCost: \d+", text))
    n_prods = len(re.findall(r"production: \d+", text))
    if n_costs != 6 or n_prods != 6:
        raise SystemExit(f"{path} : {n_costs} couts / {n_prods} productions trouves (6 attendus)")

    text = re.sub(r"(unlockThreshold: )\d+", lambda m: m.group(1) + str(unlock), text, count=1)

    it_cost = iter(costs)
    text = re.sub(r"(upgradeCost: )\d+", lambda m: m.group(1) + str(next(it_cost)), text)
    it_prod = iter(prods)
    text = re.sub(r"(production: )\d+", lambda m: m.group(1) + str(next(it_prod)), text)

    with open(path, "w", encoding="utf-8", newline="") as f:
        f.write(text)


def main() -> None:
    for b in BUILDINGS:
        path = os.path.normpath(os.path.join(ASSET_DIR, ASSET_FILES[b["id"]]))
        patch_asset(path, b["unlock"], b["costs"], b["prods"])
        print(f"OK  {os.path.basename(path)}  unlock={b['unlock']}  t0..t5 couts={b['costs']}")


if __name__ == "__main__":
    main()
