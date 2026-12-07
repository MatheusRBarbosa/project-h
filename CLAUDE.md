# Project H

A 3D low-poly city builder with a cozy solarpunk mood, built in Godot 4.7.2 with C#. In the future, AIs manage every city. A new city is being founded and the player writes the routine its AI will follow. The player never manages the city directly: they write code, and the AI runs the city with it.

The player's code is written in the game's own language, the **ai language** (`.ai` files, `main.ai` is the entry point). Its syntax is defined in the ai language reference in the knowledge base.

Current goal: a playable MVP, grown one small step at a time. Design facts live in the game design page; settled decisions in the decision log. Both are in the Notion knowledge base (below). Read both before proposing anything.

## Where things go

This repository root holds everything related to the project, one folder per kind of work. `game/` holds everything that is the game itself: the Godot project, its C# code, its tests and its tooling. Nothing game-specific goes at the root.

```
game/                               the game itself (Godot project root)
  project.godot
  ProjectH.sln                      Godot project + Scripting + tests
  ProjectH.csproj                   Godot side (Godot.NET.Sdk 4.7.2): UI/, Entities/, scenes
  Scripting/                        the ai language: Godot-free C# library, net8.0
    ProjectH.Scripting.csproj
    Lexer/  Parser/  Runtime/       the language itself
    API/                            what the player's scripts can use (e.g. GlobalVariables.cs)
  UI/                               UI components, one folder each (UI/CodeEditor/)
  Entities/                         things the player interacts with in the world (models etc.)
  tests/ProjectH.Scripting.Tests/   xUnit, net10.0
  tools/godot.sh                    wrapper around the Godot .NET build
  assets/models/                    exported .glb models
blender/                            Blender sources (.blend) and asset briefs
.claude/agents/                     agent definitions
```

New kinds of work get their own folder at the root, next to `game/` and `blender/`.

`Scripting/` is compiled on its own so the compiler guarantees it never touches Godot types, which is what lets the language be tested with plain `dotnet test`. `UI/` and `Entities/` are compiled by the Godot project and may use Scripting, never the other way round.

`game/Scripting/`, `game/tests/` and `game/tools/` each contain a `.gdignore` so the Godot editor skips them (they do not appear in its FileSystem dock), and `ProjectH.csproj` excludes them from the Godot assembly. Keep both in place when adding projects inside `game/`.

## Knowledge base (Notion)

Every design document lives in the Notion database **Project-h KB**, reached through the `notion` MCP server (`mcp__notion__*` tools): https://app.notion.com/p/41d5b59a72fd807f8b32f36dd7d414ee. One page per document; the user reads and edits them there, so always fetch them fresh. The repository has no `docs/` folder any more; do not recreate one.

- Data source: `collection://41d5b59a-72fd-8072-bab5-000b0d695acf`. Properties: `Doc name`, `Category` (`Feature`, `Game design`, `Decision log`, `Language`, `Modules`, `Art style`, `Spec`, `Process`, `System`), on specs `Spec #` and `Status`, and on system pages `Group` (`UI`, `Modules`, `Events`, `Behavior`).
- Views: **Features** (start here) `?v=41d5b59a72fd81af8ae5000c59196cb1`, **Rules** (every non-spec document) `?v=41d5b59a72fd812085b9000cb3e5b747`, **Specs** (newest first) `?v=41d5b59a72fd81b5a8c8000c16a396a5`, **Spec board** (by status) `?v=41d5b59a72fd8127858f000cef7eeb23`, **Systems** (board of system pages by group) `?v=4215b59a72fd81098d84000c0ba4b710`.
- **System pages** (Category `System`) are the user's map of the whole game: one page per item of their systems diagram, in four groups. UI: Control modules, Charts. Modules: Population, Economy, Administration, Utilities, Telecom, Housing, Commercial, Industry, Offices, Health, Security, Emergency, Education, Transport, Environment, Tourism, Leisure. Events: Natural, Foreign, Internal. Behavior: Streets and avenues, Building placement. They start as title-only stubs and are designed one at a time with the user. A system that is built is also a feature page (Category `System` + `Feature`) and holds that module's own rules: Population, Economy, Housing, Commercial, Industry and Health are, and "City modules and the monthly simulation" keeps only what they share (month step, principles, the one table of tunable constants). A system page without `Feature` describes intent, not what is built. Every doubt left open while designing a system, above all about how it interacts with other systems, goes in that page's `To review` section, with a mention of every other system it touches. Never leave it only in chat. Once every system is designed, a review pass goes through all those sections (the rule is on "Specs: process and template").
- Two layers. **Feature pages** (Category `Feature`) describe how each part of the game works now, for people to read: Code editor; Game window, clock and speed; Running the player's program; City world and camera; The ai language; City modules and the monthly simulation (shared rules); and the module pages Population, Economy, Housing, Commercial, Industry, Health. **Specs** are work orders, one per request, and describe a change to one or more feature pages (their `Feature` relation). Once verified, a spec is folded into its feature pages and kept as history. Tests cite spec numbers and `AC-n` ids, so specs are never merged or renumbered.
- A spec is named `NNN — Title`. Its lifecycle status is the `Status` property, not a line in the page. The process and the spec template are on the "Specs: process and template" page.

### Project H page and the Tasks board

Both databases sit under the Notion page **Project H**: https://app.notion.com/p/4225b59a72fd8068ac7aeea4f8984f60. Next to the KB it holds **Tasks**, a simple board of what is left to do: https://app.notion.com/p/4225b59a72fd80bcbdaeeae182f68457, data source `collection://4225b59a-72fd-8008-9317-000b2be09896`. Properties: `Name` (title), `Status` (`Not started`, `In progress`, `Done`), `Assign` (person). One "Board view", grouped by `Status`.

Tasks are short work items that link to the KB pages holding the detail (system page, spec, feature page); no design or criteria live on the board. The context-agent owns it: tasks are created, renamed or moved only when the user asks, never filled in on an agent's own initiative, and never deleted by an agent. When a spec matches an open task, the context-agent names it in its report, and the user is asked before the task moves.

## Pipeline for any change to game behaviour

You (the main session) are the orchestrator. Subagents cannot call each other or talk to the user, so you pass work between them and relay questions. Handoffs happen through spec pages in the knowledge base: pass each agent the spec's number, title and Notion URL.

1. **context-agent** — give it the user's request verbatim. It returns one of:
   - `STATUS: NEEDS_INPUT` with questions. Ask the user (AskUserQuestion), then send the answers back to the same agent. Do not answer on the user's behalf.
   - `STATUS: READY` with the spec's Notion URL.
2. **qa-agent, red mode** — give it the spec. It writes failing tests for every acceptance criterion.
3. **game-agent** — give it the spec. It implements until the tests pass and wires the Godot side.
4. **qa-agent, verify mode** — give it the spec. It runs everything and reports which acceptance criteria are covered. Gaps go back to step 2 or 3.
5. **context-agent, fold** — once the spec is `VERIFIED`, ask it to fold the spec into its feature pages. It returns `STATUS: FOLDED`. A spec is not done until its feature pages describe it.
6. **blender-agent** — call it when a spec lists a 3D asset under "Assets needed". It can run alongside steps 2–4.

After every step that changes files (2, 3, 4 and 6), commit on `main` and push to GitHub before moving on; commit to another branch only when the user asks for one. Never end a session with uncommitted work: everything that was not pushed was lost once already.

Do not skip or reorder steps, and do not write game code or tests yourself: tests exist before the code they check, and the spec exists before the tests. If an agent reports that a test or a spec is wrong, take it back to the agent that owns it instead of patching around it.

Exempt from the pipeline: answering questions, editing knowledge-base pages, typo-level fixes, and changes to tooling or agent definitions.

## Ownership

| Path | Owner | Notes |
|---|---|---|
| Notion knowledge base | context-agent | Feature pages, specs, design doc, decision log. qa-agent and game-agent set a spec's `Status` property only |
| Notion Tasks board | context-agent | Changed only when the user asks |
| `game/tests/` | qa-agent | xUnit tests |
| `game/Scripting/` | game-agent | The ai language, pure C#, no Godot types. qa-agent may add `NotImplementedException` stubs only |
| rest of `game/` | game-agent | Godot project: `UI/`, `Entities/`, scenes, resources. Thin layer over Scripting |
| `blender/`, `game/assets/models/` | blender-agent | `.blend` sources and exported `.glb` |

## Commands

Run from the repository root.

```bash
dotnet build game/ProjectH.sln                                         # compile everything
dotnet test game/ProjectH.sln                                          # run all tests
./game/tools/godot.sh --headless --path game --build-solutions --quit  # Godot builds its C# assembly
./game/tools/godot.sh --headless --path game --import                  # import new assets
```

## Environment

- Godot 4.7.2 .NET build. Lives at `/mnt/M2/Godot/`, not on PATH: always go through `game/tools/godot.sh` (override the location with `GODOT4_MONO`).
- .NET SDK 10. Only the .NET 10 runtime is installed, which is why the test project targets `net10.0` while Scripting and the Godot project target `net8.0`.
- Linux (CachyOS), bash. Renderer is Forward+ on Vulkan, physics is Jolt.
- Notion through the `notion` MCP server (`https://mcp.notion.com/mcp`, registered in `.mcp.json`). If its tools are missing or unauthenticated, run `/mcp` to sign in before any pipeline step.
- Blender 5.3 at `/mnt/M2/Blender/blender`, connected through the `blender` MCP server (`uvx blender-mcp`, registered in `.mcp.json`). Its tools are `mcp__blender__*`. Blender must be open with the MCP for Blender add-on's server running (it auto-starts; port 9876) before those tools work.
