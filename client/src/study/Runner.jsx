import React,{useEffect,useRef,useState} from 'react';
import {start,update} from './store.js';
import {answerDiff} from './model.js';
import {StudyHistory} from './StudyHistory.jsx';
export const Button=({primary=false,children,...p})=><button type="button" className={'btn study-button'+(primary?' study-primary':'')} {...p}>{children}</button>;
export const Link=({to,children,...p})=><a className="btn study-button" href={'#'+to} {...p}>{children}</a>;
let cancelVoiceWait;

export function speak(text, accent, rate = 1, onError = () => {}) {
  cancelVoiceWait?.();
  const synthesis = window.speechSynthesis;
  if (!synthesis || !window.SpeechSynthesisUtterance) {
    onError('Thiết bị chưa hỗ trợ giọng đọc.');
    return;
  }
  const language = accent === 'Anh-Anh' ? 'en-GB' : 'en-US';
  const utterance = new SpeechSynthesisUtterance(text);
  utterance.lang = language;
  utterance.rate = rate;
  const unavailable = () => onError('Không phát được giọng đọc trên thiết bị này.');
  utterance.onerror = event => {
    if (!['interrupted', 'canceled'].includes(event.error)) unavailable();
  };
  const play = voices => {
    cancelVoiceWait?.();
    const voice = voices.find(item => item.lang.toLowerCase() === language.toLowerCase()) ??
      voices.find(item => /^en(?:-|$)/i.test(item.lang));
    if (voice) {
      utterance.voice = voice;
      utterance.lang = voice.lang;
    }
    try { synthesis.speak(utterance); }
    catch { unavailable(); }
  };
  synthesis.cancel();
  const voices = synthesis.getVoices();
  if (voices.length) {
    play(voices);
    return;
  }
  const ready = () => {
    const loaded = synthesis.getVoices();
    if (loaded.length) play(loaded);
  };
  const timeout = window.setTimeout(() => play(synthesis.getVoices()), 450);
  cancelVoiceWait = () => {
    window.clearTimeout(timeout);
    synthesis.removeEventListener('voiceschanged', ready);
    cancelVoiceWait = undefined;
  };
  synthesis.addEventListener('voiceschanged', ready);
}
export function AudioButton({text,data,notify,children='🔊 Nghe mẫu',rate=1}){return <Button onClick={()=>speak(text,data.accent,rate,notify)}>{children}</Button>}
export function Recorder(){const [recording,R]=useState(false),[url,U]=useState(''),[message,M]=useState(''),[busy,B]=useState(false);const ref=useRef({mounted:true,stream:null,rec:null,url:'',timer:null});useEffect(()=>{ref.current.mounted=true;return()=>{const a=ref.current;a.mounted=false;clearTimeout(a.timer);if(a.rec&&a.rec.state!=='inactive')a.rec.stop();a.stream?.getTracks().forEach(t=>t.stop());if(a.url)URL.revokeObjectURL(a.url)}},[]);async function begin(){if(busy||recording)return;B(true);try{if(!navigator.mediaDevices?.getUserMedia||!window.MediaRecorder)throw Error();const stream=await navigator.mediaDevices.getUserMedia({audio:true});const a=ref.current;if(!a.mounted){stream.getTracks().forEach(t=>t.stop());return}a.stream=stream;const rec=new MediaRecorder(stream),chunks=[];a.rec=rec;rec.ondataavailable=e=>{if(e.data.size)chunks.push(e.data)};rec.onstop=()=>{clearTimeout(a.timer);stream.getTracks().forEach(t=>t.stop());if(!a.mounted)return;if(a.url)URL.revokeObjectURL(a.url);a.url=URL.createObjectURL(new Blob(chunks,{type:rec.mimeType||'audio/webm'}));U(a.url);R(false);M('Nghe lại để tự đối chiếu với mẫu.')};rec.start();R(true);M('Đang ghi âm (tối đa 30 giây)…');a.timer=setTimeout(()=>{if(rec.state!=='inactive')rec.stop()},30000)}catch{ref.current.stream?.getTracks().forEach(t=>t.stop());M('Không có quyền micro hoặc trình duyệt không hỗ trợ. Bạn vẫn có thể nghe và tự nhại.')}finally{if(ref.current.mounted)B(false)}}return <div className="study-record"><div className="study-actions"><Button disabled={recording||busy} onClick={begin}>🎙 {url?'Thu lại':'Thu âm'}</Button><Button disabled={!recording} onClick={()=>ref.current.rec?.state==='recording'&&ref.current.rec.stop()}>Dừng</Button></div>{message&&<small role="status">{message}</small>}{url&&<audio controls src={url}/>}<small>Âm thanh chỉ tồn tại trong phiên mở này; không chấm phát âm tự động.</small></div>}
export function Runner({activity,ctx,back,onPlay,onComplete}){
 const {data,patch,notify,openDictionary,refresh}=ctx;
 const history=data.sessions||[];
 const sameActivity=entry=>entry.activityId===activity.id&&entry.mode===activity.mode;
 const [s,S]=useState(null),[error,E]=useState(''),[flip,F]=useState(false),[rate,Rate]=useState(1);
 const [answer,A]=useState(''),[busy,B]=useState(false);
 const [intent,I]=useState(()=>history.find(entry=>sameActivity(entry)&&entry.status==='InProgress')?.intent??'Study');
 const pending=useRef(false);
 const sessionRef=useRef(null);
 const draftWrite=useRef(Promise.resolve());
 const active=history.find(x=>sameActivity(x)&&x.intent===intent&&x.status==='InProgress');
 const item=s?.items[s.index],graded=item&&s.answers[item.id],r=s?.result;
 const expected=item?.type==='choice'?item.correct:item?.accepted?.[0];
 const draftKey=item&&('estudy:study-draft:'+data.id+':'+s.id+':'+item.id);

 useEffect(()=>{
   if(!item)return;
   A(sessionStorage.getItem(draftKey)??s.drafts[item.id]??'');
   F(false);
 },[draftKey]);

 async function request(act){
   if(pending.current)return null;
   pending.current=true;B(true);E('');
   try{await draftWrite.current;return await act()}catch(e){
     E(e.message);
     if(e.code==='academic.session_changed'){show(null);await refresh().catch(()=>{})}
     return null;
   }
   finally{pending.current=false;B(false)}
 }
 function show(session){sessionRef.current=session;S(session)}
 async function write(session,action,p={}){
   const input={...p,expectedRevision:session.revision};
   const key=JSON.stringify([session.id,action,input]);
   const storageKey='estudy:study-request:'+data.id+':'+session.id;
   const saved=JSON.parse(sessionStorage.getItem(storageKey)||'null');
   const requestKey=saved?.key===key?saved.requestKey:crypto.randomUUID();
   sessionStorage.setItem(storageKey,JSON.stringify({key,requestKey}));
   const result=await update(data.id,session.id,action,{...input,requestKey});
   sessionStorage.removeItem(storageKey);
   return result;
 }
 function begin(resume=true,retrySessionId){
   return request(async()=>{
     let session=await start(data.id,activity,intent,resume,retrySessionId);
     if(session.pausedAt)session=(await write(session,'resume')).session;
     show(session);
     await refresh();
   });
 }
 function command(action,p={}){
   return request(async()=>{
     const out=await write(sessionRef.current,action,p);
     show(out.session);
     if(action==='answer'||action==='answer-next'){
       sessionStorage.removeItem(draftKey);
       if(item.type==='rating')await refresh();
     }
     if(out.session.status==='Completed'){
       await refresh();
       notify(out.xpGranted?'Hoàn thành · +'+out.xpGranted+' XP':'Đã lưu kết quả');
       onComplete?.(out.session);
     }
     return out;
   });
 }
 function draft(value){A(value);sessionStorage.setItem(draftKey,value)}
 function saveDraft(){
   if(!item||graded||pending.current||answer===(s.drafts[item.id]??'')||s.pausedAt)return;
   draftWrite.current=draftWrite.current.then(async()=>{
     const out=await write(sessionRef.current,'draft',{itemId:item.id,value:answer});
     show(out.session);
   }).catch(e=>E(e.message));
 }
 function pause(){
   return request(async()=>{
     await write(sessionRef.current,'pause',graded?{}:{itemId:item.id,value:answer});
     await refresh();
     show(null);
   });
 }
 function play(){if(onPlay&&item.cue!==null&&item.cue!==undefined)onPlay(item.cue,rate);else if(item.audio)speak(item.audio,data.accent,rate,notify)}
 function submit(value,skip=false){
   if(!item||graded||busy)return;
   return command(s.intent==='Test'?'answer-next':'answer',{itemId:item.id,value,skip});
 }
 function next(){
   if(!graded)return;
   const missing=s.items.findIndex((i,n)=>n>s.index&&!s.answers[i.id]);
   const other=s.items.findIndex(i=>!s.answers[i.id]);
   return missing>=0||other>=0?command('move',{index:missing>=0?missing:other}):command('finish');
 }
 const errorView=error&&<p role="alert" className="study-error">{error}</p>;
 const submitLabel=graded?'Tiếp tục →':s?.intent==='Test'?(r.answered===r.totalItems-1?'Nộp bài':'Tiếp tục →'):'Kiểm tra';
 if(!activity.items.length&&!active&&!s)return <p className="study-empty">Chưa có học liệu phù hợp. Hãy chọn bài khác.</p>;
 if(!s)return <><section className="study-card study-setup"><div className="study-between"><div><span className="study-kicker">PHIÊN LUYỆN TẬP</span><h2>{activity.title}</h2><p className="muted">{active?.items.length||activity.items.length} mục · {activity.level||'Luyện tập cá nhân'} · Lưu tự động theo tài khoản</p></div><div className="study-actions">{activity.mode!=='review'&&<label>Hình thức <select value={intent} disabled={busy} onChange={e=>I(e.target.value)}><option value="Study">Học</option><option value="Practice">Luyện tập</option>{activity.mode!=='copy'&&activity.items.some(i=>i.type==='choice'||i.type==='text')&&<option value="Test">Kiểm tra</option>}</select></label>}<Button primary disabled={busy} onClick={()=>begin()}>{active?'Tiếp tục phiên đang học':'Bắt đầu luyện →'}</Button></div></div>{active&&<p>Đã trả lời {Object.keys(active.answers).length}/{active.items.length}. <Button disabled={busy} onClick={()=>{if(confirm('Dừng phiên cũ và bắt đầu lại?'))request(async()=>{await write(active,'abandon');show(await start(data.id,activity,intent,false));await refresh()})}}>Bắt đầu lại</Button></p>}{errorView}</section><StudyHistory accountId={data.id} activity={activity.id} mode={activity.mode} hideWhenEmpty/></>;
 if(s.status==='Abandoned')return <section className="study-card"><p>Phiên đã dừng.</p><Button onClick={()=>S(null)}>Về thiết lập</Button></section>;
 if(s.status==='Completed')return <section className="study-card study-result"><span className="study-kicker">ĐÃ LƯU KẾT QUẢ</span><h2>{s.result.percent===null?'Bạn đã hoàn thành!':s.result.percent+'% chính xác'}</h2><p>{s.result.percent===null?`${s.result.answered} mục tự xác nhận/ôn nhớ, không tính điểm tự động.`:`${s.result.earned}/${s.result.total} câu đúng không dùng đáp án hỗ trợ · ${s.result.assisted} câu có hỗ trợ`}</p><div className="study-actions"><Button primary onClick={()=>{S(null)}}>Luyện lại</Button>{s.result.missedIds.length>0&&!s.isRetry&&<Button disabled={busy} onClick={()=>begin(false,s.id)}>Ôn {s.result.missedIds.length} câu sai/hỗ trợ</Button>}{back&&<Link to={back}>Về danh sách</Link>}</div>{errorView}<h3>Chi tiết từng câu</h3>{s.items.map(i=><details key={i.id} className="study-review"><summary>{s.answers[i.id]?.earned===1?'✓':s.answers[i.id]?.earned===0?'○':'•'} {i.prompt}</summary><p>Bạn trả lời: {s.answers[i.id]?.value||'(Bỏ qua)'}</p>{i.reference&&<p>{i.reference}</p>}{i.correct&&<p>Đáp án: {i.correct}</p>}{i.accepted&&<p>Đáp án tham chiếu: {i.accepted.join(' / ')}</p>}{i.explanation&&<small>{i.explanation}</small>}</details>)}</section>;
 const hint=Boolean(s.hints[item.id]),showCard=(item.type==='confirm'||item.type==='rating')&&item.back;
 return <section className="study-card study-runner"><div className="study-between"><div><span className="study-kicker">{activity.title}</span><h2>Câu {s.index+1}/{s.items.length}</h2></div><span className="study-tag">{r.answered}/{r.totalItems} đã làm{r.percent!==null?' · '+r.earned+' đúng':''}</span></div><div className="study-progress" role="progressbar" aria-label="Câu đã làm" aria-valuenow={r.answered} aria-valuemax={r.totalItems}><i style={{width:r.answered/r.totalItems*100+'%'}}/></div><div className="study-index" role="group" aria-label="Chọn câu">{s.items.map((i,n)=><button key={i.id} aria-label={'Câu '+(n+1)} aria-current={n===s.index?'step':undefined} className={(n===s.index?'current ':'')+(s.answers[i.id]?'answered':'')} onClick={()=>command('move',{index:n})}>{n+1}</button>)}</div><div className="study-prompt" key={item.id}><h3>{item.prompt}</h3>{item.ipa&&<p>{item.ipa}</p>}{item.audio&&<div className="study-actions"><Button onClick={play}>🔊 {onPlay&&item.cue!=null?'Phát đoạn video':'Nghe mẫu'}</Button><label className="study-rate">Tốc độ <select value={rate} onChange={e=>Rate(Number(e.target.value))}><option value={0.75}>0.75×</option><option value={1}>1×</option><option value={1.25}>1.25×</option></select></label></div>}{showCard&&<button className="study-flash" onClick={()=>F(!flip)}>{flip?item.back:'Chạm để lật thẻ'}<small>{flip?item.translation:'Nhớ nghĩa trước khi lật'}</small></button>}{item.record&&<Recorder key={item.id}/>}</div>
 {item.type==='text'&&<form onSubmit={e=>{e.preventDefault();if(graded)next();else submit(answer)}}><label className="study-label">Đáp án của bạn<textarea rows={3} aria-label="Đáp án của bạn" value={graded?.value??answer} disabled={!!graded} placeholder="Nhập câu hoặc từ tiếng Anh…" maxLength={2000} onChange={e=>draft(e.target.value)} onBlur={saveDraft}/></label><div className="study-actions">{!graded&&<>{s.intent!=='Test'&&<Button onClick={()=>command('hint',{itemId:item.id})} disabled={hint||busy}>Hiện đáp án hỗ trợ</Button>}<Button onClick={()=>submit('',true)}>Bỏ qua</Button></>}<button type="submit" className="btn study-button study-primary" disabled={busy||(!graded&&!answer.trim())}>{submitLabel}</button></div>{hint&&!graded&&<p className="study-hint">{expected} · Câu dùng hỗ trợ không tính điểm đúng.</p>}</form>}
 {item.type==='choice'&&<><div className="study-choices">{item.options.map(o=><button key={o} aria-pressed={(graded?.value ?? answer) === o} className={(graded&&s.intent!=='Test'&&o===item.correct?'good ':'')+(graded&&s.intent!=='Test'&&o===graded.value&&o!==item.correct?'bad ':'')+(!graded&&answer===o?'chosen':'')} disabled={!!graded} onClick={()=>draft(o)}>{o}</button>)}</div><div className="study-actions">{!graded&&<Button onClick={()=>submit('',true)}>Bỏ qua</Button>}<Button primary disabled={busy||(!graded&&!answer)} onClick={()=>graded?next():submit(answer)}>{submitLabel}</Button></div></>}
 {item.type==='confirm'&&<Button primary disabled={showCard&&!flip&&!graded} onClick={()=>graded?next():submit('confirmed')}>{graded?'Tiếp tục →':'Đã học / đã luyện'}</Button>}{item.type==='rating'&&<><p className="muted">Tự đánh giá mức độ nhớ; không phải điểm thi.</p><div className="study-actions">{graded?<Button primary onClick={next}>Tiếp tục →</Button>:[['Again','Quên · 10 phút'],['Hard','Khó'],['Good','Nhớ'],['Easy','Dễ']].map(([v,l])=><Button key={v} disabled={!flip} onClick={()=>submit(v)}>{l}</Button>)}</div></>}
 {item.word&&s.intent!=='Test'&&<div className="study-actions"><Button onClick={()=>openDictionary(item.word)}>Tra từ</Button><Button onClick={()=>{patch(d=>({saved:[...new Set([...d.saved,item.word])]})).then(()=>notify('Đã lưu từ')).catch(()=>{})}} disabled={data.saved.includes(item.word)}>{data.saved.includes(item.word)?'✓ Đã lưu':'☆ Lưu từ'}</Button></div>}
 {graded&&s.intent!=='Test'&&<div className={'study-feedback '+(graded.earned===1?'good':graded.earned===0?'bad':'neutral')} role="status"><b>{graded.correct===null?'Đã ghi nhận':graded.earned===1?'Chính xác!':graded.assisted?'Đã dùng hỗ trợ · không tính điểm':graded.skipped?'Đã bỏ qua':'Chưa khớp đáp án'}</b>{expected&&<p>Đáp án: {expected}</p>}{item.type==='text'&&!graded.correct&&graded.value&&<div className="study-diff">{answerDiff(graded.value,expected).map((x,n)=><span key={n} className={x.kind}>{x.text}</span>)}</div>}{item.translation&&<p>{item.translation}</p>}{item.explanation&&<small>{item.explanation}</small>}{item.type==='rating'&&<p>Lần ôn tiếp: {data.srs?.[item.word]?.due||'—'}</p>}</div>}{errorView}<div className="study-bottom"><Button disabled={busy} onClick={pause}>← Tạm dừng</Button><Button disabled={s.index===0} onClick={()=>command('move',{index:s.index-1})}>Câu trước</Button></div></section>
}
