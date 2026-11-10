# Decision log

Owned by the context-agent. One entry per settled decision, newest last. A decision is changed by adding a new entry that supersedes the old one, never by rewriting history.

Format: `D-NNN · date · decision` then why, and what it rules out.

---

**D-001 · 2026-11-10 · Game code is C#.**
Why: the project was created with the Godot .NET build; the simulation and the player-code interpreter are engine-independent logic that can be tested quickly with `dotnet test`, and the compiler catches mistakes early.
Rules out: GDScript for game logic.

**D-002 · 2026-11-10 · Game rules live in `core/` with no Godot dependency; Godot is a thin view layer.**
Why: keeps rules testable without launching the engine, which is what makes writing tests before code practical.
Rules out: game rules inside node scripts.

**D-003 · 2026-11-10 · Agents work on Godot through files and the headless CLI.**
Why: no extra dependency and fully reproducible. The user opens the editor to look at results.
Rules out: a Godot MCP server, for now.

**D-004 · 2026-11-10 · Tests are written before the code they check.**
Why: the game agent implements against well-defined tests instead of its own reading of the request.
Rules out: implementing a behaviour change that has no spec and no failing test.

**D-005 · 2026-11-10 · 3D models are made in Blender through an MCP server, by a dedicated agent.**
Why: user's stated plan. The server is not connected yet.
Rules out: nothing yet.
