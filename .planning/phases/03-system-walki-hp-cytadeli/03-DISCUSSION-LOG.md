# Phase 3: System Walki + HP Cytadeli - Discussion Log

> **Audit trail only.** Do not use as input to planning, research, or execution agents.
> Decisions are captured in CONTEXT.md — this log preserves the alternatives considered.

**Date:** 2026-05-29
**Phase:** 3-system-walki-hp-cytadeli
**Areas discussed:** Wizualizacja walki, Śmierć i populacja, Auto-walka, Scenariusz testowy + HP Cytadeli

---

## Wizualizacja walki

| Option | Description | Selected |
|--------|-------------|----------|
| Pasek HP + log | Mini world-space pasek HP nad jednostką (kurczy się przy trafieniu) + wpisy w GameLog. Reużywalny pod Cytadelę w Phase 7. | ✓ |
| Liczby obrażeń | Floating damage numbers nad jednostką + log. Więcej roboty z animacją. | |
| Flash + log | Błysk koloru jednostki przy trafieniu + GameLog. Minimalne, trudniej ocenić HP. | |
| Tylko inspector + log | Bez nakładek; HP w inspectorze, zdarzenia w GameLog. Najszybsze, najmniej wygodne. | |

**User's choice:** Pasek HP + log
**Notes:** Najczytelniejsze dla testowalności melee; pasek HP planować reużywalnie (Cytadela, Phase 7 / CIT-03).

---

## Śmierć i populacja

| Option | Description | Selected |
|--------|-------------|----------|
| Destroy+log, populacja w P4 | HP≤0 → Destroy + GameLog. Powiązanie z PopulationManager (COMBAT-04) wpinamy w Phase 4 przy rekrutacji. Czyste, niezależne. | ✓ |
| Hook + TODO | Pusty hook OnUnitDeath(type) na sucho + TODO; Phase 4 wypełnia. | |
| Pełne wpięcie już teraz | Wołamy PopulationManager przy śmierci od razu; wymaga tymczasowego mapowania debug-jednostek na populację. | |

**User's choice:** Destroy+log, populacja w P4
**Notes:** Phase 3 zostaje samodzielne; brak nawet hooka — czysty Destroy+log, integracja z populacją w Phase 4.

---

## Auto-walka

| Option | Description | Selected |
|--------|-------------|----------|
| Auto-engage + stop, by bić | Auto-atak każdego wrogiego sąsiada (8 komórek) co attackInterval; ZATRZYMANIE ruchu na czas walki. Fundament pod Phase 5/6. | ✓ |
| Auto-engage, idzie dalej | Atak sąsiada bez przerywania ruchu. Mniej naturalne dla melee. | |
| Tylko gdy już stoi | Atak wyłącznie gdy już stoi obok wroga; ruch ma priorytet. | |

**User's choice:** Auto-engage + stop, by bić
**Notes:** W pełni autonomiczne (brak manualnej kontroli gracza w całym milestone). Wybór celu przy wielu wrogach + mechanizm stopu = Claude's discretion.

---

## Scenariusz testowy + HP Cytadeli

| Option | Description | Selected |
|--------|-------------|----------|
| Sandbox + Cytadela = pole HP | Debug-spawn obrońca obok wroga → walka → śmierć (hot-keys + raid button). Cytadela 150/150 czytalne, NIE atakowana (Phase 5). Ściśle w scope. | ✓ |
| Sandbox + debug 'uderz Cytadelę' | Cytadela HP + osobny debug-hotkey testowych obrażeń (bez AI). | |
| Sandbox + realny atak wroga | Wróg obok Cytadeli już teraz ją uszkadza (debug). Wchodzi w teren Phase 5 (CIT-02). | |

**User's choice:** Sandbox + Cytadela = pole HP
**Notes:** Trzymamy się ściśle scope — atak na Cytadelę (CIT-02) i Game Over (CIT-04) to Phase 5/7.

## Claude's Discretion

- Forma paska HP (world-space Canvas vs SpriteRenderer/quad) — lekka, bez per-frame alokacji.
- Wybór celu przy wielu wrogach w zwarciu (najbliższy/najsłabszy/pierwszy) i dokładny mechanizm „stop ruchu na walkę".
- Model friend/foe po typie klasy (Enemy vs Civilian/Warrior); jawny `Faction` opcjonalny.
- Lokalizacja HP Cytadeli (Building/komponent + ew. `BuildingData.maxHP`) i ewentualny wspólny kontrakt obrażeń `IDamageable`/`Health` (rekomendowane pod Phase 5/9).
- Konkretne liczby statów (placeholdery; balans w Phase 13).

## Deferred Ideas

- Powiązanie śmierci z populacją → Phase 4
- Atak wroga na Cytadelę (CIT-02) + target selection (COMBAT-05) → Phase 5
- Game Over (CIT-04) + pasek HP Cytadeli na HUD (CIT-03) → Phase 7
- Ranged combat → Phase 9
- EnemyData SO (staty per typ) → Phase 8
- Skalowanie statów przez poziomy → Phase 12
- Manualna kontrola jednostek przez gracza → poza scope milestone'u
