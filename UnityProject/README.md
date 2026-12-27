# The Syndicate: Mafia Noir — Unity migration

This folder is the **Unity migration target**. The existing React/FastAPI application is intentionally preserved on `main`; this work lives on the `unity-mafia-noir` branch so the currently deployed web app is not broken during migration.

## Target
- Unity 2022.3 LTS (URP)
- Photon Fusion 2: authoritative match state, RPC validation and replicated timers
- Agora RTC: voice transport; the server must issue short-lived, role-scoped tokens
- 6–16 seats; server-owned roles and actions

## Important integration boundary
Photon Fusion and Agora are commercial SDKs. They are not bundled in this repository and require packages from their official distribution channels plus project-specific App IDs, keys and server-side token generation. Do not put Agora App Certificates, Photon secrets or server credentials in a Unity client.

## Current migration status
This is the new Unity project foundation, not yet a playable production build. The existing browser game remains available at https://mind-arena-frontend.onrender.com/ while the Unity implementation is built and tested separately.

## Setup
1. Install Unity 2022.3 LTS with the Universal Render Pipeline module.
2. Create/open a Unity project in this folder (Unity Hub: Add > select this folder).
3. Install Photon Fusion 2 using the official Photon instructions and import the Agora Unity SDK using Agora's official distribution.
4. Configure Fusion App ID in the local Unity editor only. Configure Agora token issuance on a trusted backend; never ship the App Certificate.
5. Create the scene and prefabs using `Assets/_SyndicateMafia/Docs/SCENE_SETUP.md`.
6. Run the offline core tests before connecting multiplayer services.

## Security rules
- Never replicate secret roles in a public Networked property.
- Validate every night action, vote and chat submission on State Authority.
- A client-side mute is UX only. Actual voice authorization requires trusted token/channel policy and server-side enforcement; Agora client mute calls alone are not anti-cheat.
- Do not expose the mafia channel name or join credentials to non-mafia clients.
- The detective receives only the investigation result, not the target's role.

## Migration sequence
1. Core game types, phase model and rules.
2. Authoritative Fusion state machine and private role delivery.
3. Agora token service and role/turn voice policy.
4. Night actions, voting, chat validation.
5. Speakeasy scene, seat markers, avatars, HUD and role-card visuals.
6. Multi-device tests (6, 8, 12 and 16 players), disconnect/reconnect and hostile-client tests.


## Night-phase implementation status
The Unity migration now includes a transport-independent authoritative night-rules service and a world-space seat marker component. These are foundations for the Fusion adapter, not substitutes for it. The service must run on State Authority/dedicated server; never instantiate it as the source of truth on an ordinary client.

### Security contract
- Secret roles remain in server memory only.
- Broadcast public seat state only (seat, display name, alive/dead).
- Send the Detective's alignment result only to that Detective via a targeted server RPC.
- Agora credentials/tokens must be minted by a trusted backend and scoped to the intended channel/UID.
- A client-side mute is only a UX safeguard. Enforce publish permissions with server-issued Agora tokens and server-side channel policy.

### Next integration gates
1. Wire `NightPhaseRules` behind Fusion State Authority RPC handlers.
2. Add targeted role reveal and Detective-result RPCs.
3. Add an Agora token endpoint and private Syndicate channel authorization.
4. Add automated tests for invalid actor, dead target, self-investigation, ally targeting, ties and Doctor protection.
5. Build and test a real Unity scene with 6–16 clients.


## Photon Fusion night adapter
The optional Fusion adapter sources are guarded by `#if PHOTON_FUSION` so the core rules can be inspected/tested without importing the SDK. After installing Fusion 2, add the `PHOTON_FUSION` scripting define for the relevant Unity build target.

- Add `MafiaFusionAuthority` to a scene `NetworkObject` with State Authority.
- Add `MafiaPlayerNetworkObject` to each player's spawned `NetworkObject`; ensure each has the correct Input Authority.
- On the trusted join/role-assignment path, call `ServerRegisterPlayer` on State Authority and send each role only through that player's object.
- Call `ServerSetSettings` with validated host settings, then `ServerStartNight`.
- Bind the local player's `MafiaNightPhaseController.ActionRequested` to `RPC_SubmitNightAction`.
- Bind `MafiaPlayerNetworkObject.InvestigationResultReceived` and `MafiaTeamSelectionReceived` to local-only HUD updates.

The adapter intentionally does not broadcast night actor/action/target to all clients. Mafia teammate target updates are sent only to Syndicate player objects; Detective results and role reveals are targeted to the relevant player's Input Authority.

### Integration caveats
This is an initial Fusion adapter, not a certified production server. The project still needs a real authenticated player-to-seat mapping, disconnect cleanup, match start/role-deck validation, phase transition handling, authoritative voting/chat, host migration policy, and automated multiplayer tests. Do not expose `ServerRegisterPlayer`, `ServerSetSettings`, or other server methods through client-callable UI. The adapter has not been compiled against your installed Fusion package version in this environment.
