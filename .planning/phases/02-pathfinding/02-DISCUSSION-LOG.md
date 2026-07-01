# Phase 2: Pathfinding - Discussion Log

> **Audit trail only.** Do not use as input to planning, research, or execution agents.
> Decisions are captured in CONTEXT.md — this log preserves the alternatives considered.

**Date:** 2026-05-29
**Phase:** 2-pathfinding
**Areas discussed:** Kierunki ruchu, Re-pathing, Brak ścieżki (PATH-03), Jednostki jako przeszkody, Dostęp pracowników do budynków

---

## Gray Area Selection

| Option | Description | Selected |
|--------|-------------|----------|
| Kierunki ruchu (4 vs 8) | Ortogonalny vs z przekątnymi | ✓ |
| Jednostki jako przeszkody | Omijać tylko budynki czy też jednostki | ✓ (odpowiedziane od razu) |
| Brak ścieżki (PATH-03) | Stop / najbliższa komórka / inne | ✓ |
| Re-pathing — kiedy/jak często | Tylko na trasie vs każda zmiana grid'a | ✓ |

**User's choice:** Wszystkie 4 + dodatkowe uwagi (sub-cell collision, niszczenie budynku, dostęp pracowników).

---

## Kierunki ruchu

| Option | Description | Selected |
|--------|-------------|----------|
| 8-kierunkowy (z przekątnymi) | Gładsze trasy, blokada ścinania rogów | ✓ |
| 4-kierunkowy (ortogonalny) | Schodkowe ścieżki, prostszy | |

**User's choice:** 8-kierunkowy z przekątnymi.

---

## Jednostki jako przeszkody

**User's choice:** Jednostki mogą się nakładać — pathfinding omija TYLKO budynki.
**Notes:** Dodatkowo: docelowo budynek nie powinien zajmować całej komórki 1×1 (jednostka przechodzi obok faktycznego sprite'a budynku jeśli jest miejsce), ale **póki tekstury są placeholderowe, zostaje 1×1**. → zapisane jako Deferred (sub-cell collision).

---

## Re-pathing

| Option | Description | Selected |
|--------|-------------|----------|
| Tylko gdy budynek blokuje jej trasę | Tańsze, skaluje się | |
| Przy każdej zmianie grid'a | Prostsze, droższe | ✓ |

**User's choice:** Przy każdej zmianie grid'a.
**Notes:** Akceptowalne dla PATH-04, bo zmiany grid'a to rzadkie dyskretne zdarzenia gracza (nie per-frame).

---

## Brak ścieżki (PATH-03)

| Option | Description | Selected |
|--------|-------------|----------|
| Stop + najbliższa osiągalna komórka, warning | Bezpieczne, zgodne z ROADMAP | ✓ |
| Tylko stop w miejscu + warning | Najprostsze | |
| Niszczenie budynku już w Phase 2 | Rozsadza zakres (combat) | |

**User's choice:** Stop + najbliższa osiągalna komórka + warning.
**Notes:** User chciał oryginalnie "wróg niszczy budynek na drodze" — przeniesione do Phase 5 (wymaga combat Phase 3 + AI wroga).

---

## Dostęp pracowników do własnych budynków

| Option | Description | Selected |
|--------|-------------|----------|
| Odłożyć do Phase 11 (daily routine) | Phase 2 dopuszcza budynek jako cel | ✓ |
| Zaprojektować pełny dostęp już w Phase 2 | Materiał na Phase 4/11 | |

**User's choice:** Odłożyć do Phase 11. Phase 2 pathfinding dopuszcza komórkę-budynek jako cel (D-07), nie zamyka drogi.

---

## Claude's Discretion

- Algorytm (BFS vs A*), reprezentacja ścieżki, czas kroku po przekątnej, mechanizm zdarzenia zmiany grid'a, throttling/cache, heurystyka "najbliższa osiągalna komórka".

## Deferred Ideas

- Sub-cell collision (przejście obok budynku) → milestone graphics
- Wróg niszczy budynek na drodze → Phase 5
- Pracownik dochodzi do zastawionego budynku pracy → Phase 11
- Unit-vs-unit avoidance → poza scope
- Celowanie wrogów w Cytadelę/obrońców → Phase 5
