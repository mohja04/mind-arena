# The Syndicate — Product Redesign V1

Status: approved direction for implementation planning
Working branch: `unity-mafia-noir-modernization`
Engine: Unity 2022.3 LTS (keep the existing project and Fusion foundations)

## Approved visual direction
- Identity: Noir Luxury — charcoal black, oxblood/burgundy, aged gold, restrained ivory.
- Presentation: 2D/2.5D operations dashboard; no central 3D table or mandatory 3D room.
- Player overview: a 16-slot investigation/network dashboard. Each slot is a dossier card with avatar/icon, public status, connection state and permitted public information.
- Mood: premium intelligence network / classified case files, not a literal evidence-board cliché. Use clean hierarchy, typography, subtle motion, and readable contrast.

## Player capacity
- Minimum players to start a match: 8.
- Maximum room capacity: 16 connected participants.
- Lobby must support a variable player count from 8 through 16. Show all 16 slots consistently; unused slots remain visibly available.
- Match start is disabled until at least 8 eligible players are present and ready. The host cannot bypass server-side validation.
- Role composition must scale with the actual match size (8–16), using server-owned match configuration and tested role-balance presets. Do not hard-code a 12-player-only role list. Keep role counts configurable and validate that every player receives exactly one valid role.
- Enforce minimum/maximum and readiness on Fusion State Authority/server admission, not only by hiding or disabling UI buttons.
- No paid-player threshold or payment gate is part of this approved design. Do not implement purchases, entitlements, or payment SDKs as part of this scope.

## Core screen map
1. Operations Home: Play, Create Room, Join Room, Profile, Settings. Store/monetization is out of scope unless requested later.
2. Lobby / Player Network: 16 dossier slots, live occupied/empty/ready/connection states, room code, host controls, player count (for example 10/16), and a clear 8-player minimum indicator.
3. Private Role Dossier: owner-only role reveal and private team information.
4. Night Operations: role-specific action console. Never expose private role/action data to unauthorized clients.
5. Day Briefing: public event summary, debate/voice controls, accusation selection.
6. Secret Ballot: private vote submission; reveal aggregate result only after voting closes.
7. Case Closed: win/loss summary, match stats, return-to-lobby controls.

## Gameplay flow
Lobby (8–16 players) -> readiness validation -> role assignment for the actual player count -> private role reveal -> night actions -> public day briefing -> debate -> secret vote -> elimination/result -> win check -> next round or match result.
All authoritative game state, role assignment, night actions, votes, timers, player-count validation and win checks remain on Fusion State Authority. UI is a presentation layer and sends validated requests only.

## Unity implementation architecture
- Core: pure game rules, phases, role definitions, scalable match configuration, win conditions.
- Networking: Fusion runner/session/lobby, player identity, State Authority RPC/request validation, replicated public state and owner-only private messages.
- Gameplay: role actions, night resolution, debate/speaker order, secret voting, elimination and results.
- UI: screen router, operations home, 16-slot lobby dashboard, dossier cards, night console, debate, ballot, results.
- Audio: voice policy, public/team channels, mute and speaking indicators. Indicators must reflect actual Agora publish permissions, not just UI state.
- Services: profile and progression only if separately approved.
- Art: UI tokens, icons, avatars/portraits, textures, motion and sound.

## Visual/technical implementation rules
- Build the first pass in Unity UI (Canvas, TMP, Image, Button, Layout Groups) with reusable prefabs and a shared theme/token asset.
- Use 2D portraits or stylized avatar illustrations initially. Keep a 3D avatar option only as a later optional presentation layer.
- Keep UI responsive for 16:9 desktop first; design safe scaling for 16:10 and common 16:9 resolutions.
- Use lightweight transitions (CanvasGroup fades, anchored-position motion, restrained blur/overlay). Avoid full-screen expensive effects by default.
- Separate screen presentation from game rules and network state. No game rules inside UI button handlers.
- Preserve the existing Fusion foundation and inspect/port existing logic rather than replacing it blindly.
- Keep the current Unity version and package manifest unchanged during the first redesign pass.

## Delivery sequence
1. Inventory existing scenes, scripts, prefabs, Fusion authority and role flow; record what can be reused.
2. Create theme tokens, screen router and Operations Home.
3. Build the variable 8–16 player Lobby / Player Network dashboard and enforce server-side min/max capacity and readiness.
4. Wire the dashboard to existing Fusion public player state.
5. Implement and balance role presets for every supported player count (8 through 16).
6. Build owner-only role dossier, Night Operations, Day Briefing and Secret Ballot.
7. Integrate voice only after the actual Agora SDK/backend permissions are available.
8. Run Unity compilation, EditMode tests and multi-client tests at 8, 12 and 16 clients before declaring milestones complete.

## Acceptance criteria for the first visual milestone
- A polished Operations Home opens in Play Mode.
- Create/Join navigation works in local UI preview without pretending to be online.
- Lobby presents exactly 16 capacity slots and handles empty/occupied/ready/disconnected states.
- Match cannot start below 8 eligible ready players or above 16 connected participants.
- Player count and minimum requirement are clearly visible.
- Layout remains legible at 1920x1080 and 1600x900.
- Existing source scene and Fusion gameplay foundations remain recoverable.
- No claims of successful Unity compilation or networking until tested in the Unity Editor with the required SDKs.
