<!-- GSD:project-start source:PROJECT.md -->
## Project

**Citadel Architect**

Citadel Architect to izometryczny (2:1) city-builder w Unity (C#), gdzie gracz zarządza nowo powstałą kolonią — buduje budynki na siatce, łańcuchy produkcyjne i reaguje na losowe zdarzenia. Projekt zaliczeniowy "Tworzenie gier II" (zespół: Filip Wojtasiński 37747, Piotr Mól 36395). Obecny prototyp z Etapu III (commit `12c2f4a`) pokrywa ~75-80% Sprintów 1-2: grid, budowanie, zasoby, populacja, 1 zdarzenie (Susza). **Ten milestone dodaje nową warstwę gameplay'u: system najazdów wrogów (raid/oblężenie) z fizycznymi jednostkami i obroną osady.**

**Core Value:** Gracz musi reagować na presję dwojako — ekonomicznie (łańcuchy produkcyjne) **i militarnie** (raidy z wrogami, którzy chcą zniszczyć Cytadelę). Bez systemu najazdów gra jest pasywnym economy management; z nim pojawia się napięcie strategiczne i decyzja "ile inwestuję w obronę vs ekonomię".

### Constraints

- **Tech stack**: Unity 2D + C# — bez ECS/DOTS, klasyczny MonoBehaviour. Wynika z istniejącego kodu i ograniczeń kursu.
- **Timeline**: projekt zaliczeniowy, kalendarz akademicki 2025/2026 sem. letni — Sprint 3 oryginalnie 8-25 maja; raid system jest dodatkiem na top of plan.
- **Compatibility**: nowy kod musi działać z istniejącymi singletonami (`ResourceManager.Instance`, `PopulationManager.Instance`, `GameEventSystem.Instance`).
- **Performance**: 50×50 grid, do ~20-30 jednostek wroga + 5-15 cywili/wojowników podczas raidu. Pathfinding musi być wystarczająco szybki (re-pathing przy zmianach grid'a, ale nie co frame).
- **Graphics**: na razie kwadraty jako sprite jednostek (placeholder), finalna grafika izometryczna potem (osobny milestone).
- **Game balance**: konkretne liczby (HP cywila/wojownika/wroga, ilość zasobów na rekrutację) → ustalimy iteracyjnie podczas testów, nie a priori.
<!-- GSD:project-end -->

<!-- GSD:stack-start source:STACK.md -->
## Technology Stack

Technology stack not yet documented. Will populate after codebase mapping or first phase.
<!-- GSD:stack-end -->

<!-- GSD:conventions-start source:CONVENTIONS.md -->
## Conventions

Conventions not yet established. Will populate as patterns emerge during development.
<!-- GSD:conventions-end -->

<!-- GSD:architecture-start source:ARCHITECTURE.md -->
## Architecture

Architecture not yet mapped. Follow existing patterns found in the codebase.
<!-- GSD:architecture-end -->

<!-- GSD:workflow-start source:GSD defaults -->
## GSD Workflow Enforcement

Before using Edit, Write, or other file-changing tools, start work through a GSD command so planning artifacts and execution context stay in sync.

Use these entry points:
- `/gsd:quick` for small fixes, doc updates, and ad-hoc tasks
- `/gsd:debug` for investigation and bug fixing
- `/gsd:execute-phase` for planned phase work

Do not make direct repo edits outside a GSD workflow unless the user explicitly asks to bypass it.
<!-- GSD:workflow-end -->



<!-- GSD:profile-start -->
## Developer Profile

> Profile not yet configured. Run `/gsd:profile-user` to generate your developer profile.
> This section is managed by `generate-claude-profile` -- do not edit manually.
<!-- GSD:profile-end -->
