# Project H — game design

Living document, owned by the context-agent. It records only what the user has decided. Anything not written here is undecided: ask, do not assume.

## Premise

In the future, AIs manage every city. A new city is being founded, and the player's job is to write the routine its AI will use to manage it.

## Core idea

A city builder where the player does not manage the city directly. The player writes code; the AI runs the city by following it.

## Look and mood

- 3D, low poly.
- Cozy, solarpunk.

## Current goal

A playable MVP. This is a proof of concept, evolved step by step in small slices.

## Technical frame

- Godot 4.7.2, C#.
- Game rules live in `core/` as plain C#, with Godot as a thin view layer on top.

## Open questions

Undecided, and not to be filled in by guessing. Raise the relevant one when a request depends on it.

- What form does the player's code take (text language, visual blocks, rules list), and how is it run safely?
- What does the city simulate (resources, citizens, buildings, energy, time)?
- What can the AI routine observe, and what actions can it take?
- What does the player do while the routine runs, and can they edit it live?
- Is there a goal, a failure state, or scoring?
- What is the smallest loop that counts as "playable" for the MVP?
- Camera and controls.
