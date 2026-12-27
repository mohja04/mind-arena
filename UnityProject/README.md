# The Syndicate: Mafia Noir — Unity migration

This branch is the separate Unity migration target. The existing React/FastAPI browser game remains preserved on `main` and at https://mind-arena-frontend.onrender.com/.

## Target stack
- Unity 2022.3 LTS + URP
- Photon Fusion 2 for authoritative room/game state
- Agora RTC for voice transport, with a trusted token service
- 6–16 player rooms

## Current implementation
- Core role/phase/settings models.
- Server-only night rules: Mafia/Godfather assassination voting, Doctor protection, one Detective scan per night, tie handling.
- Fusion authority adapter: authenticated sender mapping from Fusion `RpcInfo.Source`, targeted private role/result delivery, public alive state, seat registration, phase timers, and role-safe Mafia coordination.
- Server-only voting rules: living voters only, living targets only, no self-vote, optional skip, vote changes replace the prior ballot, public aggregate seat tally only, tie/skip means no elimination.
- Authoritative phase loop: night → individual seat-ordered 60-second/configured turns → group debate → voting → next night; victory checked after each elimination.
- Voice authorization decision helper: one active speaker during individual turns, all living players during debate/voting, Syndicate-only during night. This helper is not a substitute for Agora server-side publish authorization.

## Setup
1. Install Unity 2022.3 LTS with URP.
2. Open this folder as a Unity project.
3. Install Photon Fusion 2 and Agora Unity SDK from their official distributions.
4. Add scripting define `PHOTON_FUSION` after Fusion installation.
5. Configure Fusion App ID locally. Never commit app secrets or Agora App Certificate.
6. Build the scene/prefabs using `Assets/_SyndicateMafia/Docs/SCENE_SETUP.md`.

## Critical security requirements
- Keep secret roles and individual ballots in State Authority memory only.
- Never accept a voter/actor ID from client payload; derive identity from Fusion RPC source.
- Send role and Detective results only to the relevant player's Input Authority.
- Replicate only aggregate vote totals, not voter-to-target ballots.
- Do not treat a client-side mute as security. Agora publish permissions must be enforced by short-lived server-issued tokens and a trusted backend. Reissue/expire permissions on every turn/phase transition.
- Never expose server registration, role assignment or settings mutation to client UI.

## Remaining production gates
- Trusted identity/authentication and server-owned role-deck assignment (including validated role counts).
- Disconnect/reconnect cleanup, late-join policy, host migration and anti-cheat review.
- Agora token issuance, private Syndicate channel, enforced per-turn publish permissions and spatial audio.
- Unity scene/prefabs, cinematic speakeasy environment, avatars, role cards, HUD and all action UI.
- Automated unit tests and real 6/8/12/16-client tests, including malicious RPCs and network interruption.
- Compile against the exact installed Fusion/Agora SDK versions and test on target devices.

## Important status
The C# core and adapter sources have been committed to this branch, but no Unity Editor build or multiplayer runtime test has been performed in this environment. Therefore this is an implementation foundation, not a verified playable or production-ready game. The existing Render React app is not replaced by this branch.
