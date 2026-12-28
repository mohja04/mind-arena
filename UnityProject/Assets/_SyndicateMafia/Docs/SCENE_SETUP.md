# Speakeasy scene setup and integration contract

## Generated hierarchy

Run **Syndicate Mafia → Build Speakeasy Scene**. The Editor builder creates and saves `Scene_SpeakeasyMain` with this hierarchy:

```text
THE_SYNDICATE_SPEAKEASY
├── SYSTEMS
│   ├── MafiaSceneDirector
│   ├── MafiaNoirHUD (local preview) OR MafiaFusionHUD (Fusion build)
│   ├── MafiaFusionRunnerBootstrap (Fusion build only)
│   └── EventSystem
├── CAMERAS_AND_LIGHTING
│   ├── Main Camera (AudioListener + PhysicsRaycaster + URP camera data)
│   ├── CamAnchor_WideTable
│   ├── CamAnchor_NightCeiling
│   ├── SeatFPV_Anchors
│   │   └── Seat_00_FPV ... Seat_15_FPV
│   └── GlobalVolume_URP
├── ENVIRONMENT
│   ├── SpeakeasyRoom_Static
│   └── CircularOakTable
└── SEATS_CONTAINER
    └── Seat_00 ... Seat_15
        ├── MobsterAvatar
        │   ├── Mobster_Body
        │   ├── Mobster_Head
        │   ├── Fedora
        │   ├── Microphone_Indicator
        │   └── Player_Nameplate
        └── Selection_Ring
```

The root also owns the procedural room-tone and practical-light atmosphere component. The generated scene includes 16 unique seat indexes, a camera raycaster, and an EventSystem for pointer interaction.

## Local preview
- Open `Assets/_SyndicateMafia/Scenes/Scene_SpeakeasyMain.unity` and press Play.
- The local preview HUD demonstrates role reveal, phase changes, seat selection, and 60-second speaking turns.
- The Fusion HUD moves the camera between the wide table, night ceiling, local role seat, and active speaker seat using the generated anchors.
- Local preview does not connect players, enforce secret roles between clients, submit real votes, or transmit voice.

## Optional Photon Fusion 2 host/client playtest
1. Install a Fusion 2 SDK version supported by Unity 2022.3 from Photon. It is intentionally not embedded in the repository.
2. Add `PHOTON_FUSION` under Player Settings → Other Settings → Scripting Define Symbols.
3. Let Unity compile, then run **Syndicate Mafia → Build Speakeasy Scene** again. This generates `PF_MafiaGameAuthority` and `PF_MafiaNetworkPlayer` prefabs and the Fusion bootstrap.
4. Open Fusion's `NetworkProjectConfig` and use **Rebuild Object Table**.
5. Configure the Fusion App ID locally using Photon’s supported project configuration. Do not commit credentials.
6. Build/run two or more editor/player instances. One player creates a room; the others join using the same room name. At least six players are required before the host can start.
7. Run **Syndicate Mafia → Validate Project Readiness** and **Syndicate Mafia → Run Core Rules Smoke Tests**.

### Authority and privacy
- Fusion State Authority owns role assignment, night actions, individual ballots, vote totals, elimination and phase transitions.
- Player network objects are spawned with the connecting Fusion PlayerRef as Input Authority.
- Private role and Detective result messages are targeted to the owning Input Authority.
- Public vote tallies are aggregate counts. Individual ballots and the server's complete role roster are not replicated.
- The host/client mode is for controlled playtests, not a hardened public release. It currently has no production account authentication, dedicated server, reconnect policy, or host migration.

## Voice integration — not yet implemented
The microphone indicator is a presentation hint only. There is no Agora SDK adapter, token backend, audio device pipeline, private Syndicate channel, spatial audio, or enforced publish/revoke permission service in this repository. Production voice requires authenticated player identity and short-lived permissions issued by a trusted backend using authoritative phase/speaker state. Never put the Agora App Certificate in Unity or source control.

## Editor validation
Use **Syndicate Mafia → Validate Project Readiness** to check the generated scene, seat indexes, camera, HUD, URP manifest dependency and optional Fusion prefabs. This is a static Editor check, not a successful compile, network session, or release-build test.

## Release gates
Do not mark the game production-ready until:
- The exact Fusion SDK version compiles and the Fusion object table is rebuilt.
- Host/client sessions pass tests with 6, 8, 12 and 16 clients.
- Disconnects, reconnects, host failure, malicious RPCs, ties and role privacy are tested.
- Agora voice permissions are enforced by a trusted backend.
- Final character art, UI, animation, accessibility, performance and target-device builds are reviewed.
