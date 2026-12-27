import { useCallback, useEffect, useMemo, useRef, useState } from "react";
import { Brain, Globe2, Users, Trophy, Zap, Sparkles, Copy, Crown, RotateCcw, Timer, Wifi, ArrowRight, CheckCircle2, XCircle } from "lucide-react";

const API = import.meta.env.VITE_API_URL || "http://localhost:8000";
const WS = API.replace(/^http/, "ws");
const text = {
  ar: {
    tagline: "اختبر طريقة تفكيرك. تحدَّ أصدقاءك. واصنع لحظتك.",
    online: "ساحة التحدي المباشر", name: "اسم اللاعب", namePlaceholder: "اكتب اسمك هنا",
    create: "إنشاء غرفة", join: "انضمام لغرفة", code: "رمز الغرفة", codePlaceholder: "مثال: A7K2Q",
    rounds: "عدد الجولات", players: "اللاعبون", waiting: "بانتظار اللاعبين", start: "ابدأ التحدي",
    share: "شارك الرمز مع أصدقائك", copy: "نسخ الرمز", copied: "تم النسخ",
    round: "الجولة", of: "من", score: "النقاط", answered: "أجابوا", choose: "اختر إجابتك",
    waitingAnswers: "بانتظار بقية اللاعبين...", next: "الجولة التالية", finish: "إنهاء وعرض النتائج",
    results: "النتائج النهائية", winner: "الفائز", playAgain: "العودة للرئيسية",
    correct: "إجابة صحيحة", wrong: "ليست الإجابة الصحيحة", explanation: "التفسير",
    categories: { logic: "منطق", numbers: "رياضيات وأنماط", memory: "ذاكرة", observation: "ملاحظة", creative: "تفكير إبداعي", general: "معلومات عامة" },
    difficulties: { easy: "سهل", medium: "متوسط", hard: "صعب" },
    errors: { ROOM_NOT_FOUND: "الغرفة غير موجودة. تحقق من الرمز.", GAME_ALREADY_STARTED: "بدأت اللعبة بالفعل.", ROOM_FULL: "الغرفة ممتلئة (12 لاعباً كحد أقصى).", HOST_ONLY: "هذا الإجراء متاح لمنشئ الغرفة فقط.", ALREADY_ANSWERED: "لقد أرسلت إجابتك بالفعل.", GAME_NOT_ACTIVE: "اللعبة ليست نشطة حالياً.", WAITING_FOR_PLAYERS: "انتظر إجابات جميع اللاعبين." },
    connection: "متصل مباشرة", disconnected: "انقطع الاتصال، نحاول إعادة الاتصال...", leave: "مغادرة الغرفة"
  },
  en: {
    tagline: "Think sharper. Challenge your friends. Own the moment.",
    online: "LIVE CHALLENGE ARENA", name: "Player name", namePlaceholder: "Enter your name",
    create: "Create room", join: "Join a room", code: "Room code", codePlaceholder: "e.g. A7K2Q",
    rounds: "Rounds", players: "Players", waiting: "Waiting for players", start: "Start challenge",
    share: "Share this code with friends", copy: "Copy code", copied: "Copied",
    round: "Round", of: "of", score: "Score", answered: "answered", choose: "Choose your answer",
    waitingAnswers: "Waiting for the other players...", next: "Next round", finish: "Finish & show results",
    results: "Final leaderboard", winner: "Winner", playAgain: "Back to home",
    correct: "Correct answer", wrong: "Not quite", explanation: "Explanation",
    categories: { logic: "Logic", numbers: "Numbers & Patterns", memory: "Memory", observation: "Observation", creative: "Creative Thinking", general: "General Knowledge" },
    difficulties: { easy: "Easy", medium: "Medium", hard: "Hard" },
    errors: { ROOM_NOT_FOUND: "Room not found. Check the code.", GAME_ALREADY_STARTED: "The game has already started.", ROOM_FULL: "Room is full (12 players maximum).", HOST_ONLY: "Only the room host can do this.", ALREADY_ANSWERED: "You have already answered.", GAME_NOT_ACTIVE: "The game is not active.", WAITING_FOR_PLAYERS: "Wait for all players to answer." },
    connection: "Live connection", disconnected: "Connection lost. Reconnecting...", leave: "Leave room"
  }
};

function App() {
  const [lang, setLang] = useState("ar");
  const [name, setName] = useState("");
  const [codeInput, setCodeInput] = useState("");
  const [rounds, setRounds] = useState(8);
  const [room, setRoom] = useState(null);
  const [playerId, setPlayerId] = useState("");
  const [state, setState] = useState(null);
  const [error, setError] = useState("");
  const [copied, setCopied] = useState(false);
  const [selected, setSelected] = useState(null);
  const [seconds, setSeconds] = useState(25);
  const socketRef = useRef(null);
  const t = text[lang];
  const rtl = lang === "ar";
  const me = state?.players?.find(p => p.id === playerId);
  const isHost = me?.is_host;

  const request = async (path, body) => {
    const response = await fetch(`${API}${path}`, {
      method: body ? "POST" : "GET",
      headers: body ? { "Content-Type": "application/json" } : {},
      body: body ? JSON.stringify(body) : undefined
    });
    const data = await response.json();
    if (!response.ok) throw new Error(data.detail || "UNKNOWN_ERROR");
    return data;
  };

  const enterRoom = (data) => {
    setRoom(data.code);
    setPlayerId(data.player_id);
    setState(data.state);
    setError("");
    setSelected(null);
  };

  const createRoom = async () => {
    if (!name.trim()) return setError(lang === "ar" ? "اكتب اسم اللاعب أولاً." : "Enter your player name first.");
    try { enterRoom(await request("/api/rooms", { name: name.trim(), rounds })); }
    catch (e) { setError(t.errors[e.message] || e.message); }
  };

  const joinRoom = async () => {
    if (!name.trim() || !codeInput.trim()) return setError(lang === "ar" ? "أدخل الاسم ورمز الغرفة." : "Enter your name and room code.");
    try { enterRoom(await request("/api/rooms/join", { name: name.trim(), code: codeInput.trim().toUpperCase() })); }
    catch (e) { setError(t.errors[e.message] || e.message); }
  };

  useEffect(() => {
    if (!room || !playerId) return;
    let alive = true;
    let ws;
    let retry;
    const connect = () => {
      ws = new WebSocket(`${WS}/ws/${room}/${playerId}`);
      socketRef.current = ws;
      ws.onmessage = (event) => {
        const msg = JSON.parse(event.data);
        if (msg.type === "state") {
          setState(msg.state);
          if (msg.state.status !== "playing") setSelected(null);
        }
        if (msg.type === "error") setError(t.errors[msg.message] || msg.message);
      };
      ws.onclose = () => { if (alive) retry = setTimeout(connect, 1800); };
    };
    connect();
    return () => { alive = false; clearTimeout(retry); ws?.close(); };
  }, [room, playerId]);

  useEffect(() => {
    if (state?.status !== "playing" || !state.question) return;
    setSeconds(25);
    const timer = setInterval(() => setSeconds(s => Math.max(0, s - 1)), 1000);
    return () => clearInterval(timer);
  }, [state?.round, state?.status]);

  const startGame = async () => {
    try { await request(`/api/rooms/${room}/start`, { player_id: playerId }); }
    catch (e) { setError(t.errors[e.message] || e.message); }
  };

  const answer = (index) => {
    if (selected !== null || me?.answered || !socketRef.current || socketRef.current.readyState !== WebSocket.OPEN) return;
    setSelected(index);
    socketRef.current.send(JSON.stringify({ type: "answer", option_index: index }));
  };

  const nextRound = async () => {
    try { await request(`/api/rooms/${room}/next`, { player_id: playerId }); }
    catch (e) { setError(t.errors[e.message] || e.message); }
  };

  const leave = () => {
    socketRef.current?.close();
    setRoom(null); setPlayerId(""); setState(null); setSelected(null); setError("");
  };

  const copyCode = async () => {
    try { await navigator.clipboard.writeText(room); setCopied(true); setTimeout(() => setCopied(false), 1600); }
    catch { setError(lang === "ar" ? "تعذر النسخ تلقائياً. انسخ الرمز يدوياً." : "Could not copy automatically. Copy the code manually."); }
  };

  const allAnswered = state?.players?.length > 0 && state.players.every(p => p.answered);
  const myResult = state?.last_result?.player_id === playerId ? state.last_result : null;
  const category = state?.question ? t.categories[state.question.category] : "";

  return (
    <main className={`app ${rtl ? "rtl" : "ltr"}`} dir={rtl ? "rtl" : "ltr"}>
      <div className="ambient ambient-one" /><div className="ambient ambient-two" /><div className="grid-glow" />
      <header className="topbar">
        <div className="brand"><div className="brand-icon"><Brain size={23}/></div><span>MIND<span className="brand-accent">ARENA</span></span></div>
        <div className="top-actions"><span className="live-pill"><i/> LIVE ARENA</span><button className="lang-button" onClick={() => setLang(lang === "ar" ? "en" : "ar")}><Globe2 size={16}/>{lang === "ar" ? "English" : "العربية"}</button></div>
      </header>

      {!room ? (
        <section className="landing">
          <div className="hero-copy">
            <div className="eyebrow"><Sparkles size={15}/> {t.online}</div>
            <h1>{lang === "ar" ? <>عقلك هو<br/><span>سلاحك الأقوى.</span></> : <>Your mind is<br/><span>your greatest weapon.</span></>}</h1>
            <p>{t.tagline}</p>
            <div className="feature-row"><span><Zap size={15}/> {lang === "ar" ? "تحديات متنوعة" : "Mixed challenges"}</span><span><Users size={15}/> {lang === "ar" ? "حتى 12 لاعباً" : "Up to 12 players"}</span><span><Wifi size={15}/> {lang === "ar" ? "منافسة مباشرة" : "Real-time play"}</span></div>
          </div>
          <div className="entry-card">
            <div className="card-heading"><div className="mini-icon"><Brain size={20}/></div><div><h2>{lang === "ar" ? "ادخل الساحة" : "Enter the arena"}</h2><p>{lang === "ar" ? "ابدأ تحديك في ثوانٍ" : "Start your challenge in seconds"}</p></div></div>
            <label>{t.name}</label><input value={name} maxLength={24} onChange={e => setName(e.target.value)} placeholder={t.namePlaceholder}/>
            <div className="round-control"><label>{t.rounds}</label><select value={rounds} onChange={e => setRounds(Number(e.target.value))}>{[3,5,8,10].map(n => <option key={n} value={n}>{n}</option>)}</select></div>
            <button className="primary-button" onClick={createRoom}><span>{t.create}</span><ArrowRight size={18}/></button>
            <div className="or-divider"><span>{lang === "ar" ? "أو" : "OR"}</span></div>
            <label>{t.code}</label><div className="join-row"><input value={codeInput} maxLength={5} onChange={e => setCodeInput(e.target.value.toUpperCase())} placeholder={t.codePlaceholder}/><button onClick={joinRoom}>{t.join}</button></div>
            {error && <div className="error-message">{error}</div>}
          </div>
          <div className="hero-orb"><div className="orb-ring ring-a"/><div className="orb-ring ring-b"/><div className="orb-core"><Brain size={74}/><span>THINK<br/>BEYOND</span></div><div className="orbit-dot dot-a"/><div className="orbit-dot dot-b"/><div className="orbit-dot dot-c"/></div>
          <div className="landing-foot"><span>LOGIC · MEMORY · CREATIVITY · SPEED</span><span>01 / THINK DIFFERENT</span></div>
        </section>
      ) : (
        <section className="game-layout">
          <div className="game-topline"><div><span className="eyebrow"><span className="status-dot"/> {state?.status === "lobby" ? t.waiting : state?.status === "finished" ? t.results : t.connection}</span><h1>{lang === "ar" ? "غرفة التحدي" : "Challenge room"} <span className="room-code">{room}</span></h1></div><button className="ghost-button" onClick={leave}>{t.leave}</button></div>
          <div className="game-columns">
            <aside className="players-panel">
              <div className="panel-title"><Users size={17}/><b>{t.players}</b><span>{state?.players?.length || 0}/12</span></div>
              {state?.players?.map((p, i) => <div className={`player-line ${p.id === playerId ? "you" : ""}`} key={p.id}><div className="player-avatar">{p.name.slice(0,1).toUpperCase()}</div><div className="player-info"><b>{p.name} {p.id === playerId ? (lang === "ar" ? "(أنت)" : "(you)") : ""}</b><small>{p.is_host ? (lang === "ar" ? "منشئ الغرفة" : "Host") : p.answered ? (lang === "ar" ? "أجاب" : "Answered") : (lang === "ar" ? "بانتظار الإجابة" : "Thinking...")}</small></div><strong>{p.score}</strong>{p.is_host && <Crown className="crown" size={14}/>}</div>)}
              <div className="share-box"><small>{t.share}</small><div><strong>{room}</strong><button onClick={copyCode}><Copy size={14}/>{copied ? t.copied : t.copy}</button></div></div>
            </aside>
            <section className="challenge-panel">
              {state?.status === "lobby" && <div className="lobby-state"><div className="lobby-art"><Brain size={58}/><div className="pulse-ring"/></div><span className="eyebrow">{lang === "ar" ? "استعد للتفكير" : "GET READY TO THINK"}</span><h2>{lang === "ar" ? "هل أنت مستعد للتحدي؟" : "Ready for the challenge?"}</h2><p>{lang === "ar" ? "شارك رمز الغرفة مع أصدقائك. تبدأ المنافسة عندما يضغط المضيف على زر البدء." : "Share the room code with friends. The host starts when everyone is ready."}</p>{isHost ? <button className="primary-button start-button" onClick={startGame}>{t.start}<Zap size={18}/></button> : <div className="waiting-note"><span className="spinner"/> {lang === "ar" ? "بانتظار المضيف لبدء اللعبة..." : "Waiting for the host to start..."}</div>}</div>}
              {state?.status === "playing" && state.question && <div className="question-state">
                <div className="question-meta"><span className="category-chip">{category}</span><span className="difficulty">{t.difficulties[state.question.difficulty]}</span><span className="round-label">{t.round} {state.round} {t.of} {state.total_rounds}</span></div>
                <div className="timer-row"><div className="timer-track"><div style={{width: `${seconds / 25 * 100}%`}}/></div><span><Timer size={15}/>{seconds}s</span></div>
                <h2>{state.question.question[lang]}</h2>
                <p className="choose-label">{t.choose}</p>
                <div className="answers-grid">{state.question.options[lang].map((option, i) => <button key={i} disabled={selected !== null || me?.answered} className={`answer-option ${selected === i ? "selected" : ""}`} onClick={() => answer(i)}><span className="option-letter">{String.fromCharCode(65+i)}</span><span>{option}</span>{selected === i && <CheckCircle2 size={18}/>}</button>)}</div>
                <div className="answer-status">{me?.answered ? <><CheckCircle2 size={16}/> {lang === "ar" ? "تم تسجيل إجابتك" : "Your answer is locked in"}</> : <><span className="spinner"/> {t.waitingAnswers} ({state.answered_count}/{state.players.length})</>}</div>
                {myResult && <div className={`result-explain ${myResult.correct ? "good" : "bad"}`}><div>{myResult.correct ? <CheckCircle2/> : <XCircle/>}<b>{myResult.correct ? t.correct : t.wrong}</b></div><p>{t.explanation}: {myResult.explanation[lang]}</p></div>}
                {isHost && allAnswered && <button className="primary-button next-button" onClick={nextRound}>{state.round === state.total_rounds ? t.finish : t.next}<ArrowRight size={18}/></button>}
              </div>}
              {state?.status === "finished" && <div className="results-state"><div className="trophy-icon"><Trophy size={44}/></div><span className="eyebrow">{t.results}</span><h2>{t.winner}: {state.players[0]?.name}</h2><div className="final-list">{state.players.map((p,i)=><div className="final-player" key={p.id}><span className="rank">{i+1}</span><b>{p.name}</b><strong>{p.score} <small>{t.score}</small></strong></div>)}</div><button className="primary-button" onClick={leave}>{t.playAgain}<RotateCcw size={17}/></button></div>}
              {error && <div className="error-message">{error}</div>}
            </section>
          </div>
          <div className="game-footer"><span>MIND ARENA / LIVE MATCH</span><span>{lang === "ar" ? "فكّر بذكاء. العب بشغف." : "THINK SMART. PLAY BOLD."}</span></div>
        </section>
      )}
    </main>
  );
}

export default App;
