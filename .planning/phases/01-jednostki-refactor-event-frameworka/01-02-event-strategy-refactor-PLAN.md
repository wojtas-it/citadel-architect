---
phase: 01-jednostki-refactor-event-frameworka
plan: 02
type: execute
wave: 1
depends_on:
  - 01
files_modified:
  - Assets/Scripts/Events/GameEventSystem.cs
  - Assets/Scripts/Events/BaseGameEvent.cs
  - Assets/Scripts/Events/DroughtEvent.cs
autonomous: true
requirements:
  - EVT-01
  - EVT-02
requirements_addressed:
  - EVT-01
  - EVT-02
must_haves:
  truths:
    - "BaseGameEvent is an abstract class with abstract OnStart() / OnTick(float) / OnEnd() lifecycle hooks"
    - "DroughtEvent extends BaseGameEvent and overrides the three lifecycle methods + DisplayName + Duration"
    - "GameEventSystem internally uses Dictionary<Type, BaseGameEvent> activeEvents and exposes generic StartEvent<T>() / EndEvent<T>() / IsActive<T>() / GetActive<T>()"
    - "EVT-06 single-event enforcement: StartEvent<T>() rejects when any event is already active and logs a warning"
    - "Legacy public API surface preserved (isEventActive, currentEventName, eventTimeRemaining, StartDrought(), GetEventTimerText(), OnEventStarted, OnEventEnded, OnEventTick) — GameScene button binding still resolves at runtime"
    - "Susza 1:1 semantic regression: 120s duration, same Polish log strings (`SUSZA rozpoczęta! ...` / `Susza zakończona!` — see encoding note in Task 2.3), EventTimerDisplay HUD shows 'SUSZA mm:ss (brak produkcji!)' with correct Polish characters"
  artifacts:
    - path: "Assets/Scripts/Events/BaseGameEvent.cs"
      provides: "Abstract base class for Strategy event framework"
      contains: "public abstract class BaseGameEvent"
    - path: "Assets/Scripts/Events/DroughtEvent.cs"
      provides: "Concrete Susza event subclass"
      contains: "public class DroughtEvent : BaseGameEvent"
    - path: "Assets/Scripts/Events/GameEventSystem.cs"
      provides: "Refactored singleton with Strategy storage + facade for scene compat"
      contains: "Dictionary<System.Type, BaseGameEvent> activeEvents"
  key_links:
    - from: "GameScene.unity Button OnClick (Wywołaj suszę)"
      to: "GameEventSystem.StartDrought()"
      via: "Unity scene asset m_MethodName binding at GameScene.unity:4134 — MUST NOT rename or remove StartDrought()"
      pattern: "public void StartDrought\\(\\)"
    - from: "EventTimerDisplay.Update()"
      to: "GameEventSystem.Instance.isEventActive + GetEventTimerText()"
      via: "Legacy facade properties — same behavior, computed from activeEvents dictionary"
      pattern: "GameEventSystem\\.Instance\\.(isEventActive|GetEventTimerText)"
    - from: "GameEventSystem.StartEvent<T>()"
      to: "EVT-06 single-event guard"
      via: "if (activeEvents.Count > 0) { Debug.LogWarning(...); return false; }"
      pattern: "activeEvents\\.Count > 0"
---

<objective>
Refactor `GameEventSystem` from hardcoded `StartDrought()` to extensible Strategy framework (`BaseGameEvent` + `DroughtEvent`) while preserving 100% backward compatibility for the existing `Wywołaj suszę` button binding and the `EventTimerDisplay` HUD timer. Susza must work 1:1 semantically identically after this plan (120s, same Polish log content, button still triggers, HUD timer still shows).

Purpose: EVT-01 (Strategy pattern adoption) and EVT-02 (regression-free Susza). Sets up Phase 5 to add `RaidEvent : BaseGameEvent` trivially.

Output:
- NEW `Assets/Scripts/Events/BaseGameEvent.cs` (abstract Strategy base)
- NEW `Assets/Scripts/Events/DroughtEvent.cs` (concrete subclass for Susza)
- REFACTORED `Assets/Scripts/Events/GameEventSystem.cs` (Dictionary<Type, BaseGameEvent> internals + legacy facade + StartDrought wrapper)
</objective>

<execution_context>
- Plan 04 (ProductionBuilding callsite swap) depends on this.
- Plan 06 (manual smoke verification) depends on this.
- Wave 1 parallel: Plan 03 (Units) runs at the same time — they touch disjoint folders (Events/ vs Units/).
</execution_context>

<context>
@CLAUDE.md
@.planning/phases/01-jednostki-refactor-event-frameworka/01-CONTEXT.md
@.planning/phases/01-jednostki-refactor-event-frameworka/01-RESEARCH.md
@Assets/Scripts/Events/GameEventSystem.cs
@Assets/Scripts/Production/ProductionBuilding.cs
@Assets/Scripts/UI/EventTimerDisplay.cs

<interfaces>
<!-- Current GameEventSystem public API surface (MUST be preserved) -->
- public static GameEventSystem Instance
- public bool isEventActive = false                  // → becomes computed property
- public string currentEventName = ""                // → becomes computed property
- public float eventTimeRemaining = 0f               // → becomes computed property
- public event Action OnEventStarted
- public event Action OnEventEnded
- public event Action OnEventTick
- public void StartDrought()                         // → 1-line wrapper delegating to StartEvent<DroughtEvent>()
- public string GetEventTimerText()                  // returns "mm:ss" — preserved exact format

<!-- External callsites (verified by RESEARCH.md — only these 3 consumers): -->
1. Assets/Scripts/Production/ProductionBuilding.cs:31  → reads `isEventActive`
   Assets/Scripts/Production/ProductionBuilding.cs:33  → reads `currentEventName == "Susza"`
   (Plan 04 will replace this with IsActive<DroughtEvent>(). This plan PRESERVES the legacy fields so Plan 04 can swap independently.)
2. Assets/Scripts/UI/EventTimerDisplay.cs:13-14, 22, 44, 53-54  → subscribes OnEventStarted/Ended + reads isEventActive + calls GetEventTimerText()
3. Assets/Scenes/GameScene.unity:4133-4134 → UnityEvent button binding to GameEventSystem.StartDrought (BINARY YAML — DO NOT EDIT scene; preserve method name in code)

<!-- Existing log content to preserve SEMANTICALLY (EVT-02 requirement: "te same logi") — NOT byte-identical -->
<!-- ENCODING NOTE: The existing GameEventSystem.cs file is saved in Windows-1250 encoding, which Unity 6 reads as UTF-8. -->
<!-- At runtime the existing logs render as MANGLED text (e.g. "SUSZA rozpocz?ta!" with `?` or `�` instead of `ę`). -->
<!-- The new file MUST be written in UTF-8 — this FIXES the display so Polish chars render correctly (an IMPROVEMENT). -->
<!-- This is acceptable per D-08: log SEMANTICS (trigger, lifecycle, human-readable content) are preserved; the encoding fix is a side benefit. -->
- StartDrought log (canonical UTF-8 text — what should appear in GameLog after refactor): "SUSZA rozpoczęta! Pole Zboża i Zbieracze nie produkują przez 2 minuty."
- EndEvent log    (canonical UTF-8 text): "Susza zakończona!"  (format: $"{currentEventName} zakończona!")
- EVT-06 guard log (canonical UTF-8 text): "Zdarzenie już aktywne!"
</interfaces>
</context>

<tasks>

<task type="auto">
  <name>Task 2.1: Create BaseGameEvent abstract class</name>
  <files>Assets/Scripts/Events/BaseGameEvent.cs</files>
  <read_first>
    - Assets/Scripts/Events/GameEventSystem.cs (FULL — understand current Susza lifecycle: tick decrement, EndEvent on zero, log strings)
    - .planning/phases/01-jednostki-refactor-event-frameworka/01-RESEARCH.md §"Pattern 1: Strategy Pattern with Facade" lines 266-294 (BaseGameEvent code sketch)
  </read_first>
  <action>
    Create NEW file `Assets/Scripts/Events/BaseGameEvent.cs` with EXACTLY this content:

    ```csharp
    using UnityEngine;

    /// <summary>
    /// Strategy base class for game events. Each concrete event (Drought, Raid, ...) implements
    /// OnStart/OnTick/OnEnd lifecycle. GameEventSystem stores active events in a Dictionary&lt;Type, BaseGameEvent&gt;
    /// and ticks them in Update.
    /// </summary>
    public abstract class BaseGameEvent
    {
        /// <summary>Polish display name for UI/logs (e.g. "Susza", "Najazd").</summary>
        public abstract string DisplayName { get; }

        /// <summary>Total duration in seconds. Hardcoded per event subclass for now (Phase 1).</summary>
        public abstract float Duration { get; }

        /// <summary>Seconds elapsed since Start() was called. Driven by Tick().</summary>
        public float ElapsedTime { get; private set; }

        /// <summary>Seconds remaining (clamped to 0).</summary>
        public float TimeRemaining => Mathf.Max(0f, Duration - ElapsedTime);

        /// <summary>True once ElapsedTime >= Duration; GameEventSystem reads this to auto-EndEvent.</summary>
        public bool IsFinished => ElapsedTime >= Duration;

        // Sealed framework methods — concrete events override the protected hooks below.

        public void Start()
        {
            ElapsedTime = 0f;
            OnStart();
        }

        public void Tick(float deltaTime)
        {
            ElapsedTime += deltaTime;
            OnTick(deltaTime);
        }

        public void End()
        {
            OnEnd();
        }

        // === Strategy hooks — override in subclass ===

        protected abstract void OnStart();
        protected abstract void OnTick(float deltaTime);
        protected abstract void OnEnd();
    }
    ```

    DO NOT add any other content to this file. DO NOT add namespace block (codebase uses global namespace — verified by reading existing Events/GameEventSystem.cs which has no namespace). Save the file in UTF-8 (Unity 6 default for .cs source).
  </action>
  <verify>
    <automated>MISSING — manual project convention. Verify: file exists, grep matches below, Unity Editor recompile clean.</automated>
  </verify>
  <acceptance_criteria>
    - `Assets/Scripts/Events/BaseGameEvent.cs` exists
    - `grep -c "public abstract class BaseGameEvent" Assets/Scripts/Events/BaseGameEvent.cs` returns 1
    - `grep -c "public abstract string DisplayName" Assets/Scripts/Events/BaseGameEvent.cs` returns 1
    - `grep -c "public abstract float Duration" Assets/Scripts/Events/BaseGameEvent.cs` returns 1
    - `grep -c "protected abstract void OnStart()" Assets/Scripts/Events/BaseGameEvent.cs` returns 1
    - `grep -c "protected abstract void OnTick(float deltaTime)" Assets/Scripts/Events/BaseGameEvent.cs` returns 1
    - `grep -c "protected abstract void OnEnd()" Assets/Scripts/Events/BaseGameEvent.cs` returns 1
    - `grep -c "public bool IsFinished" Assets/Scripts/Events/BaseGameEvent.cs` returns 1
    - `grep -c "public float TimeRemaining" Assets/Scripts/Events/BaseGameEvent.cs` returns 1
    - File contains NO `namespace` keyword (global namespace convention)
    - Unity Editor compile clean after file save (no console errors)
  </acceptance_criteria>
  <done>
    BaseGameEvent.cs file exists with abstract class + 3 abstract lifecycle methods + DisplayName/Duration/ElapsedTime/TimeRemaining/IsFinished. Compiles standalone (DroughtEvent in Task 2.2 will reference it).
  </done>
</task>

<task type="auto">
  <name>Task 2.2: Create DroughtEvent concrete subclass</name>
  <files>Assets/Scripts/Events/DroughtEvent.cs</files>
  <read_first>
    - Assets/Scripts/Events/BaseGameEvent.cs (just created in Task 2.1 — confirm abstract surface)
    - Assets/Scripts/Events/GameEventSystem.cs (FULL — current Susza: Duration=120f, no per-tick custom logic, EndEvent just resets state)
    - .planning/phases/01-jednostki-refactor-event-frameworka/01-RESEARCH.md §"DroughtEvent.cs" lines 297-313
  </read_first>
  <action>
    Create NEW file `Assets/Scripts/Events/DroughtEvent.cs` with EXACTLY this content (UTF-8 encoding):

    ```csharp
    using UnityEngine;

    /// <summary>
    /// Susza event: pauses production of "zboze" and "jagody" for 120s (D-06).
    /// Production pause is NOT implemented here — ProductionBuilding.cs polls
    /// GameEventSystem.Instance.IsActive&lt;DroughtEvent&gt;() in its Update loop (Plan 04 will wire that callsite).
    /// </summary>
    public class DroughtEvent : BaseGameEvent
    {
        public override string DisplayName => "Susza";

        /// <summary>D-06: 120s identical to pre-refactor behavior.</summary>
        public override float Duration => 120f;

        protected override void OnStart()
        {
            // Production pause is enforced by ProductionBuilding querying IsActive<DroughtEvent>() in Update —
            // no per-event setup needed. Detail log emitted by GameEventSystem.StartEvent<T>() (preserves "SUSZA rozpoczęta!" string).
        }

        protected override void OnTick(float deltaTime)
        {
            // No per-frame work — TimeRemaining is computed by BaseGameEvent from ElapsedTime.
        }

        protected override void OnEnd()
        {
            // EndEvent log emitted by GameEventSystem (preserves "Susza zakończona!" string).
        }
    }
    ```

    DO NOT add namespace. DO NOT change DisplayName from "Susza" — `EventTimerDisplay` reads it indirectly via `currentEventName` legacy facade and emits "SUSZA mm:ss (brak produkcji!)". The display name "Susza" is exact-match used by `currentEventName` to identify which event is running.
  </action>
  <verify>
    <automated>MISSING — manual project convention. Verify via grep below + Unity compile clean.</automated>
  </verify>
  <acceptance_criteria>
    - `Assets/Scripts/Events/DroughtEvent.cs` exists
    - `grep -c "public class DroughtEvent : BaseGameEvent" Assets/Scripts/Events/DroughtEvent.cs` returns 1
    - `grep -c 'public override string DisplayName => "Susza"' Assets/Scripts/Events/DroughtEvent.cs` returns 1
    - `grep -c "public override float Duration => 120f" Assets/Scripts/Events/DroughtEvent.cs` returns 1
    - `grep -c "protected override void OnStart()" Assets/Scripts/Events/DroughtEvent.cs` returns 1
    - `grep -c "protected override void OnTick(float deltaTime)" Assets/Scripts/Events/DroughtEvent.cs` returns 1
    - `grep -c "protected override void OnEnd()" Assets/Scripts/Events/DroughtEvent.cs` returns 1
    - Unity Editor compile clean after file save
  </acceptance_criteria>
  <done>
    DroughtEvent.cs exists, inherits BaseGameEvent, overrides 3 lifecycle hooks (empty bodies — log strings emitted by GameEventSystem in Task 2.3) and 2 abstract properties (DisplayName="Susza", Duration=120f).
  </done>
</task>

<task type="auto">
  <name>Task 2.3: Refactor GameEventSystem to Dictionary&lt;Type, BaseGameEvent&gt; with legacy facade</name>
  <files>Assets/Scripts/Events/GameEventSystem.cs</files>
  <read_first>
    - Assets/Scripts/Events/GameEventSystem.cs (FULL — current implementation; you are REPLACING the body but PRESERVING the public surface. Note the existing file may DISPLAY mangled Polish characters because it is saved in Windows-1250 — see ENCODING NOTE in <action> for how to handle this.)
    - Assets/Scripts/Events/BaseGameEvent.cs (just created — abstract base)
    - Assets/Scripts/Events/DroughtEvent.cs (just created — concrete subclass referenced by StartDrought wrapper)
    - Assets/Scripts/UI/EventTimerDisplay.cs (FULL — verifies legacy field/event surface this code MUST expose)
    - Assets/Scripts/Production/ProductionBuilding.cs lines 31-41 (verifies legacy field/string surface preserved; Plan 04 will swap this callsite but in THIS plan it MUST keep working)
    - Assets/Scenes/GameScene.unity lines 4129-4143 (verifies the m_MethodName: StartDrought binding — DO NOT rename this method)
    - .planning/phases/01-jednostki-refactor-event-frameworka/01-RESEARCH.md §"Pattern 1: Strategy Pattern with Facade" lines 162-263 (full code sketch)
  </read_first>
  <action>
    **ENCODING NOTE (MEDIUM-1 fix):** The existing `Assets/Scripts/Events/GameEventSystem.cs` is saved in Windows-1250 encoding (not UTF-8), so its Polish characters (ż, ą, ę) currently render as mangled glyphs (`?` or `�`) when Unity 6 reads the source as UTF-8 — meaning the runtime log strings ALREADY appear broken (e.g. `"SUSZA rozpocz?ta!"` instead of `"SUSZA rozpoczęta!"`). Write the NEW file in **UTF-8 encoding** (Unity 6 default for .cs source). This is an IMPROVEMENT over the baseline — Polish characters in GameLog and Console will display correctly after the refactor. The change is acceptable per D-08 because LOG SEMANTICS are preserved (same trigger, same lifecycle, same human-readable Polish words "SUSZA rozpoczęta", "Susza zakończona", "Zdarzenie już aktywne"). We are NOT trying to recreate the baseline's mangled glyphs — that would be a regression.

    REPLACE the ENTIRE contents of `Assets/Scripts/Events/GameEventSystem.cs` with EXACTLY this implementation (save as UTF-8). The legacy public surface (Instance, isEventActive, currentEventName, eventTimeRemaining, OnEventStarted/Ended/Tick, StartDrought(), GetEventTimerText()) MUST remain because (a) ProductionBuilding.cs reads isEventActive + currentEventName in Update (Plan 04 swaps this later — but THIS plan must keep current behavior intact), (b) EventTimerDisplay.cs reads isEventActive + calls GetEventTimerText() + subscribes to OnEventStarted/Ended, (c) GameScene.unity binds button OnClick → StartDrought() by string method name.

    ```csharp
    using System;
    using System.Collections.Generic;
    using UnityEngine;

    /// <summary>
    /// Strategy event system. Concrete events (DroughtEvent, future RaidEvent) live in activeEvents Dictionary.
    /// EVT-06 (single active event) enforced in StartEvent. Legacy fields kept as computed properties
    /// so ProductionBuilding / EventTimerDisplay / GameScene.unity button binding keep working unchanged.
    /// </summary>
    public class GameEventSystem : MonoBehaviour
    {
        public static GameEventSystem Instance { get; private set; }

        // === NEW Strategy storage ===
        private readonly Dictionary<Type, BaseGameEvent> activeEvents = new Dictionary<Type, BaseGameEvent>();

        [Header("Current Event (legacy — kept for compat; computed at runtime)")]
        // NOTE: these are READ-ONLY computed properties. Inspector serialized values from the old scene file
        // (isEventActive: 0, currentEventName: "", eventTimeRemaining: 0) become orphaned no-op values —
        // safe per RESEARCH.md §"Runtime State Inventory".
        public bool isEventActive => activeEvents.Count > 0;
        public string currentEventName => GetActiveDisplayName();
        public float eventTimeRemaining => GetActiveTimeRemaining();

        public event Action OnEventStarted;
        public event Action OnEventEnded;
        public event Action OnEventTick;

        void Awake()
        {
            if (Instance == null)
                Instance = this;
            else
                Destroy(gameObject);
        }

        void Update()
        {
            // EVT-06: at most one event active — but iterate safely in case future changes allow more.
            BaseGameEvent toEnd = null;
            foreach (var ev in activeEvents.Values)
            {
                ev.Tick(Time.deltaTime);
                OnEventTick?.Invoke();
                if (ev.IsFinished) { toEnd = ev; break; }
            }
            if (toEnd != null)
                EndEventInternal(toEnd.GetType());
        }

        // === NEW generic API ===

        /// <summary>
        /// Start an event of type T. Returns false if another event is already active (EVT-06).
        /// Emits the SAME log content as the original hardcoded StartDrought() to preserve UX:
        /// "SUSZA rozpoczęta! Pole Zboża i Zbieracze nie produkują przez 2 minuty." for DroughtEvent.
        /// For other future events, emits "$"{DisplayName} rozpoczęta!"".
        /// </summary>
        public bool StartEvent<T>() where T : BaseGameEvent, new()
        {
            if (activeEvents.Count > 0)
            {
                Debug.LogWarning("Zdarzenie już aktywne!");
                return false;
            }

            T newEvent = new T();
            activeEvents[typeof(T)] = newEvent;
            newEvent.Start();

            // Preserve EXACT legacy Susza log content; for any other event use generic format.
            if (newEvent is DroughtEvent)
                Debug.Log("SUSZA rozpoczęta! Pole Zboża i Zbieracze nie produkują przez 2 minuty.");
            else
                Debug.Log($"{newEvent.DisplayName} rozpoczęta!");

            OnEventStarted?.Invoke();
            return true;
        }

        public void EndEvent<T>() where T : BaseGameEvent => EndEventInternal(typeof(T));

        void EndEventInternal(Type t)
        {
            if (activeEvents.TryGetValue(t, out var ev))
            {
                ev.End();
                Debug.Log($"{ev.DisplayName} zakończona!");
                activeEvents.Remove(t);
                OnEventEnded?.Invoke();
            }
        }

        public bool IsActive<T>() where T : BaseGameEvent => activeEvents.ContainsKey(typeof(T));

        public T GetActive<T>() where T : BaseGameEvent
            => activeEvents.TryGetValue(typeof(T), out var ev) ? (T)ev : null;

        // === LEGACY compatibility wrappers ===

        /// <summary>Kept for GameScene.unity:4133-4134 UnityEvent button binding — DO NOT rename.</summary>
        public void StartDrought() => StartEvent<DroughtEvent>();

        /// <summary>Used by EventTimerDisplay.cs:44 — formats remaining time as "mm:ss".</summary>
        public string GetEventTimerText()
        {
            float remaining = GetActiveTimeRemaining();
            int minutes = Mathf.FloorToInt(remaining / 60f);
            int seconds = Mathf.FloorToInt(remaining % 60f);
            return $"{minutes:00}:{seconds:00}";
        }

        // === Internal helpers ===

        string GetActiveDisplayName()
        {
            foreach (var ev in activeEvents.Values) return ev.DisplayName;
            return "";
        }

        float GetActiveTimeRemaining()
        {
            foreach (var ev in activeEvents.Values) return ev.TimeRemaining;
            return 0f;
        }
    }
    ```

    Key requirements (do not skip):
    - **File encoding: UTF-8** — MEDIUM-1 fix. The old file was Win-1250, runtime logs were mangled. New UTF-8 file fixes Polish character display.
    - **Method name `StartDrought()` MUST stay** — scene asset binds by string name. Verified by `Assets/Scenes/GameScene.unity` line 4134 `m_MethodName: StartDrought`.
    - **Log content `"SUSZA rozpoczęta! Pole Zboża i Zbieracze nie produkują przez 2 minuty."`** MUST be emitted on Susza start (exact UTF-8 Polish letters — preserves the SEMANTIC content of the existing log; the BYTES differ from the old Win-1250 source but the display in Unity Console + GameLog will now show CORRECT Polish characters, which is an improvement, not a regression).
    - **Log content `"{DisplayName} zakończona!"`** with `DisplayName = "Susza"` produces `"Susza zakończona!"` matching the semantic intent of the original line 57.
    - **`currentEventName`** must return `"Susza"` when DroughtEvent active (matches existing ProductionBuilding.cs:33 string compare `currentEventName == "Susza"` — Plan 04 will swap to typed check, but THIS plan must keep behavior).
    - **`isEventActive`, `eventTimeRemaining`** become read-only properties (no setter). Old serialized scene values become harmless no-ops.
    - **`GetEventTimerText()`** unchanged signature returns `"mm:ss"` — used by EventTimerDisplay.cs:44 to build `"SUSZA mm:ss (brak produkcji!)"`.
    - **`OnEventStarted` / `OnEventEnded` / `OnEventTick`** events MUST still fire from the same trigger points (StartEvent, EndEventInternal, every tick).
  </action>
  <verify>
    <automated>MISSING — manual project convention. Manual play-mode test described in acceptance_criteria below.</automated>
  </verify>
  <acceptance_criteria>
    - `grep -c "Dictionary<Type, BaseGameEvent> activeEvents" Assets/Scripts/Events/GameEventSystem.cs` returns 1
    - `grep -c "public bool StartEvent<T>" Assets/Scripts/Events/GameEventSystem.cs` returns 1
    - `grep -c "public void EndEvent<T>" Assets/Scripts/Events/GameEventSystem.cs` returns 1
    - `grep -c "public bool IsActive<T>" Assets/Scripts/Events/GameEventSystem.cs` returns 1
    - `grep -c "public T GetActive<T>" Assets/Scripts/Events/GameEventSystem.cs` returns 1
    - `grep -c "public void StartDrought()" Assets/Scripts/Events/GameEventSystem.cs` returns 1 (LEGACY WRAPPER — MUST exist for scene binding)
    - `grep -c "public bool isEventActive" Assets/Scripts/Events/GameEventSystem.cs` returns 1 (now a property)
    - `grep -c "public string currentEventName" Assets/Scripts/Events/GameEventSystem.cs` returns 1 (now a property)
    - `grep -c "public float eventTimeRemaining" Assets/Scripts/Events/GameEventSystem.cs` returns 1 (now a property)
    - `grep -c "public string GetEventTimerText" Assets/Scripts/Events/GameEventSystem.cs` returns 1
    - `grep -c "Zdarzenie już aktywne" Assets/Scripts/Events/GameEventSystem.cs` returns 1 (EVT-06 single-event guard log — UTF-8 Polish chars)
    - `grep -c "SUSZA rozpoczęta" Assets/Scripts/Events/GameEventSystem.cs` returns 1 (semantic content preserved — UTF-8 Polish chars)
    - `grep -c "zakończona" Assets/Scripts/Events/GameEventSystem.cs` returns 1 (preserved end log format — UTF-8 Polish chars)
    - Unity Editor recompiles clean (no errors)
    - **Manual Polish-character display check (MEDIUM-1 fix verification)**: After saving the file, open Unity Editor Console. Verify there are NO encoding-warning messages about the file. Then in Play mode, after clicking the Susza button, verify the GameLog message renders Polish characters CORRECTLY: `SUSZA rozpoczęta! Pole Zboża i Zbieracze nie produkują przez 2 minuty.` (with proper `ę`, `ż`, `ą` glyphs visible — NOT `?` or `�`). If the new logs display mangled characters, the file was not saved as UTF-8 — fix the encoding and retry. (The baseline pre-refactor file showed mangled glyphs; this refactor makes them correct.)
    - **Manual play-mode regression test** (covers EVT-02): Open Unity Editor → load GameScene → Press Play → console clean → click "Wywołaj suszę" button in the in-game UI → GameLog shows `SUSZA rozpoczęta! Pole Zboża i Zbieracze nie produkują przez 2 minuty.` (with correct Polish characters ż, ą, ę visible — UTF-8 source ensures display is not mangled) → HUD timer panel appears displaying "SUSZA 02:00 (brak produkcji!)" → timer counts down second by second → ResourceManager `zboze` value does NOT increase for 120s (any Pole Zboża that was producing stops) → after 120s GameLog shows `Susza zakończona!` (correct Polish `ń`, `ż` glyphs) → HUD timer panel hides → Pole Zboża resumes producing zboze.
    - **Single-event guard test**: While Susza is active, click "Wywołaj suszę" button AGAIN → console shows warning `Zdarzenie już aktywne!` (with correct Polish `ż` glyph) and no second event starts (EVT-06 enforced).
  </acceptance_criteria>
  <done>
    GameEventSystem.cs refactored to Strategy and saved as UTF-8. Susza works 1:1 semantically identical to baseline (button, log content, HUD timer, production pause for 120s). Polish characters render correctly in Console/GameLog (improvement over baseline's mangled glyphs — acceptable per D-08 since log SEMANTICS are preserved). All legacy callsites (ProductionBuilding + EventTimerDisplay + scene button) keep working unchanged. EVT-01 + EVT-02 satisfied at framework level; Plan 04 will modernize the ProductionBuilding callsite (legacy string compare path also keeps working until then because `currentEventName` property still returns "Susza").
  </done>
</task>

</tasks>

<verification>
After this plan: Unity Editor recompiles cleanly. Susza button in GameScene triggers the new Strategy code path via `StartDrought() → StartEvent<DroughtEvent>()`. Polish log characters render correctly in Console/GameLog (UTF-8 — an improvement over the baseline's Windows-1250 mangled glyphs). ProductionBuilding's existing `currentEventName == "Susza"` check still works (via the computed property facade). EventTimerDisplay HUD timer still shows correctly. EVT-06 enforces single active event. Plan 03 (Units) runs in parallel — no file conflict. Plan 04 will then upgrade the ProductionBuilding callsite to the typed `IsActive<DroughtEvent>()` API.
</verification>

<success_criteria>
- BaseGameEvent abstract class exists with OnStart/OnTick/OnEnd hooks
- DroughtEvent extends BaseGameEvent with DisplayName="Susza", Duration=120f
- GameEventSystem uses Dictionary&lt;Type, BaseGameEvent&gt; activeEvents internally
- StartEvent&lt;T&gt;() / EndEvent&lt;T&gt;() / IsActive&lt;T&gt;() / GetActive&lt;T&gt;() generic API works
- StartDrought() legacy method preserved as 1-line wrapper
- isEventActive / currentEventName / eventTimeRemaining preserved as computed properties
- EVT-06 single-event guard logs `Zdarzenie już aktywne!` (correct Polish chars) and blocks second start
- Susza regression-free (semantically): button works, 120s duration, same Polish log content (now rendered correctly in UTF-8 — an improvement), HUD timer, production pause
- New file saved in UTF-8 — Polish characters render correctly (MEDIUM-1 fix)
- Wave 1 sibling Plan 03 (Units) runs in parallel without conflict (different folders)
</success_criteria>

<output>
After completion: full Susza flow plays semantically identically to pre-refactor (with Polish characters now rendered correctly in UTF-8); new Strategy framework ready for Plan 04 (ProductionBuilding callsite swap) and Phase 5 RaidEvent. Commit message suggestion: `refactor(events): introduce BaseGameEvent Strategy framework + DroughtEvent + facade (EVT-01, EVT-02)`.
</output>
</content>
</invoke>