import random
import string
import time
from typing import Dict, Set
from .questions import QUESTIONS

ROOMS: Dict[str, dict] = {}
CONNECTIONS: Dict[str, Set] = {}

def make_code():
    alphabet = string.ascii_uppercase + "23456789"
    while True:
        code = "".join(random.choices(alphabet, k=5))
        if code not in ROOMS:
            return code

def public_state(code):
    room = ROOMS[code]
    players = sorted(room["players"].values(), key=lambda p: (-p["score"], p["joined_at"]))
    q = room["questions"][room["round_index"]] if room["status"] == "playing" else None
    return {
        "code": code,
        "status": room["status"],
        "round": room["round_index"] + 1,
        "total_rounds": len(room["questions"]),
        "players": [{"id": p["id"], "name": p["name"], "score": p["score"],
                     "answered": p["answered"], "is_host": p["id"] == room["host_id"]}
                    for p in players],
        "question": ({
            "id": q["id"], "category": q["category"], "difficulty": q["difficulty"],
            "question": q["question"], "options": q["options"]
        } if q else None),
        "answered_count": sum(1 for p in room["players"].values() if p["answered"]),
        "last_result": room.get("last_result"),
        "winner": players[0]["id"] if players and room["status"] == "finished" else None
    }

def new_room(player_name, rounds=8):
    code = make_code()
    player_id = "p_" + "".join(random.choices(string.ascii_lowercase + string.digits, k=12))
    selected = random.sample(QUESTIONS, min(max(rounds, 3), len(QUESTIONS)))
    ROOMS[code] = {
        "host_id": player_id,
        "players": {player_id: {"id": player_id, "name": player_name[:24], "score": 0,
                                "answered": False, "joined_at": time.time()}},
        "questions": selected, "round_index": 0, "status": "lobby", "last_result": None
    }
    CONNECTIONS[code] = set()
    return code, player_id

def join_room(code, player_name):
    room = ROOMS.get(code.upper())
    if not room:
        raise ValueError("ROOM_NOT_FOUND")
    if room["status"] != "lobby":
        raise ValueError("GAME_ALREADY_STARTED")
    if len(room["players"]) >= 12:
        raise ValueError("ROOM_FULL")
    player_id = "p_" + "".join(random.choices(string.ascii_lowercase + string.digits, k=12))
    room["players"][player_id] = {"id": player_id, "name": player_name[:24], "score": 0,
                                  "answered": False, "joined_at": time.time()}
    return code.upper(), player_id

def start_room(code, player_id):
    room = ROOMS.get(code)
    if not room:
        raise ValueError("ROOM_NOT_FOUND")
    if room["host_id"] != player_id:
        raise ValueError("HOST_ONLY")
    if room["status"] != "lobby":
        raise ValueError("GAME_NOT_IN_LOBBY")
    if len(room["players"]) < 1:
        raise ValueError("NO_PLAYERS")
    room["status"] = "playing"
    room["round_index"] = 0
    room["last_result"] = None

def submit_answer(code, player_id, option_index):
    room = ROOMS.get(code)
    if not room or room["status"] != "playing":
        raise ValueError("GAME_NOT_ACTIVE")
    player = room["players"].get(player_id)
    if not player:
        raise ValueError("PLAYER_NOT_FOUND")
    if player["answered"]:
        raise ValueError("ALREADY_ANSWERED")
    q = room["questions"][room["round_index"]]
    correct = option_index == q["answer"]
    player["answered"] = True
    if correct:
        player["score"] += 100
    room["last_result"] = {
        "player_id": player_id, "correct": correct,
        "explanation": q["explanation"]
    }
    return correct

def next_round(code, player_id):
    room = ROOMS.get(code)
    if not room:
        raise ValueError("ROOM_NOT_FOUND")
    if room["host_id"] != player_id:
        raise ValueError("HOST_ONLY")
    if room["status"] != "playing":
        raise ValueError("GAME_NOT_ACTIVE")
    if not all(p["answered"] for p in room["players"].values()):
        raise ValueError("WAITING_FOR_PLAYERS")
    room["round_index"] += 1
    room["last_result"] = None
    if room["round_index"] >= len(room["questions"]):
        room["status"] = "finished"
        return
    for p in room["players"].values():
        p["answered"] = False
