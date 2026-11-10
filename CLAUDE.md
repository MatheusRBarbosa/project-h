# Project H

A 3D low-poly city builder with a cozy solarpunk mood, built in Godot 4.7.2 with C#. In the future, AIs manage every city. A new city is being founded and the player writes the routine its AI will follow. The player never manages the city directly: they write code, and the AI runs the city with it.

Current goal: a playable MVP, grown one small step at a time. Design facts live in `docs/game-design.md`; settled decisions in `docs/decisions.md`. Read both before proposing anything.

## Pipeline for any change to game behaviour

You (the main session) are the orchestrator. Subagents cannot call each other or talk to the user, so you pass work between them and relay questions. Handoffs happen through spec files in `docs/specs/`.

1. **context-agent** — give it the user's request verbatim. It returns one of:
   - `STATUS: NEEDS_INPUT` with questions. Ask the user (AskUserQuestion), then send the answers back to the same agent. Do not answer on the user's behalf.
   - `STATUS: READY` with a spec path.
2. **qa-agent, red mode** — give it the spec path. It writes failing tests for every acceptance criterion.
3. **game-agent** — give it the spec path. It implements until the tests pass and wires the Godot side.
4. **qa-agent, verify mode** — give it the spec path. It runs everything and reports which acceptance criteria are covered. Gaps go back to step 2 or 3.
5. **blender-agent** — call it when a spec lists a 3D asset under "Assets needed". It can run alongside steps 2–4.

Do not skip or reorder steps, and do not write game code or tests yourself: tests exist before the code they check, and the spec exists before the tests. If an agent reports that a test or a spec is wrong, take it back to the agent that owns it instead of patching around it.

Exempt from the pipeline: answering questions, editing docs, typo-level fixes, and changes to tooling or agent definitions.

## Ownership

| Path | Owner | Notes |
|---|---|---|
| `docs/` | context-agent | Specs, design doc, decision log |
| `tests/` | qa-agent | xUnit tests |
| `core/` | game-agent | Pure C# game logic, no Godot types. qa-agent may add `NotImplementedException` stubs only |
| `game/` | game-agent | Godot project: scenes, nodes, resources. Thin view layer over `core/` |
| `assets-src/`, `game/assets/models/` | blender-agent | `.blend` sources and exported `.glb` |

## Layout

```
ProjectH.sln                  game + core + tests
core/ProjectH.Core/           net8.0 class library, no Godot reference
tests/ProjectH.Core.Tests/    xUnit, net9.0
game/                         Godot project (ProjectH.csproj, Godot.NET.Sdk 4.7.2)
assets-src/                   Blender sources
tools/godot.ps1               wrapper around the Godot .NET console build
docs/                         game-design.md, decisions.md, art-style.md, specs/
```

`core/` and `tests/` sit outside `game/` on purpose: the Godot project compiles every `.cs` file under its own folder.

## Commands

Run from the repository root.

```powershell
dotnet build ProjectH.sln                                         # compile everything
dotnet test ProjectH.sln                                          # run all tests
./tools/godot.ps1 --headless --path game --build-solutions --quit # Godot builds its C# assembly
./tools/godot.ps1 --headless --path game --import                 # import new assets
```

From the Bash tool, call the wrapper as `pwsh -File tools/godot.ps1 <args>`.

## Environment

- Godot 4.7.2 .NET build. Not on PATH: always go through `tools/godot.ps1` (override the location with `GODOT4_MONO`).
- .NET SDK 9. Only the .NET 9 runtime is installed, which is why the test project targets `net9.0` while `core/` and `game/` target `net8.0`.
- Windows, PowerShell 7. Renderer is Forward+ on D3D12, physics is Jolt.
- Blender is not connected yet. It will be added through an MCP server.
