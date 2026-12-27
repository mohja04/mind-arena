# Speakeasy scene setup

Create `Scene_SpeakeasyMain` and organize it as follows:

```text
Scene_SpeakeasyMain
├── SYSTEMS
│   ├── NetworkRunner
│   ├── MafiaGameStateMachine
│   ├── MafiaSceneDirector
│   ├── MafiaNightPhaseController
│   ├── MafiaTableHUDManager
│   └── MafiaCommsController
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
Use a 1930s underground speakeasy: dark mahogany, circular oak table, brass details, Persian rug, rainy stained-glass windows, warm amber practical lights and restrained cold-blue moonlight. Keep UI legible and high contrast; do not let post-processing obscure vote or timer information.

## Seat indexing
All seat-indexed arrays must use the same clockwise order from 0 through 15. Validate list lengths and null entries in editor before starting a match.

## Pointer interaction
For world-space colliders, add a Physics Raycaster to the active camera and an EventSystem with an input module compatible with the project's Input System setting. Test mouse and touch separately.

## Required prefabs
- PF_MobsterAvatar
- PF_TableVoteButton
- PF_VoteTallyBadge
- PF_NoirTypewriterBubble
- PF_NightSeatMarker

Do not mark the scene production-ready until every prefab reference is assigned and a 6–16 player multiplayer test has passed.
