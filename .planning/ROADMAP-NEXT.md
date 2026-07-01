# Roadmapa — framework gry (po hardeningu) — ustalona 2026-06-09

Cel nadrzędny: z sandboxa zrobić pełną grę — **przetrwaj rok (365 dni)** w wybranym scenariuszu,
pod podwójną presją: militarną (raidy) i przetrwania (pory roku / morale / jedzenie).

## Decyzje (locked)
- **Główny cel:** przetrwać **365 dni** (rok) w danym scenariuszu.
- **Czas:** dzień **150 s**, noc **30 s** (= 180 s/dzień). Prędkość gry **x1 / x2 / x4** (przez `Time.timeScale`).
  Pauza = `timeScale 0` (osobno od prędkości); lose/win ustawia 0; wznowienie wraca do wybranej prędkości.
- **Scenariusze:** **tematyczne + trudność** (np. „Spokojna Dolina" tutorial, „Surowa Zima" przetrwanie,
  „Oblężenie" obrona) — każdy z OPISEM w menu, własnym celem dni i parametrami.
- **Zapis:** sloty **per-scenariusz NIEZALEŻNE**; w menu **Wznów / Nowa gra**; nowa w innym scenariuszu nie kasuje innych.
- **Cele poboczne** pojawiają się w trakcie (deadline'y + kary).
- **Mapa:** 50→**100×100** + obrzeże dziczy (lasy/góry, niebudowalne) ze spawnem wrogów w raidach.

## Fazy (kolejność wg zależności)

### P1 — Czas + Zwycięstwo  (PIERWSZA)
- `DayNightCycle`: dzień 150 s / noc 30 s.
- **Prędkość gry x1/x2/x4** (`Time.timeScale`) + przyciski UI; pauza osobno (0).
- Główny cel **przetrwaj 365 dni** → manager warunku zwycięstwa → ekran **Victory** (lustro lose screen).
- HUD: **Dzień X / 365** (+ sezon dochodzi w P3).
- Zależy od: — (lose screen już jest; Victory wzoruje się na nim).

### P2 — Mapa 100×100 + dzicz
- Grid 100×100 (+ bounds kamery — `CameraController` już panuje).
- Obrzeże **lasów/gór** (nowy system terenu, placeholder kolory): niebudowalne, blokujące/wizualne.
- Spawn wrogów **z dziczy** (losowo wokół obrzeża) zamiast z gołej krawędzi.
- Perf: 100×100 + ~30 wrogów — pathfinding throttlowany; do obserwacji.
- Zależy od: — (niezależne).

### P3 — Pory roku + przetrwanie
- 4 pory na 365 dni (~91 dni/porę); HUD sezonu.
- **Zima:** wymóg X chleba/osobę → niedobór = morale spada **proporcjonalnie**; **0 morale = przegrana**.
- **Odbudowa morale** (mechanika do zaprojektowania: czas/budynek/wydarzenie).
- Zależy od: P1 (licznik dni / cel).

### P4 — Dynamiczne cele + kary
- Cele pojawiające się w trakcie rozgrywki, z deadline'ami i karami za niewykonanie.
- Zależy od: P1, P3.

### P5 — Scenariusze + Menu
- `ScenarioData` (nazwa, opis, cel dni, parametry trudności/mapy/startu).
- Menu główne: lista scenariuszy z opisami + **Nowa gra**.
- Parametryzuje P2/P3/P4.
- Zależy od: P1 (parametryzuje późniejsze systemy).

### P6 — Zapis / wczytywanie
- Serializacja stanu świata (budynki, zasoby, populacja, dzień, sezon, raid, postęp celów).
- **Sloty per-scenariusz**; menu **Wznów / Nowa**; autosave (pauza/wyjście).
- Najtrudniejsza — robimy na końcu, gdy systemy stabilne.
- Zależy od: P1–P5.

### P7+ — Polish (osobne, stretch)
- Struktury obronne (mury/wieże) · animacja/juice walki · odbudowa Cytadeli (drewno+kamień, nie w raidzie).

## Metodyka
Każda faza: dyskusja → plan (agent) → exec → merge na `piotr/dev` (weryfikacja) → test usera w Unity → fix z logów.
Uwaga techniczna: agenci-worktree odgałęziają się od `master`, więc **follow-up na świeżo zmergowanych plikach
robimy inline lub agentem nieizolowanym** (żeby widział pliki z `piotr/dev`). Master scalany end-of-day (Piotr + Filip).
