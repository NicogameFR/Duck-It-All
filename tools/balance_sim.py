#!/usr/bin/env python3
"""Simulation de session pour valider la courbe de progression de Duck It All!

Cible : totalProduced atteint 8 000 000 000 canards a ~30 min (1800 s +/- 10 %).
Contrainte GDD : ratio de production x60-80 entre batiments successifs (ici x70),
production x8 par palier, cout ~x9 par palier.

Modele de joueur :
- production manuelle : `--cps` productions/s sur la machine manuelle
  (E maintenue = 10/s dans le jeu, pondere par ~70 % d'uptime => 7 par defaut) ;
- achats "gloutons" : a chaque tick, achete l'amelioration abordable et
  debloquee au meilleur retour sur investissement (cout / gain de debit),
  et recommence tant qu'il en reste une abordable.

Usage :
  python tools/balance_sim.py                 # verification de la table courante
  python tools/balance_sim.py --cps 3         # sensibilite joueur passif
  python tools/balance_sim.py --log           # journal des achats
  python tools/balance_sim.py --auto          # cherche le facteur d'echelle des couts
  python tools/balance_sim.py --check         # code retour 1 si hors fenetre cible
"""
from __future__ import annotations

import argparse
import sys

TARGET = 8_000_000_000
TARGET_TIME = 1800.0
WINDOW = (TARGET_TIME * 0.9, TARGET_TIME * 1.1)  # fenetre acceptable : 27-33 min

# Table officielle (dupliquee dans les .asset par tools/apply_balance.py).
# costs[0] = cout de construction (palier 0), prods en c/clic (manual) ou c/s (idle).
BUILDINGS = [
    dict(id="quack_o_matic", name="Quack-O-Matic", kind="manual", unlock=0,
         costs=[0, 450, 4_050, 36_450, 328_050, 2_952_450],
         prods=[1, 8, 64, 512, 4_096, 32_768]),
    dict(id="mare_a_canards", name="Mare a canards", kind="idle", unlock=1_000,
         costs=[4_500, 40_500, 364_500, 3_280_500, 29_524_500, 265_720_500],
         prods=[70, 560, 4_480, 35_840, 286_720, 2_293_760]),
    dict(id="poulailler", name="Poulailler", kind="idle", unlock=160_000,
         costs=[700_000, 6_300_000, 56_700_000, 510_300_000, 4_592_700_000, 41_334_300_000],
         prods=[5_000, 40_000, 320_000, 2_560_000, 20_480_000, 163_840_000]),
    dict(id="derrick_a_canards", name="Derrick a canards", kind="idle", unlock=25_000_000,
         costs=[100_000_000, 900_000_000, 8_100_000_000, 72_900_000_000, 656_100_000_000, 5_904_900_000_000],
         prods=[350_000, 2_800_000, 22_400_000, 179_200_000, 1_433_600_000, 11_468_800_000]),
    dict(id="saloon_a_canards", name="Saloon a canards", kind="idle", unlock=550_000_000,
         costs=[2_200_000_000, 19_800_000_000, 178_200_000_000, 1_603_800_000_000, 14_434_200_000_000, 129_907_800_000_000],
         prods=[24_000_000, 192_000_000, 1_536_000_000, 12_288_000_000, 98_304_000_000, 786_432_000_000]),
]

MAX_TIER = 5


def simulate(cps: float = 7.0, scale: float = 1.0, duration: float = 7200.0, dt: float = 0.25):
    """Retourne (t_cible, achats, total_final, debit_final)."""
    count = 0.0   # solde depensable
    total = 0.0   # cumul produit (objectif et seuils de deblocage)
    # La Quack-O-Matic (gratuite, seuil 0) est auto-construite au palier 0.
    tiers = {b["id"]: (0 if b["costs"][0] == 0 and b["unlock"] == 0 else -1) for b in BUILDINGS}
    purchases = []
    hit_time = None

    def rate():
        r = 0.0
        for b in BUILDINGS:
            t = tiers[b["id"]]
            if t < 0:
                continue
            r += b["prods"][t] * (cps if b["kind"] == "manual" else 1.0)
        return r

    t = 0.0
    while t < duration:
        gain = rate() * dt
        count += gain
        total += gain

        if hit_time is None and total >= TARGET:
            hit_time = t
            break  # la partie est "finie" : on s'arrete a l'objectif

        # Achats gloutons au meilleur retour sur investissement.
        while True:
            best = None
            for b in BUILDINGS:
                tier = tiers[b["id"]]
                if tier >= MAX_TIER:
                    continue
                if total < b["unlock"] * scale:
                    continue
                cost = b["costs"][tier + 1 if tier >= 0 else 0] * scale
                if cost > count:
                    continue
                prev = b["prods"][tier] if tier >= 0 else 0
                dprod = (b["prods"][tier + 1 if tier >= 0 else 0] - prev)
                drate = dprod * (cps if b["kind"] == "manual" else 1.0)
                if drate <= 0:
                    continue
                payback = cost / drate if cost > 0 else 0.0
                if best is None or payback < best[0]:
                    best = (payback, b, cost)
            if best is None:
                break
            _, b, cost = best
            count -= cost
            tiers[b["id"]] += 1
            purchases.append((t, b["name"], tiers[b["id"]], cost))

        t += dt

    return hit_time, purchases, total, rate()


def fmt(n: float) -> str:
    for v, s in ((1e15, "Td"), (1e12, "Bd"), (1e9, "Md"), (1e6, "M"), (1e3, "K")):
        if abs(n) >= v:
            return f"{n / v:.2f} {s}"
    return f"{n:.0f}"


def mmss(t: float) -> str:
    return f"{int(t // 60):02d}:{int(t % 60):02d}"


def report(cps: float, scale: float, log: bool) -> float | None:
    hit, purchases, total, final_rate = simulate(cps=cps, scale=scale)
    print(f"--- cps={cps:g}  scale={scale:g} ---")
    if hit is None:
        print(f"  CIBLE NON ATTEINTE en 2 h (total final {fmt(total)})")
    else:
        print(f"  8 Md atteints a {mmss(hit)} ({hit:.0f} s) ; debit final {fmt(final_rate)}/s ; {len(purchases)} achats")
    if log:
        for t, name, tier, cost in purchases:
            print(f"    {mmss(t)}  {name} -> palier {tier}  (cout {fmt(cost)})")
    return hit


def auto_tune(cps: float):
    """Bisection geometrique du facteur d'echelle des couts/seuils pour t(8 Md) = 1800 s."""
    lo, hi = 0.02, 100.0
    for _ in range(48):
        mid = (lo * hi) ** 0.5
        hit, _, _, _ = simulate(cps=cps, scale=mid)
        if hit is None or hit > TARGET_TIME:
            hi = mid  # trop cher -> trop lent -> baisser l'echelle
        else:
            lo = mid
    hit, _, _, _ = simulate(cps=cps, scale=lo)
    print(f"scale recommande ~= {lo:.4f}  (t(8 Md) = {mmss(hit) if hit else 'N/A'})")
    return lo


def main():
    ap = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    ap.add_argument("--cps", type=float, default=7.0, help="productions manuelles/s (defaut 7)")
    ap.add_argument("--scale", type=float, default=1.0, help="facteur d'echelle des couts/seuils")
    ap.add_argument("--log", action="store_true", help="journal des achats")
    ap.add_argument("--auto", action="store_true", help="cherche le scale qui atteint la cible a 1800 s")
    ap.add_argument("--check", action="store_true", help="code retour 1 si hors fenetre 27-33 min")
    args = ap.parse_args()

    if args.auto:
        auto_tune(args.cps)
        return

    hit = report(args.cps, args.scale, args.log)

    # Sensibilite : ne doit pas exploser selon le style de jeu.
    if not args.log:
        for cps in (3.0, 12.0):
            if cps != args.cps:
                report(cps, args.scale, False)

    if args.check:
        if hit is None or not (WINDOW[0] <= hit <= WINDOW[1]):
            print(f"ECHEC : hors fenetre cible [{mmss(WINDOW[0])} ; {mmss(WINDOW[1])}]")
            sys.exit(1)
        print(f"OK : dans la fenetre cible [{mmss(WINDOW[0])} ; {mmss(WINDOW[1])}]")


if __name__ == "__main__":
    main()
