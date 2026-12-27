import asyncio, time
from fastapi import FastAPI, WebSocket, WebSocketDisconnect, HTTPException
from fastapi.middleware.cors import CORSMiddleware
from pydantic import BaseModel, Field
from .game import ROOMS, CONNECTIONS, VOICE_CONNECTIONS, new_room, new_bot_room, join_room, start_room, public_state, private_state, night_action, cast_vote, advance_phase

app = FastAPI(title="MAFIA ARENA API", version="2.1.0")
SPEAKING_TASKS = {}
SPEAKING_SECONDS = 60

async def speaking_schedule(code):
    room = ROOMS.get(code)
    if not room: return
    order = [p["id"] for p in sorted(room["players"].values(), key=lambda p: p["joined_at"]) if p["alive"] and not p.get("is_bot") and p.get("silenced_round") != room["round"]]
    room["speaker_total"] = len(order)
    for index, player_id in enumerate(order, start=1):
        if code not in ROOMS or ROOMS[code]["phase"] != "day": break
        player = ROOMS[code]["players"].get(player_id)
        if not player or not player["alive"]: continue
        # Reset every participant's published mic state before granting the next speaking slot.
        for participant in room["players"].values():
            participant["mic_enabled"] = False
        room["speaker_id"] = player_id
        room["speaker_number"] = index
        room["speaker_deadline"] = time.time() + SPEAKING_SECONDS
        await broadcast(code)
        try: await asyncio.sleep(SPEAKING_SECONDS)
        except asyncio.CancelledError: raise
    if code in ROOMS:
        room = ROOMS[code]
        room["speaker_id"] = None
        room["speaker_deadline"] = None
        await broadcast(code)

def schedule_day_speakers(code):
    old = SPEAKING_TASKS.get(code)
    if old and not old.done(): old.cancel()
    task = asyncio.create_task(speaking_schedule(code))
    SPEAKING_TASKS[code] = task

def stop_day_speakers(code):
    task = SPEAKING_TASKS.pop(code, None)
    if task and not task.done(): task.cancel()
    if code in ROOMS:
        ROOMS[code]["speaker_id"] = None
        ROOMS[code]["speaker_deadline"] = None
        for participant in ROOMS[code]["players"].values():
            participant["mic_enabled"] = False
app.add_middleware(CORSMiddleware, allow_origins=["*"], allow_credentials=False, allow_methods=["*"], allow_headers=["*"])

class CreateRequest(BaseModel):
    name: str = Field(min_length=1, max_length=24)
class JoinRequest(BaseModel):
    name: str = Field(min_length=1, max_length=24)
    code: str = Field(min_length=5, max_length=5)
class ActionRequest(BaseModel):
    player_id: str

async def broadcast(code):
    for ws in list(CONNECTIONS.get(code, set())):
        try: await ws.send_json({"type": "state", "state": public_state(code)})
        except Exception: CONNECTIONS.get(code, set()).discard(ws)
    # Roles are private: refresh each connected player's own card whenever the game state changes.
    for player_id, ws in list(VOICE_CONNECTIONS.get(code, {}).items()):
        try: await ws.send_json({"type": "private", "private": private_state(code, player_id)})
        except Exception: VOICE_CONNECTIONS.get(code, {}).pop(player_id, None)

@app.get("/")
async def root(): return {"name": "MAFIA ARENA API", "status": "online"}
@app.get("/api/health")
async def health(): return {"status": "ok", "service": "MAFIA ARENA"}
@app.post("/api/rooms/bot")
async def create_bot_game(body: CreateRequest):
    code, pid = new_bot_room(body.name.strip())
    return {"code": code, "player_id": pid, "state": public_state(code)}

@app.post("/api/rooms")
async def create_room(body: CreateRequest):
    code, pid = new_room(body.name.strip())
    return {"code": code, "player_id": pid, "state": public_state(code)}
@app.post("/api/rooms/join")
async def join(body: JoinRequest):
    try:
        code, pid = join_room(body.code.strip().upper(), body.name.strip())
        await broadcast(code)
        return {"code": code, "player_id": pid, "state": public_state(code)}
    except ValueError as e: raise HTTPException(status_code=400, detail=str(e))
@app.get("/api/rooms/{code}")
async def get_room(code: str):
    if code.upper() not in ROOMS: raise HTTPException(status_code=404, detail="ROOM_NOT_FOUND")
    return public_state(code.upper())
@app.post("/api/rooms/{code}/start")
async def start(code: str, body: ActionRequest):
    try:
        start_room(code.upper(), body.player_id); await broadcast(code.upper())
        return public_state(code.upper())
    except ValueError as e: raise HTTPException(status_code=400, detail=str(e))
@app.post("/api/rooms/{code}/advance")
async def advance(code: str, body: ActionRequest):
    try:
        advance_phase(code.upper(), body.player_id)
        if ROOMS[code.upper()]["phase"] == "day": schedule_day_speakers(code.upper())
        else: stop_day_speakers(code.upper())
        await broadcast(code.upper())
        return public_state(code.upper())
    except ValueError as e: raise HTTPException(status_code=400, detail=str(e))
@app.websocket("/ws/{code}/{player_id}")
async def room_socket(websocket: WebSocket, code: str, player_id: str):
    code = code.upper()
    if code not in ROOMS or player_id not in ROOMS[code]["players"]:
        await websocket.close(code=1008); return
    await websocket.accept()
    CONNECTIONS.setdefault(code, set()).add(websocket)
    VOICE_CONNECTIONS.setdefault(code, {})[player_id] = websocket
    ROOMS[code]["players"][player_id]["mic_enabled"] = False
    await websocket.send_json({"type": "state", "state": public_state(code)})
    await websocket.send_json({"type": "private", "private": private_state(code, player_id)})
    try:
        while True:
            data = await websocket.receive_json()
            try:
                kind = data.get("type")
                if kind == "night_action":
                    result = night_action(code, player_id, data.get("target_id"))
                    if result: await websocket.send_json({"type": "private_result", "result": result})
                    await broadcast(code)
                elif kind == "vote":
                    cast_vote(code, player_id, data.get("target_id")); await broadcast(code)
                elif kind == "set_mic":
                    player = ROOMS[code]["players"][player_id]
                    player["mic_enabled"] = bool(data.get("enabled")) and player["alive"] and player.get("silenced_round") != ROOMS[code].get("round") and ROOMS[code].get("speaker_id") == player_id
                    await broadcast(code)
                elif kind == "set_hand":
                    ROOMS[code]["players"][player_id]["hand_raised"] = bool(data.get("raised"))
                    await broadcast(code)
                elif kind == "voice_signal":
                    recipient = VOICE_CONNECTIONS.get(code, {}).get(data.get("to"))
                    if recipient:
                        await recipient.send_json({"type": "voice_signal", "from": player_id, "signal": data.get("signal")})
            except (ValueError, TypeError) as e:
                await websocket.send_json({"type": "error", "message": str(e)})
    except WebSocketDisconnect:
        CONNECTIONS.get(code, set()).discard(websocket)
        if VOICE_CONNECTIONS.get(code, {}).get(player_id) is websocket:
            VOICE_CONNECTIONS[code].pop(player_id, None)
        if code in ROOMS and player_id in ROOMS[code]["players"]:
            ROOMS[code]["players"][player_id]["mic_enabled"] = False
            ROOMS[code]["players"][player_id]["hand_raised"] = False
            await broadcast(code)
