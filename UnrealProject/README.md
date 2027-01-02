# THE SYNDICATE — Unreal Engine 5.6 foundation

A realistic online bilingual (English/Arabic) Mafia game targeting Android and iOS.

## Implemented in this branch

- Unreal 5.6 project descriptor and C++ game/editor targets.
- Match size validation: 7–16 players.
- Baseline role enum: Citizen, Mafia, Godfather, Detective, Doctor.
- Server-side role assignment; hidden role replication is owner-only.
- Replicated match phase, round number, player count, seat index, speaking timer and vote count.
- Lobby seat allocation with a 16-player cap.
- Server-controlled 60-second speaking timer.
- Authenticated PlayerController server RPCs for voting and night actions.
- Vote validation, vote tally and tie handling.
- Night action collection for Mafia/Godfather, Doctor and Detective.
- Mafia plurality target selection, Doctor protection and private Detective result callback.
- Basic day/night phase transitions and Mafia parity win check.
- Blueprintable room-layout actor that generates 7–16 circular seat anchors and points them toward the table center.

## Current gameplay assumptions / limitations

The five role names above are the roles known from the earlier project discussion. The complete canonical global-role catalogue and exact abilities were not available. The current role distribution is a placeholder: one Godfather, additional Mafia based on player count, one Detective, one Doctor, then Citizens. Confirm the canonical distribution and all additional global roles before production.

Night actions currently resolve when the server/Blueprint calls `ResolveNight`; no automatic night timer or action deadline is implemented yet. Day discussion and voting transitions are exposed as server GameMode functions and still need a complete round orchestrator. The speaking timer currently reports time but does not yet advance the speaker or integrate a voice provider. Voting tie policy is currently no elimination.

The current shuffle uses Unreal's general-purpose pseudo-random function. Replace it with a vetted server-side cryptographically secure random source before production.

## Architecture

- Dedicated authoritative server owns role assignment, night actions, vote validation, elimination and win checks.
- Clients own presentation: 3D characters, emotions, camera, HUD, language selection and local audio controls.
- Hidden role information is not replicated to other clients.
- UMG and localized FText are the intended UI foundation; Arabic needs right-to-left layout and text QA.
- Android and iOS require scalable quality tiers and mobile-safe lighting/materials.
- Online session discovery, account identity, matchmaking and voice transport still need a provider and integration.
- iOS packaging/signing requires macOS and Apple's toolchain; Android requires configured SDK/NDK/JDK.

## Next implementation gates

1. Compile and test this milestone in Unreal Engine 5.6.
2. Add a full server-driven round orchestrator and action/voting deadlines.
3. Confirm and implement the complete canonical global-role catalogue and exact rules.
4. Add lobby ready state, reconnect/disconnect handling and seat-to-player presentation mapping.
5. Integrate online sessions, account backend and voice chat.
6. Build the cinematic login, room meshes, chairs, character rigs, facial/body emotion animation and bilingual responsive UI.
7. Add automated gameplay/network tests, Android packaging and iOS packaging/signing tests.

## Previous prototype

The previous Unity prototype remains under `UnityProject`. This Unreal project is separate and does not overwrite it.
