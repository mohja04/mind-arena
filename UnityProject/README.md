# Unity project — The Syndicate: Mafia Noir

This folder remains pinned to Unity 2022.3 LTS for now. This modernization branch prepares gameplay code for the later Unity 6.5 migration without changing the editor version or forcing a package upgrade before Unity 6.5 is installed. Open the `UnityProject` folder in Unity Hub.

## First scene build
1. Open with Unity 2022.3.62f1 or a compatible 2022.3 LTS patch.
2. Let Package Manager resolve URP, TextMeshPro and UGUI.
3. In Unity choose **Syndicate Mafia → Build Speakeasy Scene**.
4. Open `Assets/_SyndicateMafia/Scenes/Scene_SpeakeasyMain.unity` and press Play.
5. The builder creates and activates a URP 14 pipeline asset, cinematic global volume profile, persistent materials, speakeasy shell, open entrance passage, two window apertures, circular oak table, dossier/whiskey/ashtray props, chandelier, lighting, first-person seated camera, and 16 seats with mobster mannequins, nameplates, mic lamps and selection rings.
6. Without Photon Fusion, the HUD is marked **LOCAL SCENE PREVIEW • NETWORK NOT CONNECTED**. It demonstrates a local role reveal, phase progression, 60-second speaking turns and clickable seat selection only.
7. With Fusion installed and `PHOTON_FUSION` defined, the builder also creates network authority/player prefabs, assigns them to the Fusion host/client connection bootstrap, and uses a Fusion-backed HUD.
8. Run **Syndicate Mafia → Run Core Rules Smoke Tests** to check role counts, night actions, Doctor protection, Detective scan limits, voting, turn order and exact 60-second settings.

## Photon Fusion setup
- Install Photon Fusion 2 from Photon.
- Add scripting define `PHOTON_FUSION` in Player Settings.
- Configure the Fusion App ID in the local project; do not commit app secrets.
- Re-run **Build Speakeasy Scene** to create `PF_MafiaGameAuthority` and `PF_MafiaNetworkPlayer` and assign them to the bootstrap.
- Open the Fusion `NetworkProjectConfig` asset and use **Rebuild Object Table** so the generated network prefabs are registered.
- Press Play, enter the same room name on each client, create the room on one instance, and join it from the others.
- The initial topology is Host/Client for controlled playtests. The host owns State Authority and can see all server-side roles. Public release should use a trusted dedicated server, authenticated account identity, reconnect policy and anti-cheat review.
- The host can start the match once at least six players have joined. Late/over-capacity joins are rejected by the host bootstrap.

## Included game foundations
- Core role/phase/settings models and server-side role deck shuffled with a cryptographically secure random source. A seeded overload is retained only for deterministic tests.
- State Authority owns secret roles, night actions, individual ballots, vote totals and win checks.
- Private role/investigation delivery to the owning Input Authority.
- Public aggregate vote tally only; individual ballots are not replicated.
- Seat-ordered individual turns, fixed at exactly 60 seconds, followed by group debate and voting.
- Host/client Fusion session bootstrap, player spawn/leave handling, player-object association, lobby start control and role-specific night/voting HUD.
- Local visual preview HUD, clickable seats, nameplates, microphone-policy lamps and eliminated-player hood appearance.
- Editor scene builder and executable core-rules smoke-test menu.

## Voice integration — not yet complete
- The green/red avatar lamps indicate the intended speaking policy only; they do not prove that a microphone is actually transmitting.
- Agora token backend, private Syndicate channel, audio device setup, spatial audio and server-enforced publish/revoke permissions are still required.
- Client-side mute is not a security boundary. Use a trusted service to issue short-lived publish permissions from authenticated identity and authoritative phase/speaker state.
- Never place the Agora App Certificate in Unity or source control.

## Remaining production gates
- Full art-quality character models, animated Tarot role cards, polished Canvas UI, effects, smoke/rain ambience and optimized lighting.
- Agora voice integration and server-side permission enforcement.
- Dedicated server topology, production identity/authentication, reconnect and host-failure handling.
- Automated multiplayer tests with 6, 8, 12 and 16 clients, including malicious RPC and disconnect scenarios.
- Compile against the exact installed Fusion/Agora SDK versions and build/test on target devices.

## Modernization branch and Unity 6.5 preparation
- Working branch: `unity-mafia-noir-modernization`; source branch `unity-mafia-noir` and `main` are left unchanged.
- Production role assignment now uses a cryptographically secure Fisher–Yates shuffle with rejection sampling; deterministic seeded shuffling remains available only for tests.
- Seat discovery uses Unity's unsorted `FindObjectsByType` API on newer Unity versions, with a conditional fallback for the current 2022.3 editor.
- The project version and URP package are intentionally unchanged until Unity 6.5 is installed. Do not change only `ProjectVersion.txt`: Unity 6.5 needs its matching URP package and a full package/API migration.
- Migration sequence: make a backup, open and validate on Unity 6.0 first, then follow each official upgrade guide in order through 6.1, 6.2, 6.3, 6.4 and 6.5; resolve package and compiler issues at every step. Re-check Photon Fusion 2 support against the exact SDK release before enabling networking.
- Next engineering gates: isolate Core/Server/Client/Editor assemblies with explicit assembly definitions, add automated EditMode and multiplayer integration tests, add authenticated session admission and reconnect policy, then integrate Agora permissions through a trusted backend.

## Verification boundary
The Unity Editor scene and network prefabs are generated by the Editor menu command; those generated assets are not committed until that command is run in Unity. The core-rules smoke tests are supplied but have not been executed here. No Unity Editor compile, Photon session, Agora call or production build has been run in this environment. The browser game on `main` and Render remains untouched.

## Presentation polish added
- `MafiaAvatarIdleMotion` adds subtle breathing, seated bob and restrained idle sway to avatar visuals. It does not modify network state.
- `MafiaRoleCardReveal` provides a reusable animated private-role card reveal component with configurable front/back faces and role text.
- After opening `Scene_SpeakeasyMain`, use **Syndicate Mafia → Apply Presentation Polish**, then save the scene. This adds the idle motion component to each generated `MobsterAvatar` exactly once.
- To use the role-card component, add it to the role-card UI root and assign its card RectTransform, CanvasGroup, back/face objects and Unity UI Text fields in the Inspector. Call `Reveal(title, description)` only on the owning player's client; call `Hide()` when the private reveal should close.
- These are presentation components, not a replacement for the authenticated Fusion role-delivery path. Do not reveal a player's role on other clients.
