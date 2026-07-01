# Phase 5: AI Wroga + Event Najazdu - Discussion Log

> **Audit trail only.** Decisions captured in CONTEXT.md.

**Date:** 2026-05-29
**Areas discussed:** AI wroga (cel+walka), Obrona wojowników (+ flaga rally), Trigger+eskalacja, Koniec raidu

---

## AI wroga (cel + walka)
**User's choice:** Rekomendacja (opcja b) — wróg domyślnie idzie do Cytadeli, ale aktywnie poluje na najbliższego obrońcę w ~3 komórkach (priorytet), po zabiciu wraca do Cytadeli.

## Obrona wojowników + FLAGA RALLY
**User's choice:** Wojownicy wychodzą; domyślnie bronią Cytadeli/biją najbliższych. NOWE: gracz klika Koszary (wiele Koszar = wiele drużyn) → przycisk z ikoną flagi → flaga „w ręce" → stawia na mapie → drużyna idzie do flagi. Po drodze wróg = agro priorytetowo, potem powrót do flagi. Anulowanie: nowa flaga lub prawy-klik na postawionej → powrót do domyślnej obrony.
**Notes:** Zmienia granicę „brak manualnej kontroli jednostek" — flaga rally wchodzi do v1.

## Trigger + eskalacja
**User's choice:** Na teraz TYLKO manualny trigger (jak Susza). Auto-losowy odłożony. Eskalacja docelowa = budżet losowy z limitami: suma HP ≤ X, dmg/min ≤ Y (+ ew. inne), X/Y rosną z czasem gry. Pełny losowy+typy → z Phase 8.
**Notes:** Zmienia ENEMY-04 (sztywne N wrogów → budżet); odsuwa EVT-05 (auto).

## Koniec raidu (detekcja)
**User's choice:** OK (rekomendacja) — raid koniec gdy wszyscy wrogowie martwi → wojownicy wracają → OnEnd; detekcja Cytadela 0 HP (ekran Game Over = Phase 7); hook „wszyscy wojownicy padli → cywile" = Phase 6.

## Claude's Discretion
- Domyślne zachowanie obrony (trzymać przy Cytadeli vs ruszać do najbliższego); persystencja/zachowanie flagi poza raidem; promień agro; wizual flagi; budżet spawnu; reużycie ghost-placement dla flagi.

## Deferred
- Auto-losowy trigger + rosnące X/Y + mix typów → z Phase 8. Cywile (Phase 6). UI raidu/HP bar/Game Over (Phase 7). Ranged (Phase 9).
