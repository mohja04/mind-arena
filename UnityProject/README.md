# Unity project — The Syndicate: Mafia Noir

This folder remains pinned to Unity 2022.3 LTS for now. This modernization branch prepares gameplay code for the later Unity 6.5 migration without changing the editor version or forcing a package upgrade before Unity 6.5 is installed. Open the `UnityProject` folder in Unity Hub.

## First scene build
1. Open with Unity 2022.3.62f1 or a compatible 2022.3 LTS patch.
2. Let Package Manager resolve the built-in Audio module, URP, TextMeshPro and UGUI.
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

## Current complete-download package
This branch now includes the generated-scene hierarchy, 16 named seats and avatar roots, camera anchors with phase-driven cinematic camera transitions, pointer interaction support, subtle avatar idle motion, procedural room-tone ambience, practical-light flicker, private role-card animation component, and an Editor readiness validator.

### Rebuild once after downloading
1. Download this branch ZIP and extract it.
2. In Unity Hub, open the `UnityProject` folder using Unity `2022.3.62f1` (or another compatible `2022.3 LTS` patch).
3. Wait for Package Manager and script compilation to finish.
4. Run **Syndicate Mafia → Build Speakeasy Scene**. This creates the organized scene and saves it to `Assets/_SyndicateMafia/Scenes/Scene_SpeakeasyMain.unity`.
5. Open that scene and run **Syndicate Mafia → Validate Project Readiness**.
6. Run **Syndicate Mafia → Run Core Rules Smoke Tests**.
7. Press Play for the local visual preview.

### What works in this package
- 16-seat 1930s speakeasy scene, named hierarchy, table props, room lighting, URP volume and first-person camera.
- Local scene preview HUD with role reveal preview, phase progression, 60-second speaking-turn demonstration and seat selection. Preview actions are not online multiplayer actions.
- Core rules for role distribution, night action validation, Doctor protection, Detective scan limits, public vote tallies, skip/tie resolution and seat-ordered speaking turns.
- Optional Fusion 2 host/client code: State Authority owns roles and phase transitions; player objects are spawned with the connecting Fusion PlayerRef as Input Authority; role and investigation messages are targeted to the owning player.
- Presentation effects: avatar idle motion, generated ambient room tone, restrained practical-light flicker and a reusable role-card flip component.

### External integration gates — not bundled or represented as finished
- **Photon Fusion 2:** not included in the Unity package manifest. Install the compatible Fusion 2 SDK from Photon, add the `PHOTON_FUSION` scripting define, rebuild the scene, and rebuild Fusion's Network Object Table. The optional networking code must then be compiled and tested against the exact SDK version installed.
- **Agora voice:** no Agora SDK, token server, authenticated account service, or server-enforced publish/revoke integration is included. Microphone lamps are visual policy indicators only; they do not transmit audio.
- **Production multiplayer:** the current Fusion bootstrap is a host/client playtest foundation. Public release still needs authenticated admission, trusted dedicated State Authority, reconnect/host-failure handling, anti-cheat review, and 6/8/12/16-client network testing.
- **Art and release QA:** the generated mobster figures are procedural placeholders, not final character models. No Unity build or runtime test has been executed by this repository automation.

Never commit Photon or Agora credentials, app certificates, access tokens, or private backend keys to this repository.


## Repair a missing/corrupt URP Shader Graph package
If Unity reports a missing file under `Library/PackageCache` (for example a URP `.shadergraph` file), close Unity completely and run `Repair-Unity-Packages.bat` from this folder. The script removes only the generated `Library/PackageCache` folder and `Packages/packages-lock.json`, while preserving `Assets`, `ProjectSettings`, `Packages/manifest.json`, and all game source files. Reopen this project with Unity 2022.3.62f1 and allow Package Manager to resolve packages again. Do not run the script while Unity is open.


## AAA Noir presentation pass (Master Prompt)
- New menu entry: **Syndicate Mafia → Build AAA Noir Speakeasy Scene**. It runs the existing scene builder, then installs the avatar/nameplate and cinematic camera presentation components.
- **Install Noir Presentation Controllers** can be run on an already-built scene without rebuilding its geometry.
- `NoirVisualController` uses renderer property blocks for per-renderer accents and procedural breathing/head movement; it does not instantiate materials.
- `NoirNameplateUI` billboards the existing procedural TextMesh nameplates, highlights the active speaker, and supports eliminated-state dimming.
- `CinematicCameraDirector` provides smooth overview/night/seat focus shots with restrained Perlin handheld motion. `MafiaSceneDirector` now routes game phase changes to it when installed.
- The existing builder still owns geometry, URP volume and lighting. This pass does not yet claim the full art direction brief is complete: articulated finger animation, cigar smoke/props per seat, TMP framed nameplate panels, volumetric lighting, audio foley/jazz layers and runtime speaking/accused/eliminated event wiring remain follow-up tasks.
- Verification: source was committed to the modernization branch, but Unity 2022.3.62f1 compilation, scene rendering and Play Mode behavior must still be checked in the Editor. No zero-warning/zero-error claim is made until those tests pass.

- The scene builder's lighting pass now uses a warm 52° hero-table spot with 25° inner cone and soft very-high-resolution shadows, restrained 1.8-intensity / 3.5 m wall accents, deep flat blue-black ambient fill, ACES tonemapping, and the requested noir bloom/vignette/color-grade/film-grain starting values.

## Master Prompt visual implementation — added in this branch
Use **Syndicate Mafia → Build Complete Noir Scene (Master Prompt)** for a fresh generated scene, or **Syndicate Mafia → Apply Master Prompt Art Pass to Open Scene** to upgrade the current generated scene without rebuilding its room layout.

The pass now includes:
- Reusable sculpted torso, anatomical head, pinched fedora crown/brim, turned oak pedestal, crystal whiskey tumblers/decanter and torus chandelier-ring meshes. Generated meshes are persisted under `Assets/_SyndicateMafia/Materials/Generated` and reused across all 16 seats.
- 1024×1024 tiled albedo and generated tangent-space normal maps for mahogany, dark walnut, pinstripe wool, tufted oxblood leather, casino felt and pressed-tin relief. Texture assets are generated once in the Editor and reused.
- Dress-shirt collar, silk tie, lapels, sleeves and cuffs on each mobster; Art-Deco brass/obsidian nameplate frames with speaker, accusation and eliminated visual states.
- Casino-felt table inlay, detailed chandelier rings, pressed-tin ceiling coffers, balanced warm/cool light adjustments, cigar-smoke particles above ashtrays and floating dust motes.
- The scene pass is repeatable: existing accessory objects and texture/mesh assets are reused rather than duplicated.

**Important verification boundary:** these are committed Unity Editor scripts and procedural asset-generation steps. They have not been executed in your local Unity Editor in this environment. Open with Unity 2022.3.62f1, let scripts compile, run the new menu once, inspect the Console, then press Play. Photon Fusion and Agora remain separate integration gates described above; the local scene preview is not online multiplayer or voice transmission.

## Realism and gameplay polish pass — latest update
The latest branch also includes a second refinement pass:
- All sixteen seats now render their own avatar in the shared cinematic overview. The previous scene-builder exception that hid seat 00 has been removed; this matters because the camera opens on the wide-table anchor rather than a per-player first-person camera.
- Player silhouettes now receive seat-specific suit and skin material variants, varied tie/fedora accents, facial details, selected moustaches/glasses, shirt buttons, pocket squares and occasional cigars. Re-running the art pass reuses named objects/material assets.
- The rug now uses a dedicated woven Persian medallion/border texture rather than reusing the tufted leather material.
- Syndicate night microphone indicators now use the private teammate identity set delivered to Syndicate clients. The HUD keeps those owner-only identities through its one-second roster refresh instead of accidentally clearing them.
- Public vote totals remain hidden while ballots are open. The host publishes aggregate totals only after all living players have voted or the voting timer closes.

The gameplay changes improve privacy and consistency, but the Fusion host remains a host-authoritative playtest foundation—not a hardened dedicated server. Agora voice enforcement, authentication, reconnect/host migration, and actual multi-client tests are still outstanding.

**Validation:** source changes are committed and basic text-structure checks can be performed, but the current branch has not been compiled or played inside Unity 2022.3.62f1 in this environment. Run the Unity Editor menus and inspect Console/Play Mode before treating this build as tested.

The latest realism pass now also builds a full back-bar vignette: mahogany counter, brass rails, smoked mirror, three bottle shelves with fifteen shaped bottles and labels, upholstered stools, heavy velvet window drapes, and a rear-wall speakeasy sign. These are generated as reusable named scene objects when the Master Prompt menu is run.
- First-person camera shots now hide only the camera-focused avatar locally on each client during role reveal and speaking turns. The shared scene keeps every seat populated for the other players; no seat is permanently deleted or hidden for everyone.
