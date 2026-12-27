import random, string, time
from typing import Dict, Set

ROOMS: Dict[str, dict] = {}
CONNECTIONS: Dict[str, Set] = {}

def make_code():
    alphabet = string.ascii_uppercase + "23456789"
    while True:
        code = "".join(random.choices(alphabet, k=5))
        if code not in ROOMS: return code

def assign_roles(players):
    ids = list(players)
    random.shuffle(ids)
    count = len(ids)
    roles = ["mafia"]
    if count >= 6: roles.append("doctor")
    if count >= 5: roles.append("detective")
    roles += ["citizen"] * (count - len(roles))
    random.shuffle(roles)
    for pid, role in zip(ids, roles): players[pid]["role"] = role

def public_state(code):
    room = ROOMS[code]
    players = sorted(room["players"].values(), key=lambda p: (not p["alive"], p["joined_at"]))
    return {
        "code": code, "status": room["status"], "phase": room["phase"],
        "round": room["round"], "host_id": room["host_id"],
        "players": [{"id": p["id"], "name": p["name"], "alive": p["alive"],
                     "is_host": p["id"] == room["host_id"],
                     "has_acted": p["id"] in (room["night_actions"] if room["phase"] == "night" else room["votes"])}
                    for p in players],
        "alive_count": sum(p["alive"] for p in players),
        "night_action_count": len(room["night_actions"]), "vote_count": len(room["votes"]),
        "last_event": room.get("last_event"), "winner": room.get("winner"),
        "revealed_roles": ({pid: p.get("role") for pid, p in room["players"].items()} if room["status"] == "finished" else None),
    }

def new_room(name):
    code = make_code()
    pid = "p_" + "".join(random.choices(string.ascii_lowercase + string.digits, k=12))
    ROOMS[code] = {"host_id": pid, "players": {pid: {"id": pid, "name": name[:24], "alive": True, "joined_at": time.time()}},
                   "status": "lobby", "phase": "lobby", "round": 1, "night_actions": {}, "votes": {},
                   "last_event": None, "winner": None}
    CONNECTIONS[code] = set()
    return code, pid

def join_room(code, name):
    room = ROOMS.get(code.upper())
    if not room: raise ValueError("ROOM_NOT_FOUND")
    if room["status"] != "lobby": raise ValueError("GAME_ALREADY_STARTED")
    if len(room["players"]) >= 15: raise ValueError("ROOM_FULL")
    pid = "p_" + "".join(random.choices(string.ascii_lowercase + string.digits, k=12))
    room["players"][pid] = {"id": pid, "name": name[:24], "alive": True, "joined_at": time.time()}
    return code.upper(), pid

def start_room(code, pid):
    room = ROOMS.get(code)
    if not room: raise ValueError("ROOM_NOT_FOUND")
    if room["host_id"] != pid: raise ValueError("HOST_ONLY")
    if room["status"] != "lobby": raise ValueError("GAME_ALREADY_STARTED")
    if len(room["players"]) < 5: raise ValueError("NEED_FIVE_PLAYERS")
    ids = list(room["players"]); random.shuffle(ids)
    count = len(ids)
    roles = ["mafia"]
    if count >= 6: roles.append("doctor")
    if count >= 5: roles.append("detective")
    roles += ["citizen"] * (count - len(roles)); random.shuffle(roles)
    for player_id, role in zip(ids, roles): room["players"][player_id]["role"] = role
    room["status"], room["phase"], room["round"] = "playing", "night", 1
    room["last_event"] = {"ar": "حلّ الليل... بدأت الأدوار السرية.", "en": "Night falls. Secret roles, make your move."}

def private_state(code, pid):
    p = ROOMS[code]["players"][pid]
    return {"role": p.get("role"), "alive": p["alive"]}

def night_action(code, pid, target_id):
    room = ROOMS.get(code)
    if not room or room["phase"] != "night": raise ValueError("NOT_NIGHT")
    actor, target = room["players"].get(pid), room["players"].get(target_id)
    if not actor or not actor["alive"]: raise ValueError("PLAYER_NOT_ALIVE")
    if not target or not target["alive"] or target_id == pid: raise ValueError("INVALID_TARGET")
    if actor.get("role") not in ("mafia", "doctor", "detective"): raise ValueError("NO_NIGHT_ACTION")
    if pid in room["night_actions"]: raise ValueError("ALREADY_ACTED")
    room["night_actions"][pid] = target_id
    if actor["role"] == "detective":
        return {"type": "investigation", "is_mafia": target["role"] == "mafia", "target_name": target["name"]}
    return None

def check_winner(room):
    alive = [p for p in room["players"].values() if p["alive"]]
    mafia = sum(p.get("role") == "mafia" for p in alive)
    town = len(alive) - mafia
    if mafia == 0:
        room["status"], room["phase"], room["winner"] = "finished", "finished", "town"
        room["last_event"] = {"ar": "انتصرت المدينة! تم كشف المافيا.", "en": "The town wins! The mafia has been eliminated."}
    elif mafia >= town:
        room["status"], room["phase"], room["winner"] = "finished", "finished", "mafia"
        room["last_event"] = {"ar": "سيطرت المافيا على المدينة.", "en": "The mafia has taken over the city."}

def resolve_night(code):
    room = ROOMS[code]
    kills = [target for pid, target in room["night_actions"].items() if room["players"][pid]["role"] == "mafia"]
    saves = [target for pid, target in room["night_actions"].items() if room["players"][pid]["role"] == "doctor"]
    victim = kills[0] if kills else None
    if victim and victim not in saves:
        room["players"][victim]["alive"] = False
        name = room["players"][victim]["name"]
        room["last_event"] = {"ar": f"استيقظت المدينة على إقصاء {name} خلال الليل.", "en": f"The city wakes to learn {name} was eliminated during the night."}
    else:
        room["last_event"] = {"ar": "مرّت الليلة بسلام. لم يُقصَ أحد.", "en": "The night passed quietly. Nobody was eliminated."}
    room["night_actions"] = {}
    check_winner(room)
    if room["status"] == "playing": room["phase"] = "day"

def cast_vote(code, pid, target_id):
    room = ROOMS.get(code)
    if not room or room["phase"] != "voting": raise ValueError("NOT_VOTING")
    actor, target = room["players"].get(pid), room["players"].get(target_id)
    if not actor or not actor["alive"]: raise ValueError("PLAYER_NOT_ALIVE")
    if not target or not target["alive"] or pid == target_id: raise ValueError("INVALID_TARGET")
    if pid in room["votes"]: raise ValueError("ALREADY_VOTED")
    room["votes"][pid] = target_id

def resolve_vote(code):
    room = ROOMS[code]
    counts = {}
    for target in room["votes"].values(): counts[target] = counts.get(target, 0) + 1
    if counts:
        highest = max(counts.values())
        leaders = [pid for pid, count in counts.items() if count == highest]
        if len(leaders) == 1:
            victim = leaders[0]; room["players"][victim]["alive"] = False
            name = room["players"][victim]["name"]
            room["last_event"] = {"ar": f"صوّتت المدينة لإقصاء {name}.", "en": f"The city voted to eliminate {name}."}
        else:
            room["last_event"] = {"ar": "تعادل التصويت! لم يُقصَ أحد.", "en": "The vote is tied. Nobody was eliminated."}
    room["votes"] = {}
    check_winner(room)
    if room["status"] == "playing":
        room["phase"] = "night"; room["round"] += 1

def advance_phase(code, pid):
    room = ROOMS.get(code)
    if not room: raise ValueError("ROOM_NOT_FOUND")
    if room["host_id"] != pid: raise ValueError("HOST_ONLY")
    if room["phase"] == "night":
        required = [p for p in room["players"].values() if p["alive"] and p.get("role") in ("mafia", "doctor", "detective")]
        if any(p["id"] not in room["night_actions"] for p in required): raise ValueError("WAITING_FOR_NIGHT_ACTIONS")
        resolve_night(code)
    elif room["phase"] == "day":
        room["phase"], room["votes"] = "voting", {}
        room["last_event"] = {"ar": "حان وقت التصويت. اختاروا المشتبه به.", "en": "Voting time. Choose your suspect."}
    elif room["phase"] == "voting":
        if any(p["alive"] and p["id"] not in room["votes"] for p in room["players"].values()):
            raise ValueError("WAITING_FOR_VOTES")
        resolve_vote(code)
    else: raise ValueError("INVALID_PHASE")
