# The Syndicate: Mafia Noir — Unity migration

This branch is the separate Unity migration target. The existing React/FastAPI browser game remains preserved on `main` and at https://mind-arena-frontend.onrender.com/.

## Target stack
- Unity 2022.3 LTS + URP
- Photon Fusion 2 for authoritative room/game state
- Agora RTC for voice transport, with a trusted token service
- 6–16 player rooms

## Implemented source foundations
- Core role/phase/settings models; default individual speaking turn is 60 seconds.
- Server-only shuffled role deck: 1 Godfather, scaling Mafia count, 1 Doctor, 1 Detective, remaining Citizens.
- Server-only night rules: Mafia/Godfather assassination voting, Doctor protection, one Detective scan per night, tie handling, optional Godfather appears innocent rule.
- Fusion authority adapter: authenticated sender mapping from Fusion `RpcInfo.Source`, targeted private role/result delivery, public alive state, seat registration, phase timers, and role-safe Syndicate coordination.
- Server-only voting rules: living voters only, living targets only, no self-vote, optional skip, vote changes replace the prior ballot, public aggregate seat tally only, tie/skip means no elimination.
- Authoritative phase loop: five-second private role reveal → night → seat-ordered individual turns → group debate → voting → next night; victory checked after each elimination.
- Voice authorization decision helper: one active speaker during individual turns, all living players during debate, Syndicate-only during night. It is not connected to Agora enforcement.

## Setup
1. Install Unity 2022.3 LTS with URP.
2. Open this folder as a Unity project.
3. Install Photon Fusion 2 and Agora Unity SDK from their official distributions.
4. Add scripting define `PHOTON_FUSION` after Fusion installation.
5. Configure Fusion App ID locally. Never commit app secrets or Agora App Certificate.
6. Follow `Assets/_SyndicateMafia/Docs/SCENE_SETUP.md` for scene wiring.

## Security
- Keep secret roles and individual ballots in State Authority memory only.
- Never accept a voter/actor ID from client payload; derive identity from Fusion RPC source.
- Send role and Detective results only to the relevant player's Input Authority.
- Replicate only aggregate vote totals, not voter-to-target ballots.
- Do not treat a client-side mute as security. Agora publish permissions must be enforced by short-lived server-issued tokens and a trusted backend.
- Never expose server registration, role assignment or settings mutation to client UI.

## Not yet implemented / release gates
- Actual Agora token backend, channel creation, audio devices, spatial audio and enforced turn-based publish revocation.
- Full Unity project settings, NetworkRunner bootstrap, prefabs, scene assets, avatars, role-card animations, polished HUD and action UI.
- Authenticated production account system, disconnect/reconnect cleanup, late-join policy and host migration.
- Automated EditMode/PlayMode tests and real 6/8/12/16-client tests.
- Compile against the exact installed Fusion/Agora SDK versions and build/test on target devices.

## Verification status
Source files are committed on `unity-mafia-noir`. No Unity Editor compile, Fusion multiplayer session, Agora call, or production build has been run in this environment. This is not yet a verified playable or production-ready game. The Render React app is not replaced by this branch.
