# Phase 10: Day/Night Cycle - Discussion Log

> **Audit trail only.** Do not use as input to planning, research, or execution agents.
> Decisions are captured in CONTEXT.md — this log preserves the alternatives considered.

**Date:** 2026-05-29
**Phase:** 10-day-night-cycle
**Areas discussed:** Tint nocy, HUD pory dnia, Zegar + licznik dni, Testowalność/debug

---

## Tint nocy (wygląd + przejście)

| Option | Description | Selected |
|--------|-------------|----------|
| Ciemny overlay + płynny fade | Pełnoekranowy ciemnoniebieski UI overlay (alpha ~0.4), płynny fade ~2-3s o zmierzchu/świcie. Niezależny od kamery. | ✓ |
| Ciemny overlay, natychmiast | Ten sam overlay, przełączanie skokowe (bez fade). | |
| Globalny modyfikator koloru | Przyciemnienie przez Camera/URP global color zamiast UI; ładniejsze, ale zależne od setupu renderera. | |

**User's choice:** Ciemny overlay + płynny fade
**Notes:** Alpha + czas fade jako SerializeField (tuning Phase 13).

---

## HUD pory dnia

| Option | Description | Selected |
|--------|-------------|----------|
| Ikona ☀/☾ + countdown | Ikona słońce/księżyc + odliczanie sekund do następnej pory. Osobny komponent DayNightDisplay (jak ClockDisplay), nie ruszamy HUDController. | ✓ |
| Ikona + pasek postępu | Ikona + pasek/łuk wypełniający się do końca pory. Ładniejsze, więcej pracy z UI. | |
| Tekst 'Dzień/Noc + czas' | Sam tekst 'Dzień — 02:14' bez ikony. Najszybsze, najmniej wizualne. | |

**User's choice:** Ikona ☀/☾ + countdown
**Notes:** Osobny DayNightDisplay świadomie — HUDController.cs jest w Windows-1250 (mojibake).

---

## Zegar + licznik dni

| Option | Description | Selected |
|--------|-------------|----------|
| Własny timer + licznik dni | DayNightCycle z własnym akumulatorem (niezależny od GameClock), pauza z ESC, liczy 'Dzień 1/2/3...'. Numer dnia pod eskalację raidów/Phase 13. | ✓ |
| Własny timer, bez licznika dni | Własny timer + pauza, ale bez numeru dnia. Prostsze. | |
| Sync z GameClock | Pora wyprowadzona z GameClock.gameTime. Jedno źródło czasu, mocniej wiąże systemy. | |

**User's choice:** Własny timer + licznik dni
**Notes:** Pauza naturalna przez Time.timeScale=0 (ESC). Numer dnia przyda się pod ENEMY-04 / Phase 13.

---

## Testowalność / debug

| Option | Description | Selected |
|--------|-------------|----------|
| Hotkey skip + skracalne czasy | Debug-hotkey przeskakujący dzień↔noc natychmiast + dayDuration/nightDuration jako SerializeField (np. 10s do testu). | ✓ |
| Tylko skracalne czasy | Bez hotkey, testujesz skracając czasy w inspectorze. | |
| Mnożnik szybkości czasu | Debug-pole 'timeScale cyklu' (x10) zamiast skoku. | |

**User's choice:** Hotkey skip + skracalne czasy
**Notes:** Pełny cykl 4.5 min za długi do iteracji.

## Claude's Discretion

- DayNightCycle jako singleton (Instance) + publiczne IsNight + OnPhaseChanged event (pod Phase 11).
- Forma overlay (prefab instancjonowany w runtime vs autorowany w scenie) — minimum ręcznej edycji sceny.
- State machine day↔night; format ikon (sprite vs glyph).

## Deferred Ideas

- Produkcja staje / jednostki śpią / routine nocą → Phase 11 (WORKFLOW-01..05)
- Raid w nocy budzi wojowników → Phase 11
- Realny test "raid startuje nocą" → wymaga raidu z Phase 5
- Finalna grafika cyklu (gradient, gwiazdy, sprite'y) → v2 GFX-04
