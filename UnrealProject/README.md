# THE SYNDICATE — Unreal Engine 5.6 foundation

A realistic online bilingual (English/Arabic) Mafia game targeting Android and iOS.

## Project status

This is an early C++ gameplay foundation, not a finished or packaged game. The project descriptor is configured for Unreal Engine 5.6. Open `TheSyndicate.uproject` in the Epic Games Launcher-installed 5.6 editor and generate IDE project files.

## Implemented in this branch

- Unreal C++ game and editor targets.
- Match size validation: 7–16 connected players.
- Baseline roles: Citizen, Mafia, Godfather, Detective, Doctor.
- Server-side role assignment with a basic Fisher–Yates shuffle.
- Role replication restricted to the owning client; alive state and seat index are public.
- Replicated match phase, round number, current speaker, speaking countdown, and vote count.
- Server-controlled 60-second speaking timer.
- Server RPC voting through the authenticated PlayerController.
- Vote tally and tie handling (a tie causes no elimination).
- Basic Mafia parity / elimination win check.
- Blueprint events for speaking timer and voting resolution presentation.

## Gameplay assumptions requiring design confirmation

The five baseline role names are the roles known from the earlier project discussion. The complete canonical global-role catalogue and exact abilities were not available in the project context. Do not treat this list or the current assignment ratios as the final global rules. The current starter distribution is a placeholder: one Godfather, additional Mafia based on player count, one Detective, one Doctor, then Citizens.

The current shuffle uses Unreal's general-purpose pseudo-random function. Before production, replace it with a vetted server-side cryptographically secure random source and add reproducible server-side audit logging that never reveals hidden roles to clients.

## Architecture direction

- Dedicated authoritative server owns role assignment, night actions, vote validation, elimination, and win checks.
- Clients own presentation: 3D characters, emotions, camera, HUD, language selection, and local audio controls.
- Keep player identity separate from seat index.
- Never replicate hidden role information to other clients.
- Use UMG and localized FText; Arabic screens require right-to-left layout and text QA.
- Android and iOS are first-class targets with scalable quality tiers and mobile-safe lighting/materials.
- Online session discovery, account identity, matchmaking, and voice transport still need a provider and integration.
- iOS packaging/signing requires macOS with the appropriate Apple toolchain; Android requires configured SDK/NDK/JDK.

## Important remaining work

1. Compile and validate in the user's installed Unreal 5.6 environment.
2. Add player lifecycle, lobby ready state, seat allocation, reconnect and disconnect handling.
3. Replace placeholder role catalogue/distribution with the exact global roles and abilities.
4. Add secure night-action submission and resolution, doctor protection, detective investigation, Mafia/Godfather actions, and complete win rules.
5. Add vote eligibility, abstention, majority/plurality policy, timeout, and disconnect handling.
6. Integrate online sessions, account backend, and voice service.
7. Build the cinematic login, 3D room, 7–16 dynamic seats, character rigs, emotion animation, and bilingual responsive UI.
8. Add automated gameplay/network tests, Android packaging, and iOS packaging/signing tests.

## Previous prototype

The previous Unity prototype remains under `UnityProject`. This Unreal project is separate and does not delete or overwrite it.
