import random, string, time
from typing import Dict, Set

ROOMS: Dict[str, dict] = {}
CONNECTIONS: Dict[str, Set] = {}
VOICE_CONNECTIONS: Dict[str, dict] = {}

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
    if count >= 5: roles.append("doctor")
    if count >= 6: roles.append("detective")
    if count >= 5: roles.append("witch")
    if count >= 5: roles.append("witch")
    roles += ["citizen"] * (count - len(roles))
    random.shuffle(roles)
    for pid, role in zip(ids, roles): players[pid]["role"] = role

def public_state(code):
    room = ROOMS[code]
    players = sorted(room["players"].values(), key=lambda p: (not p["alive"], p["joined_at"]))
    return {
        "code": code, "status": room["status"], "phase": room["phase"], "mode": room.get("mode", "rooms"),
        "round": room["round"], "host_id": room["host_id"],
        "speaker_id": room.get("speaker_id"), "speaker_deadline": room.get("speaker_deadline"),
        "speaker_number": room.get("speaker_number", 0), "speaker_total": room.get("speaker_total", 0),
        "players": [{"id": p["id"], "name": p["name"], "alive": p["alive"],
                     "is_host": p["id"] == room["host_id"], "is_bot": p.get("is_bot", False), "mic_enabled": bool(p["alive"] and p.get("mic_enabled", False) and room.get("speaker_id") == p["id"]), "hand_raised": p.get("hand_raised", False), "revealed_role": p.get("role") if not p["alive"] else None,
                     "silenced": bool(p.get("silenced_round") == room["round"]),
                     "has_acted": p["id"] in (room["night_actions"] if room["phase"] == "night" else room["votes"])}
                    for p in players],
        "alive_count": sum(p["alive"] for p in players),
        "night_action_count": len(room["night_actions"]), "vote_count": len(room["votes"]),
        "last_event": room.get("last_event"), "winner": room.get("winner"),
        "discussion": room.get("discussion", []),
        "vote_counts": {target: sum(1 for choice in room.get("votes", {}).values() if choice == target) for target in room["players"]},
        "revealed_roles": ({pid: p.get("role") for pid, p in room["players"].items()} if room["status"] == "finished" else None),
    }

def new_room(name):
    code = make_code()
    pid = "p_" + "".join(random.choices(string.ascii_lowercase + string.digits, k=12))
    ROOMS[code] = {"host_id": pid, "players": {pid: {"id": pid, "name": name[:24], "alive": True, "joined_at": time.time(), "mic_enabled": False, "hand_raised": False, "silenced_round": None}},
                   "status": "lobby", "phase": "lobby", "round": 1, "night_actions": {}, "votes": {},
                   "last_event": None, "winner": None, "discussion": [], "mode": "rooms", "speaker_id": None, "speaker_deadline": None, "speaker_number": 0, "speaker_total": 0}
    CONNECTIONS[code] = set()
    return code, pid

def join_room(code, name):
    room = ROOMS.get(code.upper())
    if not room: raise ValueError("ROOM_NOT_FOUND")
    if room["status"] != "lobby": raise ValueError("GAME_ALREADY_STARTED")
    if len(room["players"]) >= 15: raise ValueError("ROOM_FULL")
    pid = "p_" + "".join(random.choices(string.ascii_lowercase + string.digits, k=12))
    room["players"][pid] = {"id": pid, "name": name[:24], "alive": True, "joined_at": time.time(), "mic_enabled": False, "hand_raised": False, "silenced_round": None}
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
    if count >= 5: roles.append("doctor")
    if count >= 6: roles.append("detective")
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
    if actor.get("role") not in ("mafia", "doctor", "detective", "witch"): raise ValueError("NO_NIGHT_ACTION")
    if pid in room["night_actions"]: raise ValueError("ALREADY_ACTED")
    room["night_actions"][pid] = target_id
    if actor["role"] == "detective":
        return {"type": "investigation", "is_mafia": target["role"] == "mafia", "target_name": target["name"], "target_id": target_id}
    if actor["role"] == "witch":
        target["silenced_round"] = room["round"]
        return {"type": "silence", "target_name": target["name"], "target_id": target_id}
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
    for actor_id, target_id in room["night_actions"].items():
        if room["players"].get(actor_id, {}).get("role") == "witch" and target_id in room["players"]:
            room["players"][target_id]["silenced_round"] = room["round"]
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
    if room["status"] == "playing":
        room["phase"] = "day"
        if room.get("mode") == "bot":
            bots = [p for p in room["players"].values() if p.get("is_bot") and p["alive"]]
            names = [p["name"] for p in room["players"].values() if p["alive"] and not p.get("is_bot")]
            room["discussion"] = []
            lines = [
                "أنا مواطن صالح، وبصراحة عندي شك في {target}. تصرفاته مش مريحة.",
                "أنا مش مقتنع بكلام {target}، خلينا نسمع تبريره قبل التصويت.",
                "ما عندي دليل قاطع، لكن تصويتي المبدئي على {target}.",
                "خلينا نركز: مين استفاد من اللي صار بالليل؟ أنا أراقب {target}."
            ]
            for i, bot in enumerate(bots):
                options = [n for n in names if n != bot["name"]] or names
                target_name = random.choice(options) if options else "أحد اللاعبين"
                room["discussion"].append({"player": bot["name"], "text": lines[i % len(lines)].format(target=target_name)})

def cast_vote(code, pid, target_id):
    room = ROOMS.get(code)
    if not room or room["phase"] != "voting": raise ValueError("NOT_VOTING")
    actor, target = room["players"].get(pid), room["players"].get(target_id)
    if not actor or not actor["alive"]: raise ValueError("PLAYER_NOT_ALIVE")
    if not target or not target["alive"] or pid == target_id: raise ValueError("INVALID_TARGET")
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
            role = room["players"][victim].get("role", "citizen")
            role_ar = {"mafia":"مافيا","doctor":"طبيب","detective":"محقق","witch":"ساحرة","citizen":"مواطن"}
            room["last_event"] = {"ar": f"أُقصي {name} بعد التصويت، وكُشفت بطاقته: {role_ar.get(role, role)}.", "en": f"{name} was eliminated. Their card revealed: {role.title()}."}
        else:
            room["last_event"] = {"ar": "تعادل التصويت! لم يُقصَ أحد.", "en": "The vote is tied. Nobody was eliminated."}
    room["votes"] = {}
    check_winner(room)
    if room["status"] == "playing":
        room["phase"] = "night"; room["round"] += 1

def new_bot_room(name):
    code, pid = new_room(name)
    room = ROOMS[code]
    room["mode"] = "bot"
    bot_names = ["ليلى", "آدم", "سارة", "يوسف"]
    for bot_name in bot_names:
        bot_id = "bot_" + "".join(random.choices(string.ascii_lowercase + string.digits, k=10))
        room["players"][bot_id] = {"id": bot_id, "name": bot_name, "alive": True, "joined_at": time.time(), "is_bot": True, "mic_enabled": False, "hand_raised": False, "silenced_round": None}
    ids = list(room["players"])
    random.shuffle(ids)
    roles = ["mafia", "doctor", "detective", "witch", "citizen"]
    random.shuffle(roles)
    for player_id, role in zip(ids, roles):
        room["players"][player_id]["role"] = role
    room["status"], room["phase"], room["round"] = "playing", "night", 1
    room["last_event"] = {"ar": "بدأت المواجهة! أربعة خصوم آليين في المدينة. حلّ الليل...", "en": "The match begins! Four AI opponents are in town. Night falls..."}
    return code, pid

def bot_fill_night(room):
    alive = [p for p in room["players"].values() if p["alive"]]
    for bot in alive:
        if not bot.get("is_bot") or bot.get("role") not in ("mafia", "doctor", "detective", "witch"):
            continue
        if bot["id"] in room["night_actions"]:
            continue
        options = [p for p in alive if p["id"] != bot["id"]]
        if bot["role"] == "mafia":
            options = [p for p in options if p.get("role") != "mafia"] or options
        if options:
            target = random.choice(options)
            room["night_actions"][bot["id"]] = target["id"]

def bot_fill_votes(room):
    alive = [p for p in room["players"].values() if p["alive"]]
    for bot in alive:
        if not bot.get("is_bot") or bot["id"] in room["votes"]:
            continue
        options = [p for p in alive if p["id"] != bot["id"]]
        if bot.get("role") == "mafia":
            options = [p for p in options if p.get("role") != "mafia"] or options
        if options:
            room["votes"][bot["id"]] = random.choice(options)["id"]

def advance_phase(code, pid):
    room = ROOMS.get(code)
    if not room: raise ValueError("ROOM_NOT_FOUND")
    if room["host_id"] != pid: raise ValueError("HOST_ONLY")
    if room["phase"] == "night":
        if room.get("mode") == "bot": bot_fill_night(room)
        required = [p for p in room["players"].values() if p["alive"] and p.get("role") in ("mafia", "doctor", "detective", "witch")]
        if any(p["id"] not in room["night_actions"] for p in required): raise ValueError("WAITING_FOR_NIGHT_ACTIONS")
        resolve_night(code)
    elif room["phase"] == "day":
        room["phase"], room["votes"] = "voting", {}
        if room.get("mode") == "bot": bot_fill_votes(room)
        room["last_event"] = {"ar": "حان وقت التصويت. اختاروا المشتبه به.", "en": "Voting time. Choose your suspect."}
    elif room["phase"] == "voting":
        if room.get("mode") == "bot": bot_fill_votes(room)
        if any(p["alive"] and p["id"] not in room["votes"] for p in room["players"].values()):
            raise ValueError("WAITING_FOR_VOTES")
        resolve_vote(code)
    else: raise ValueError("INVALID_PHASE")
