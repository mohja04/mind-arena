import React,{useEffect,useRef,useState} from "react";
import {Skull,Users,Copy,Globe2,Moon,Sun,Vote,Shield,HeartPulse,Eye,Crown,LogOut,Swords,Mic,MicOff,Volume2,VolumeX,Hand,Radio} from "lucide-react";
const API=import.meta.env.VITE_API_URL||"http://localhost:8000";
const roles={mafia:["مافيا","Mafia",Skull,"اختر ضحية ليلاً دون كشف هويتك.","Choose a victim at night."],doctor:["طبيب","Doctor",HeartPulse,"احمِ لاعباً من هجوم المافيا.","Protect one player."],detective:["محقق","Detective",Eye,"تحرَّ عن لاعب كل ليلة.","Investigate one player."],citizen:["مواطن","Citizen",Shield,"ناقش وصوّت لكشف المافيا.","Discuss and vote out mafia."]};
export default function App(){
const [ar,setAr]=useState(true),[mode,setMode]=useState("choose"),[name,N]=useState(""),[code,C]=useState(""),[room,R]=useState(""),[pid,P]=useState(""),[s,S]=useState(null),[secret,Q]=useState(null),[result,Z]=useState(null),[target,T]=useState(""),[err,E]=useState(""),[copied,K]=useState(false);const ws=useRef(null),peers=useRef(new Map()),localStream=useRef(null),lastStatus=useRef("lobby");const [micOn,setMicOn]=useState(false),[speakerOn,setSpeakerOn]=useState(true),[remoteStreams,setRemoteStreams]=useState({}),[dealing,setDealing]=useState(false);const me=s?.players?.find(x=>x.id===pid),role=secret?.role,info=roles[role],phase=s?.phase,alive=s?.players?.filter(x=>x.alive)||[],host=me?.is_host,acted=me?.has_acted;
const say=(a,b)=>ar?a:b;
async function req(path,body){let r=await fetch(API+path,{method:body?"POST":"GET",headers:body?{"Content-Type":"application/json"}:{},body:body?JSON.stringify(body):undefined}),d=await r.json();if(!r.ok)throw Error(d.detail||"ERROR");return d}
function enter(d){R(d.code);P(d.player_id);S(d.state);lastStatus.current=d.state.status;if(d.state.status==="playing"){setDealing(true);setTimeout(()=>setDealing(false),2800)}Q(null);E("")}
function applyState(st){if(lastStatus.current==="lobby"&&st.status==="playing"){setDealing(true);setTimeout(()=>setDealing(false),2800)}lastStatus.current=st.status;S(st);syncVoicePeers(st)}
function signal(to,signal){if(ws.current?.readyState===1)ws.current.send(JSON.stringify({type:"voice_signal",to,signal}))}
function ensurePeer(peerId){
 if(peers.current.has(peerId))return peers.current.get(peerId);
 const pc=new RTCPeerConnection({iceServers:[{urls:"stun:stun.l.google.com:19302"},{urls:"stun:stun1.l.google.com:19302"}]});
 const transceiver=pc.addTransceiver("audio",{direction:"sendrecv"});
 if(localStream.current?.getAudioTracks()[0])transceiver.sender.replaceTrack(localStream.current.getAudioTracks()[0]);
 pc.onicecandidate=e=>{if(e.candidate)signal(peerId,{candidate:e.candidate})};
 pc.ontrack=e=>{if(e.streams[0])setRemoteStreams(prev=>({...prev,[peerId]:e.streams[0]}))};
 pc.onnegotiationneeded=async()=>{if(pid<peerId&&pc.signalingState==="stable"){try{const offer=await pc.createOffer();await pc.setLocalDescription(offer);signal(peerId,{description:pc.localDescription})}catch(e){console.warn("voice negotiation",e)}}};
 pc.onconnectionstatechange=()=>{if(["failed","closed"].includes(pc.connectionState)){setRemoteStreams(prev=>{const n={...prev};delete n[peerId];return n})}};
 peers.current.set(peerId,pc);return pc
}
function syncVoicePeers(st){if(!pid||!ws.current||ws.current.readyState!==1)return;(st.players||[]).filter(p=>p.id!==pid&&p.alive&&!p.is_bot).forEach(p=>{const pc=ensurePeer(p.id);if(pid<p.id&&pc.signalingState==="stable"&&!pc.localDescription){pc.createOffer().then(o=>pc.setLocalDescription(o)).then(()=>signal(p.id,{description:pc.localDescription})).catch(()=>{})}})}
async function handleSignal(from,signalData){const pc=ensurePeer(from);try{if(signalData.description){await pc.setRemoteDescription(signalData.description);if(signalData.description.type==="offer"){const answer=await pc.createAnswer();await pc.setLocalDescription(answer);signal(from,{description:pc.localDescription})}}else if(signalData.candidate){await pc.addIceCandidate(signalData.candidate)}}catch(e){console.warn("voice signal",e)}}
async function toggleMic(){try{if(micOn){localStream.current?.getTracks().forEach(t=>t.stop());localStream.current=null;for(const pc of peers.current.values()){const tr=pc.getTransceivers().find(x=>x.receiver.track.kind==="audio")?.sender;if(tr)await tr.replaceTrack(null)}setMicOn(false);if(ws.current?.readyState===1)ws.current.send(JSON.stringify({type:"set_mic",enabled:false}));return}
 const stream=await navigator.mediaDevices.getUserMedia({audio:{echoCancellation:true,noiseSuppression:true,autoGainControl:true},video:false});localStream.current=stream;for(const pc of peers.current.values()){const tr=pc.getTransceivers().find(x=>x.receiver.track.kind==="audio")?.sender;if(tr)await tr.replaceTrack(stream.getAudioTracks()[0])}setMicOn(true);if(ws.current?.readyState===1)ws.current.send(JSON.stringify({type:"set_mic",enabled:true}))
 }catch(e){E(say("تعذر تشغيل المايك. تأكد من صلاحية الميكروفون واتصال HTTPS.","Microphone unavailable. Check browser permission and HTTPS."))}}
function toggleHand(){const raised=!me?.hand_raised;if(ws.current?.readyState===1)ws.current.send(JSON.stringify({type:"set_hand",raised}))}
function closeVoice(){for(const pc of peers.current.values())pc.close();peers.current.clear();localStream.current?.getTracks().forEach(t=>t.stop());localStream.current=null;setRemoteStreams({});setMicOn(false)}
async function create(){try{if(!name.trim())throw Error("اكتب اسمك");enter(await req("/api/rooms",{name:name.trim()}))}catch(e){E(e.message)}}
async function createBot(){try{if(!name.trim())throw Error("اكتب اسمك أولاً");enter(await req("/api/rooms/bot",{name:name.trim()}))}catch(e){E(e.message)}}
async function join(){try{if(!name.trim()||!code.trim())throw Error("أدخل الاسم والرمز");enter(await req("/api/rooms/join",{name:name.trim(),code:code.toUpperCase()}))}catch(e){E(e.message)}}
useEffect(()=>{if(!room||!pid)return;let active=true,retry,sock;function connect(){sock=new WebSocket(API.replace(/^http/,"ws")+"/ws/"+room+"/"+pid);ws.current=sock;sock.onmessage=e=>{let m=JSON.parse(e.data);if(m.type==="state")applyState(m.state);if(m.type==="private")Q(m.private);if(m.type==="private_result")Z(m.result);if(m.type==="voice_signal")handleSignal(m.from,m.signal);if(m.type==="error")E(m.message)};sock.onclose=()=>{if(active)retry=setTimeout(connect,1500)}}connect();return()=>{active=false;clearTimeout(retry);sock?.close();closeVoice()}},[room,pid]);
async function start(){try{await req("/api/rooms/"+room+"/start",{player_id:pid})}catch(e){E(e.message)}}
async function advance(){try{await req("/api/rooms/"+room+"/advance",{player_id:pid});T("");Z(null)}catch(e){E(e.message)}}
function send(type,id){if(ws.current?.readyState===1){ws.current.send(JSON.stringify({type,target_id:id}));T("");E("")}}
async function copy(){try{await navigator.clipboard.writeText(room);K(true);setTimeout(()=>K(false),1300)}catch{E("انسخ الرمز يدوياً")}}
function leave(){closeVoice();ws.current?.close();R("");P("");S(null);Q(null);Z(null);E("")}
const phaseName={lobby:say("الردهة","Lobby"),night:say("الليل","Night"),day:say("النهار","Day"),voting:say("التصويت","Voting"),finished:say("انتهت اللعبة","Game over")};
const candidates=alive.filter(x=>x.id!==pid),actionable=["mafia","doctor","detective"].includes(role),Role=info?info[2]:Shield;
return <main className="app" dir={ar?"rtl":"ltr"}>
<header className="top"><div className="brand"><Skull/> MAFIA <b>ARENA</b><small>THE CITY NEVER SLEEPS</small></div><div><span className="live">● LIVE CITY</span><button className="lang" onClick={()=>setAr(!ar)}><Globe2 size={15}/>{ar?"English":"العربية"}</button></div></header>
{!room?<section className="landing"><div className="hero"><small>✦ SOCIAL DEDUCTION • LIVE MULTIPLAYER</small><h1>{say(<>في هذه المدينة،<br/><em>لا تثق بأحد.</em></>,<>In this city,<br/><em>trust no one.</em></>)}</h1><p>{say("ليلتك تخفي الحقيقة... ونهارك يكشف الخائن.","The night hides the truth. The day reveals the traitor.")}</p><div className="facts">♟ 5–15 {say("لاعباً","PLAYERS")}　 ◐ {say("ليل ونهار","NIGHT & DAY")}　 ⚔ {say("خداع وتحقيق","BLUFF & DEDUCE")}</div><blockquote>{say("الحقيقة لا تموت... لكنها قد تُدفن.","Truth never dies. It just gets buried.")}</blockquote></div><div className="entry mode-entry">
<small>✦ CHOOSE YOUR GAME MODE</small>
<h2>{say("كيف تحب تلعب؟","How do you want to play?")}</h2>
{mode==="choose"?<div className="mode-options">
<button className="mode-card" onClick={()=>setMode("bot")}><span className="mode-icon"><Skull/></span><b>{say("اللعب مع بوت","Play with bots")}</b><small>{say("ابدأ فوراً ضد 4 لاعبين آليين","Start instantly against 4 AI players")}</small><i>↗</i></button>
<button className="mode-card" onClick={()=>setMode("rooms")}><span className="mode-icon"><Users/></span><b>{say("اللعب من خلال الرومات","Play in rooms")}</b><small>{say("أنشئ روم وادعُ أصحابك أو انضم برمز","Create a room or join friends with a code")}</small><i>↗</i></button>
</div>:<>
<button className="back-mode" onClick={()=>{setMode("choose");E("")}}>← {say("رجوع لاختيار طريقة اللعب","Back to game modes")}</button>
<label>{say("اسمك المستعار","Your alias")}</label>
<input value={name} onChange={e=>N(e.target.value)} maxLength={24} placeholder={say("اكتب اسمك","Choose an alias")}/>
{mode==="bot"?<><div className="mode-note">{say("أربعة بوتات بأدوار سرية. تبدأ اللعبة مباشرة بدون انتظار لاعبين.","Four AI opponents with secret roles. The game starts immediately.")}</div><button className="primary" onClick={createBot}>{say("ابدأ اللعب مع البوتات","Start vs Bots")} <Swords/></button></>:<>
<button className="primary" onClick={create}>{say("أنشئ روم جديد","Create a room")} ↗</button>
<div className="or">{say("أو انضم إلى روم موجود","OR JOIN AN EXISTING ROOM")}</div>
<label>{say("رمز الروم","Room code")}</label>
<div className="join"><input value={code} onChange={e=>C(e.target.value.toUpperCase())} maxLength={5} placeholder="A7K2Q"/><button onClick={join}>{say("انضم للروم","Join room")}</button></div>
<small className="mode-hint">5–15 {say("لاعباً • مافيا وطبيب ومحقق ومواطنون","players • Mafia, doctor, detective & citizens")}</small>
</>}
</>}
{err&&<p className="error">{err}</p>}
</div><footer>MAFIA ARENA / EST. 2026</footer></section>:
<section className="game"><div className="gamehead"><div><small>{phaseName[phase]}</small><h1>{say("المدينة","CITY")} <b>{room}</b></h1></div><div className="game-tools"><button className={micOn?"tool-on":"tool-off"} onClick={toggleMic}>{micOn?<Mic size={16}/>:<MicOff size={16}/>} {micOn?say("المايك مفتوح","Mic on"):say("تشغيل المايك","Enable mic")}</button><button onClick={()=>setSpeakerOn(!speakerOn)}>{speakerOn?<Volume2 size={16}/>:<VolumeX size={16}/>} {speakerOn?say("الصوت يعمل","Sound on"):say("كتم الصوت","Mute audio")}</button><button className={me?.hand_raised?"tool-on":""} onClick={toggleHand}><Hand size={15}/>{say("رفع اليد","Raise hand")}</button><button onClick={leave}><LogOut size={15}/>{say("مغادرة","Leave")}</button></div></div><div className="layout"><section className="council-wrap"><div className="council-heading"><div><small>{say("المجلس","THE COUNCIL")}</small><h2>{say("اجتماع المدينة","CITY ASSEMBLY")}</h2></div><span className="council-live"><i></i>{say("مباشر","LIVE")}</span></div><div className="council-stage"><div className="council">
<div className="council-table"><div className="table-emblem"><Skull size={30}/></div><b>{say("مجلس المدينة","THE TOWN")}</b><small>{say("لا تثق بأحد","TRUST NO ONE")}</small><span>{say("الجولة","ROUND")} {s?.round||1}</span></div>
{s?.players?.map((p,index)=>{const angle=(index*360/Math.max(s.players.length,1));return <div className={"seat "+(!p.alive?"seat-dead ":"")+(p.revealed_role==="mafia"?"seat-mafia":"")} style={{"--angle":angle+"deg"}} key={p.id}>
<div className={"cartoon-avatar "+(p.revealed_role==="mafia"?"mafia-avatar":"")+(p.alive?"":" eliminated-avatar")}>{p.revealed_role==="mafia"?<><span className="leather-hood"></span><span className="mafia-face">◉</span><span className="leather-coat"></span></>:<span className={"citizen-face face-"+(index%6)}>{["👨🏻","👩🏽","🧑🏼","👨🏾","👩🏻","🧔🏼"][index%6]}</span>}</div>
<div className="seat-name">{p.name}{p.id===pid?say(" (أنت)"," (you)"):""}</div><div className="seat-status">{p.alive?(p.mic_enabled?<Mic size={12}/>:<MicOff size={12}/>):<span>{say("مُقصى","OUT")}</span>}{p.hand_raised&&p.alive?<Hand size={12} className="raised-hand"/>:null}</div>
</div>})}
</div></div>
<div className="council-legend"><span><Mic size={13}/>{say("المايك مفتوح","Mic on")}</span><span><MicOff size={13}/>{say("المايك مغلق","Mic off")}</span><span><Hand size={13}/>{say("طلب الكلام","Hand raised")}</span><span><span className="legend-hood"></span>{say("مافيا مكشوفة","Mafia revealed")}</span></div>
<div className="voice-footnote"><Radio size={14}/>{say("الصوت المباشر يعمل عبر اتصال WebRTC بين اللاعبين وإشارة الغرفة. للحصول على ثبات كامل لـ 15 لاعباً نحتاج خادم صوت SFU وTURN.","Live voice uses WebRTC peer connections with room-server signaling. A dedicated SFU/TURN service is needed for reliable 15-player scale.")}</div>
</section><section className="play">
{phase==="lobby"&&<div className="center"><Skull size={55}/><h2>{say("المدينة بانتظار سكانها","The city awaits its citizens")}</h2><p>{say("تحتاج اللعبة إلى 5 لاعبين على الأقل.","At least 5 players are required.")}</p>{host?<button className="primary" onClick={start}>{say("ابدأ اللعبة","Start game")} <Swords/></button>:say("بانتظار القائد...","Waiting for host...")}</div>}
{phase!=="lobby"&&phase!=="finished"&&<><div className="phase"><span>{phase==="night"?<Moon/>:phase==="day"?<Sun/>:<Vote/>}</span><div><b>{phaseName[phase]}</b><small>{phase==="night"?say("الأدوار السرية تتحرك الآن.","Secret roles are moving."):phase==="day"?say("استيقظت المدينة. ناقشوا ما حدث.","The city wakes. Discuss."):say("صوّتوا سراً لإقصاء المشتبه به.","Vote secretly to eliminate a suspect.")}</small></div><strong>#{s.round}</strong></div>
{info&&<div className={"role "+role}><Role/><div><small>{say("دورك السري","Your secret role")}</small><h2>{ar?info[0]:info[1]}</h2><p>{ar?info[3]:info[4]}</p></div></div>}
{!me?.alive&&<p className="notice">{say("تم إقصاؤك. يمكنك متابعة اللعبة.","You are eliminated. You can spectate.")}</p>}
{phase==="night"&&me?.alive&&(actionable?<div className="actions"><h3>{say("اختر هدفك","Choose your target")}</h3><div className="targets">{candidates.map(p=><button disabled={acted} className={target===p.id?"chosen":""} key={p.id} onClick={()=>T(p.id)}>{p.name}</button>)}</div>{!acted?<button className="primary" disabled={!target} onClick={()=>send("night_action",target)}>{say("تأكيد الاختيار","Confirm choice")}</button>:<p>{say("تم تسجيل اختيارك، بانتظار بقية الأدوار...","Choice locked. Waiting for others...")}</p>}</div>:<p>{say("ليس لديك إجراء ليلي. انتظر الصباح.","No night action. Wait for sunrise.")}</p>)}
{phase==="day"&&<div className="day"><h3>{say("استيقظت المدينة","The city wakes")}</h3><p>{s.last_event?.[ar?"ar":"en"]}</p><small>{say("ناقشوا الشبهات مع أصدقائكم قبل التصويت.","Discuss suspicions before voting.")}</small></div>}
{phase==="voting"&&me?.alive&&<div className="actions"><h3>{say("من المشتبه به؟","Who do you suspect?")}</h3><div className="targets">{candidates.map(p=><button disabled={acted} className={target===p.id?"chosen":""} key={p.id} onClick={()=>T(p.id)}>{p.name}</button>)}</div>{!acted?<button className="primary" disabled={!target} onClick={()=>send("vote",target)}>{say("تأكيد التصويت","Cast vote")}</button>:<p>{say("تم تسجيل تصويتك.","Your vote is locked.")}</p>}</div>}
{result&&<p className="notice">{say("نتيجة التحقيق: ","Investigation: ")}{result.target_name} — {result.is_mafia?say("من المافيا","is mafia"):say("ليس من المافيا","not mafia")}</p>}<div className="event"><small>{say("آخر الأحداث","LATEST EVENT")}</small><p>{s.last_event?.[ar?"ar":"en"]}</p></div>{host&&<button className="primary" onClick={advance}>{say("إنهاء المرحلة","Close phase")} ↗</button>}</>}
{phase==="finished"&&<div className="center"><Crown size={55}/><h2>{s.winner==="mafia"?say("انتصار المافيا","Mafia wins"):say("انتصار المدينة","The town wins")}</h2><div className="reveals">{s.players.map(p=><p key={p.id}>{p.name} — {roles[s.revealed_roles?.[p.id]]?.[ar?0:1]||"—"}</p>)}</div><button className="primary" onClick={leave}>{say("العودة للرئيسية","Back to home")}</button></div>}
</section></div><footer>MAFIA ARENA <span>THE CITY NEVER SLEEPS</span></footer>{err&&<p className="error">{err}</p>}</section>}
</main>}
