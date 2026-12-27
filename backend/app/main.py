
from fastapi import FastAPI, WebSocket, WebSocketDisconnect, HTTPException
from fastapi.middleware.cors import CORSMiddleware
from pydantic import BaseModel, Field
from typing import Dict, Set
import asyncio

from .game import (
    ROOMS,
    CONNECTIONS,
    new_room,
    join_room,
    start_room,
    submit_answer,
    next_round,
    public_state,
)

app = FastAPI(title="MIND ARENA API", version="1.0.0")

# Allow the deployed frontend to communicate with the API
app.add_middleware(
    CORSMiddleware,
    allow_origins=["*"],
    allow_credentials=False,
    allow_methods=["*"],
    allow_headers=["*"],
)


class CreateRequest(BaseModel):
    name: str = Field(min_length=1, max_length=24)
    rounds: int = Field(default=8, ge=3, le=10)


class JoinRequest(BaseModel):
    name: str = Field(min_length=1, max_length=24)
    code: str = Field(min_length=5, max_length=5)


class ActionRequest(BaseModel):
    player_id: str


async def broadcast(code: str):
    if code not in CONNECTIONS:
        return

    state = public_state(code)
    dead = []

    for ws in list(CONNECTIONS[code]):
        try:
            await ws.send_json({"type": "state", "state": state})
        except Exception:
            dead.append(ws)

    for ws in dead:
        CONNECTIONS[code].discard(ws)


@app.get("/api/health")
async def health():
    return {"status": "ok", "service": "MIND ARENA"}


@app.post("/api/rooms")
async def create_room(body: CreateRequest):
    code, player_id = new_room(body.name.strip(), body.rounds)
    return {
        "code": code,
        "player_id": player_id,
        "state": public_state(code),
    }


@app.post("/api/rooms/join")
async def join(body: JoinRequest):
    try:
        code, player_id = join_room(
            body.code.strip().upper(),
            body.name.strip(),
        )
        return {
            "code": code,
            "player_id": player_id,
            "state": public_state(code),
        }
    except ValueError as e:
        raise HTTPException(status_code=400, detail=str(e))


@app.get("/api/rooms/{code}")
async def get_room(code: str):
    if code.upper() not in ROOMS:
        raise HTTPException(status_code=404, detail="ROOM_NOT_FOUND")

    return public_state(code.upper())


@app.post("/api/rooms/{code}/start")
async def start(code: str, body: ActionRequest):
    try:
        start_room(code.upper(), body.player_id)
        await broadcast(code.upper())
        return public_state(code.upper())
    except ValueError as e:
        raise HTTPException(status_code=400, detail=str(e))


@app.post("/api/rooms/{code}/next")
async def next_question(code: str, body: ActionRequest):
    try:
        next_round(code.upper(), body.player_id)
        await broadcast(code.upper())
        return public_state(code.upper())
    except ValueError as e:
        raise HTTPException(status_code=400, detail=str(e))


@app.websocket("/ws/{code}/{player_id}")
async def room_socket(
    websocket: WebSocket,
    code: str,
    player_id: str,
):
    code = code.upper()

    if code not in ROOMS or player_id not in ROOMS[code]["players"]:
        await websocket.close(code=1008)
        return

    await websocket.accept()
    CONNECTIONS.setdefault(code, set()).add(websocket)

    await websocket.send_json({
        "type": "state",
        "state": public_state(code),
    })

    try:
        while True:
            data = await websocket.receive_json()

            if data.get("type") == "answer":
                try:
                    option = int(data.get("option_index", -1))

                    if option not in range(4):
                        raise ValueError("INVALID_OPTION")

                    correct = submit_answer(code, player_id, option)

                    await websocket.send_json({
                        "type": "answer_result",
                        "correct": correct,
                    })

                    await broadcast(code)

                except (ValueError, TypeError) as e:
                    await websocket.send_json({
                        "type": "error",
                        "message": str(e),
                    })

    except WebSocketDisconnect:
        CONNECTIONS.get(code, set()).discard(websocket)
