# Speakeasy scene setup

Create `Scene_SpeakeasyMain` with the following hierarchy. The network authority object must have State Authority; each player object must be spawned with its authenticated Input Authority.

```text
Scene_SpeakeasyMain
├── SYSTEMS
│   ├── NetworkRunner
│   ├── GameAuthority (NetworkObject + MafiaFusionAuthority)
│   ├── MafiaSceneDirector
│   ├── MafiaNightPhaseController
│   ├── MafiaTableHUDManager
│   └── MafiaCommsController (Agora adapter - pending)
├── CAMERAS_AND_LIGHTING
│   ├── Main Camera (PhysicsRaycaster)
│   ├── CamAnchor_WideTable
│   ├── CamAnchor_NightCeiling
│   ├── SeatFPV_Anchors (Seat_00 ... Seat_15)
│   └── GlobalVolume_URP
├── ENVIRONMENT
│   ├── SpeakeasyRoom_Static
│   └── CircularOakTable
├── SEATS_CONTAINER
│   └── Seat_00 ... Seat_15
│       ├── MobsterAvatar
│       ├── PlayerNetworkObject (NetworkObject + MafiaPlayerNetworkObject)
│       ├── TableVoteButton
│       ├── NightSeatMarker
│       ├── VoteTallyBadge
│       └── NoirTypewriterBubble
└── UI_CANVAS_SCREEN
    ├── Panel_LobbyHostSetup
    ├── Panel_TableHUD
    ├── Panel_PriorityTypewriterBar
    ├── Panel_NightOverlay
    └── Panel_RoleCardViewer
```

## Visual direction
Use a 1930s underground speakeasy: dark mahogany, circular oak table, brass details, Persian rug, rainy stained-glass windows, warm amber practical lights and restrained cold-blue moonlight. Keep UI legible and high contrast; post-processing must not obscure votes or timers.

## Server setup and player registration
- Install Fusion 2, add `PHOTON_FUSION`, then rebuild this scene from **Syndicate Mafia → Build Speakeasy Scene**. The builder creates `PF_MafiaGameAuthority`, `PF_MafiaNetworkPlayer` and the Host/Client bootstrap.
- In Fusion's `NetworkProjectConfig`, run **Rebuild Object Table** so the generated network prefabs are registered.
- Use the scene's **CREATE ROOM** panel on one instance and **JOIN ROOM** on the others, with the same room name.
- The bootstrap creates the `NetworkRunner`, `NetworkSceneManagerDefault`, spawns one `GameAuthority` under State Authority, and spawns each player prefab with its matching Fusion `PlayerRef` as Input Authority.
- Assign stable server-side player IDs and unique clockwise seat indexes 0–15.
- Call `ServerRegisterPlayer(playerRef, playerId, seatIndex, playerNetworkObject)` only from trusted server-side join code.
- Call `ServerSetSettings(validatedSettings)`, then `ServerStartMatch()` after the room is ready. The server creates the role deck; clients must never choose or submit their own role.
- The server sends private role data to each player's own Input Authority and runs the five-second reveal phase. The Fusion HUD shows a local animated role card.

## Client UI bindings
- Shared HUD reads phase, timer, active speaker, public seat state, alive/dead state, game winner and aggregate vote totals.
- Role card reads only the local player's `HasPrivateRole` and `PrivateRole`.
- Night action buttons call `RPC_SubmitNightAction(targetPlayerId, actionValue)`.
- Vote buttons call `RPC_CastVote(targetPlayerId)`; `-2` represents skip.
- Subscribe to private Detective and Syndicate events on the local player's network object.
- Never show individual ballot ownership or another player's role.

## Seat indexing
All seat-indexed arrays must use the same clockwise order from 0 through 15. Validate list lengths and null entries in editor before starting a match.

## Pointer interaction
For world-space colliders, add a Physics Raycaster to the active camera and an EventSystem with an input module compatible with the project's Input System setting. Test mouse and touch separately.

## Required prefabs
- PF_MobsterAvatar
- PF_PlayerNetworkObject
- PF_TableVoteButton
- PF_VoteTallyBadge
- PF_NoirTypewriterBubble
- PF_NightSeatMarker

## Audio enforcement — pending
The authority exposes a voice-policy decision helper only. It is not an Agora integration. A trusted backend must issue/revoke Agora publish permissions based on authenticated player identity and authoritative phase/speaker state. The client must not decide its own role, channel, or microphone permission. Never include the Agora App Certificate in a Unity build.

## Release gate
Do not mark the scene production-ready until all references are assigned, the project compiles with the installed Fusion version, Agora permissions are enforced server-side, and 6/8/12/16-player multiplayer tests have passed.
