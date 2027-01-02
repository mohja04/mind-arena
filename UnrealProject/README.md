# THE SYNDICATE — Unreal Engine 5 foundation

A realistic, online, bilingual (English/Arabic) Mafia game targeting Android and iOS.

## Project status

This is the first Unreal C++ foundation, not a finished or packaged game. Open `TheSyndicate.uproject` with an installed Unreal Engine 5 version and let Unreal generate IDE project files.

## Current foundation

- Unreal C++ game module.
- Match size constants: 7–16 players.
- Core role enum: Citizen, Mafia, Godfather, Detective, Doctor.
- Role replication is owner-only; alive state and seat index are public.
- Server-side 60-second speaking-turn timer.
- Blueprint extension event for synchronized speaking timer UI.

## Important role-system note

The previous prototype context confirms the role families/features of Mafia, investigation, protection, and assassination, but it does not contain a complete canonical global-role catalogue or all role abilities. The five role names above are the known baseline from the previous design discussion. Do not silently invent extra roles or claim the catalogue is complete. Add the authoritative role catalogue and exact abilities once recovered from the original design source.

## Architecture direction

- Dedicated authoritative server owns role assignment, night actions, vote validation, elimination, and win checks.
- Clients own presentation only: 3D characters, emotions, camera, HUD, language selection, and local audio controls.
- Keep player identity separate from seat index.
- Never replicate hidden role information to other clients.
- Use a cryptographically secure server-side shuffle for role assignment.
- Add online session/lobby transport and voice service as separately replaceable integrations.
- Build UI with Unreal UMG and localized FText; Arabic screens must support right-to-left layout.
- Android and iOS are first-class targets; use scalable quality tiers and mobile-safe materials/lighting.

## Next implementation gates

1. Confirm Unreal Engine minor version and install Android/iOS toolchains.
2. Add GameState, PlayerController, replicated match phase and lobby/session flow.
3. Implement complete canonical role catalogue, private night actions, voting, tie rules, eliminations, and win conditions.
4. Integrate online sessions and voice chat; no voice provider is selected yet.
5. Build the noir 3D room, 7–16 dynamic seats, character rigs, emotion animation, and cinematic menu.
6. Add English/Arabic localization, RTL QA, accessibility, reconnect handling, and mobile performance profiles.
7. Run editor automation, multiplayer network tests, Android packaging, and iOS packaging/signing tests.

## Existing prototype

The previous Unity prototype remains in the repository under `UnityProject`. This Unreal project is added separately and does not delete or overwrite it.
