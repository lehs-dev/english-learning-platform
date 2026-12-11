import React,{useEffect,useRef,useState} from 'react';
import {contentDefault as authored} from '../authored.js';
const getContent=()=>authored;
const uid=()=>crypto.randomUUID();
import {packs,typingLessons,videoLessons} from './catalog.js';
import {typingActivity,grammarCatalog,grammarActivity,readingCatalog,readingActivity,translationActivity,vocabActivity,vocabTopics,soundInfo,soundActivity,videoActivity,slug} from './activities.js';
import {rankWords,searchKey,vnDay} from './model.js';
import {Runner,Button,Link,AudioButton} from './Runner.jsx';
import {StudyHistory} from './StudyHistory.jsx';
import { LessonPath, StudyGlyph, StudyHero } from './StudyUI.jsx';
const descriptions={Typing:'Học theo chủ đề, nghe chép hoặc dịch. Mỗi bài có ngân hàng câu riêng.',Vocabulary:'Khám phá từ mới, học thẻ, kiểm tra chính tả và ôn theo lịch SRS.',Grammar:'Nắm quy tắc, xem ví dụ và làm bài đúng chủ điểm.',Pronunciation:'Nghe mẫu, phân biệt âm và thu âm tự đối chiếu.',Reading:'Đọc hiểu, tra từ trong ngữ cảnh và dịch từng câu.',Video:'Xem, nghe, luyện chép chính tả và nhại theo từng đoạn.'};
function Head({title, kind, sub, ...props}) {
  return <StudyHero {...props} title={title} kind={kind} sub={sub || descriptions[kind]}/>;
}
function History({ctx,kind,scope}) {
  return <StudyHistory accountId={ctx.data.id} module={kind} scope={scope}/>;
}
function Stats({ ctx, kind }) {
  const values = ctx.data.moduleStatistics?.[kind];
  const accuracy = values?.total ? Math.round(100 * values.earned / values.total) + '%' : '—';
  return <dl className="study-stats">
    <div><dt>Phiên hoàn thành</dt><dd>{values?.completed ?? 0}</dd></div>
    <div><dt>Phiên đang học</dt><dd>{values?.inProgress ?? 0}</dd></div>
    <div><dt>Đúng không hỗ trợ</dt><dd>{accuracy}</dd></div>
  </dl>;
}
function Empty({back,msg='Không tìm thấy học liệu này.'}){return <section className="study-card study-empty"><h2>{msg}</h2><p>Chọn nội dung đang có trong danh mục để tiếp tục.</p><Link to={back}>← Về danh sách</Link></section>}
function Filter({ query, Q, level, L, levels = ['A1', 'A2', 'B1', 'B2', 'C1', 'C2'], count }) {
  return <div className="study-filter">
    <div className="study-search">
      <svg viewBox="0 0 24 24" width="17" height="17" fill="none" stroke="currentColor" strokeWidth="1.8" aria-hidden="true">
        <circle cx="10.5" cy="10.5" r="5.5"/><path d="m15 15 4.5 4.5" strokeLinecap="round"/>
      </svg>
      <input type="search" aria-label="Tìm học liệu" placeholder="Tìm học liệu…" value={query} onChange={event => Q(event.target.value)}/>
    </div>
    {L && <select aria-label="Trình độ" value={level} onChange={event => L(event.target.value)}>
      <option value="">Mọi trình độ</option>{levels.map(item => <option key={item}>{item}</option>)}
    </select>}
    {(query || level) && <Button onClick={() => { Q(''); L?.(''); }}>Xóa lọc</Button>}
    <small aria-live="polite">{count} kết quả</small>
  </div>;
}
function CardLink({ title, sub, tag, to, icon, kind, feature = false, showArrow = true }) {
  return <a className={'study-tile' + (feature ? ' study-feature-tile' : '')} href={'#' + to}>
    <span className="study-tile-icon" aria-hidden="true">{icon || <StudyGlyph kind={kind}/>}</span>
    <div><b>{title}</b><small>{sub}</small></div>
    {tag && <span className="study-tag">{tag}</span>}
    {showArrow && <span className="study-arrow" aria-hidden="true">→</span>}
  </a>;
}
function useStudyMode(ctx, fallback) {
  const key = 'estudy:study-mode:' + ctx.data.id + ':' + ctx.parts.join('/');
  const [selection, setSelection] = useState(null);
  const mode = selection?.key === key ? selection.mode : sessionStorage.getItem(key) || fallback;
  return [mode, value => {
    sessionStorage.setItem(key, value);
    setSelection({ key, mode: value });
  }];
}
function Modes({ modes, mode, M, disabled, label = 'Chế độ luyện' }) {
  return <div className="study-modes" role="group" aria-label={label}>
    {modes.map(([value, title]) => <button key={value} type="button" aria-pressed={value === mode}
      disabled={disabled} onClick={() => M(value)}>{title}</button>)}
  </div>;
}
const includes=(value,q)=>searchKey(value).includes(searchKey(q));
export function TypingPage(ctx) {
  const { parts, data } = ctx;
  const [query, Q] = useState('');
  const [level, L] = useState('');
  const [mode, M] = useStudyMode(ctx, 'translate');
  const sharedPairs = getContent().sentences.filter(([en, vi]) => en && vi)
    .map(([en, vi], index) => ({ id: 'shared-sentence-' + index, en, vi }));
  const catalog = [...packs, { id: 'kho-chung', title: 'Ngân hàng câu chung', level: '—', version: 1, pairs: sharedPairs }];
  const group = catalog.find(pack => pack.id === parts[1]);
  if (parts[1] && !group) return <Empty back="/go-cau"/>;

  if (group) {
    const lessons = typingLessons(group);
    const lesson = lessons.find(item => item.id === parts[2]);
    const groupRoute = '/go-cau/' + group.id;
    if (parts[2] && !lesson) return <Empty back={groupRoute} msg="Bài mẫu này chưa có bộ câu riêng."/>;

    if (lesson) return <>
      <Head title={lesson.title} kind="Typing" sub={lesson.items.length + ' câu'} back={groupRoute}/>
      <Modes modes={[['translate', 'Dịch sang Anh'], ['copy', 'Gõ lại'], ['listen', 'Nghe chép']]} mode={mode} M={M}/>
      <Runner key={lesson.id + mode} activity={typingActivity(group, lesson, mode)} ctx={ctx} back={groupRoute}/>
      <p className="study-note">Bài gõ đối chiếu với kho đáp án mẫu. Một số cách dịch đúng có thể chưa có trong kho.</p>
    </>;

    const completed = lessons.filter(item => data.done.includes('go-cau/' + group.id + '/' + item.id)).length;
    return <>
      <Head title={group.title} kind="Typing" sub={group.pairs.length + ' câu · ' + lessons.length + ' bài'} back="/go-cau"/>
      <section className="study-card">
        <div className="study-between"><h2>Danh sách bài học</h2><span className="study-tag">{completed}/{lessons.length} bài đã học</span></div>
        <LessonPath lessons={lessons} groupId={group.id} done={data.done}/>
      </section>
      <History ctx={ctx} kind="Typing" scope={'go-cau/' + group.id + '/'}/>
    </>;
  }

  const filtered = catalog.filter(pack => includes(pack.title, query) && (!level || pack.level === level));
  const routes = filtered.filter(pack => pack.id.startsWith('lo-trinh-'));
  const topics = filtered.filter(pack => !pack.id.startsWith('lo-trinh-'));
  const recommended = packs.find(pack => pack.id === 'lo-trinh-' + data.level.toLowerCase());
  return <>
    <Head title="Học qua gõ câu" kind="Typing" action={recommended && {
      to: '/go-cau/' + recommended.id, label: 'Mở lộ trình ' + recommended.level,
    }}/>
    <Stats ctx={ctx} kind="Typing"/>
    <section className="study-card">
      <h2>Chọn bài luyện</h2>
      <Filter {...{ query, Q, level, L }} count={filtered.length}/>
      {routes.length > 0 && <section className="study-catalog-section">
        <h3>Lộ trình theo trình độ</h3>
        <div className="study-feature-grid">{routes.map(pack =>
          <CardLink key={pack.id} title={pack.title} sub={typingLessons(pack).length + ' bài'} icon={pack.level}
            to={'/go-cau/' + pack.id} tag={pack === recommended ? 'Cấp của bạn' : undefined}
            feature showArrow={pack.level !== 'C2'}/>)}</div>
      </section>}
      {topics.length > 0 && <section className="study-catalog-section">
        <h3>Luyện theo tình huống</h3>
        <div className="study-grid">{topics.map(pack =>
          <CardLink key={pack.id} title={pack.title} sub={pack.pairs.length + ' câu · ' + typingLessons(pack).length + ' bài'}
            tag={pack.level === '—' ? undefined : pack.level} to={'/go-cau/' + pack.id} kind="Typing" showArrow={false}/>)}</div>
      </section>}
      {!filtered.length && <p className="study-empty">Không có bài phù hợp.</p>}
    </section>
    <History ctx={ctx} kind="Typing"/>
  </>;
}
const vocabularyLevels = ['A1', 'A2', 'B1', 'B2', 'C1', 'C2'];
const viTopics=['Du lịch','Đời sống','Ẩm thực','Con người','Giáo dục','Công việc','Sức khỏe','Thiên nhiên'];
export function VocabularyPage(ctx){const {data,parts,params,patch,notify,openDictionary}=ctx;const words=data.words;const [query,Q]=useState(''),[level,L]=useState(''),[mode,M]=useStudyMode(ctx,'flash'),[setName,N]=useState(''),[selected,S]=useState(''),[tab,T]=useState(params.get('tab')==='cua-toi'?'mine':'explore');const saved=words.filter(w=>data.saved.includes(w.en)),due=words.filter(w=>data.saved.includes(w.en)&&Date.parse(data.srs?.[w.en]?.dueAt)<=Date.parse(data.calculatedAt)),sets=data.customSets||[];useEffect(()=>T(params.get('tab')==='cua-toi'?'mine':'explore'),[params.get('tab')]);const bank=parts[1];let rows=[],title='';if(bank){if(bank==='review'){rows=due;title='Ôn từ đến hạn'}else if(bank==='saved'){rows=saved;title='Từ đã lưu'}else if(bank.startsWith('set-')){const set=sets.find(s=>s.id===bank.slice(4));rows=words.filter(w=>set?.words.includes(w.en));title=set?.name||'Bộ từ không tồn tại'}else if(bank.startsWith('ca-nhan-')){title=data.sets?.[Number(bank.slice(8))]||'Bộ từ cũ';rows=[]}else if(bank.startsWith('chu-de-')){const t=vocabTopics.find(t=>slug(t)===bank.slice(7));rows=words.filter(w=>w.topic===t);title=viTopics[vocabTopics.indexOf(t)]||'Chủ đề'}else if(bank==='oxford-3000'||bank==='oxford-5000'){rows=words.filter(w=>(bank==='oxford-3000'?['A1','A2','B1']:['B2','C1','C2']).includes(w.level));title=bank==='oxford-3000'?'Từ căn bản · kho EStudy':'Từ mở rộng · kho EStudy'}else if(/^(ielts|toeic|mo-rong)-/.test(bank)){const l=bank.split('-').at(-1).toUpperCase();rows=words.filter(w=>w.level===l);title=bank.startsWith('mo-rong-')?'Từ vựng '+l:'Từ theo trình độ '+l}else return <Empty back="/tu-vung"/>;
 // Preserve the old links without inventing word sets. vset-N selects an actual topic subset.
 if(parts[2]?.startsWith('vset-')&&parts[2]!=='vset-demo'&&!bank.startsWith('ca-nhan-')&&!bank.startsWith('set-')){const idx=Number(parts[2].slice(5));if(Number.isInteger(idx)&&vocabTopics[idx]){rows=rows.filter(w=>w.topic===vocabTopics[idx]);title+=' · '+viTopics[idx]}}
 const filtered=rows.filter(w=>!level||w.level===level).filter(w=>!query||rankWords([w],query).length);const reviewMode=bank==='review'?'review':mode;const lessonId='tu-vung/'+bank+(parts[2]&&parts[2]!=='hoc'?'/'+parts[2]:'');const completed=(data.sessions||[]).find(x=>x.activityId===lessonId&&x.mode===reviewMode&&x.status==='InProgress');const activeItems=completed?.items||[];const available=reviewMode==='review'&&completed?words.filter(w=>activeItems.some(i=>i.id===w.id)):filtered;
 return <><Head title={title} kind="Vocabulary" sub={`${rows.length} từ trong bộ`} back="/tu-vung"/>{bank!=='review'&&<Modes modes={[["flash","Thẻ ghi nhớ"],["meaning","Chọn nghĩa"],["spell","Gõ từ"]]} mode={mode} M={M}/>}<Filter {...{query,Q,level,L}} count={filtered.length}/>
 <Runner key={lessonId+reviewMode} activity={vocabActivity(available,words,lessonId,title,reviewMode)} ctx={ctx} back="/tu-vung?tab=cua-toi"/>
 <section className="study-card"><h2>Từ trong bộ</h2><div className="study-wordlist">{filtered.map(w=><div key={w.id}><button className="study-word" onClick={()=>openDictionary(w.en)}><b>{w.en}</b><small>{w.ipa} · {w.vi}</small></button><span className="study-tag">{w.level||'—'}</span><AudioButton text={w.en} {...{data,notify}}>🔊</AudioButton><Button disabled={data.saved.includes(w.en)} onClick={()=>patch(d=>({saved:[...new Set([...d.saved,w.en])]}))}>{data.saved.includes(w.en)?'✓':'☆ Lưu'}</Button></div>)}</div>{!filtered.length&&<p className="muted">{bank==='review'?'Không có từ đến hạn trong bộ lọc.':'Bộ này chưa có từ phù hợp.'}</p>}</section></>}
 const filtered=words.filter(w=>(!level||w.level===level)&&(!query||rankWords([w],query).length));return <><Head title="Từ vựng" kind="Vocabulary"/><Stats ctx={ctx} kind="Vocabulary"/><Modes modes={[["explore","Khám phá"],["mine","Từ vựng của tôi"]]} mode={tab} M={T}/>{tab==='mine'?<><div className="study-grid"><CardLink title="Ôn từ đến hạn" sub={`${due.length} từ cần ôn · ${vnDay()}`} to="/tu-vung/review" kind="Vocabulary"/><CardLink title="Tất cả từ đã lưu" sub={`${saved.length} từ`} to="/tu-vung/saved" kind="Vocabulary"/></div><section className="study-card"><h2>Bộ từ cá nhân</h2><form className="study-actions" onSubmit={e=>{e.preventDefault();const n=setName.trim();if(!n||sets.some(s=>searchKey(s.name)===searchKey(n))){notify('Tên bộ từ trống hoặc đã tồn tại');return}patch(d=>({customSets:[...(d.customSets||[]),{id:uid(),name:n,words:[]}]})).then(()=>{N('');notify('Đã tạo bộ từ.')}).catch(()=>{})}}><input value={setName} maxLength={50} aria-label="Tên bộ từ mới" required onChange={e=>N(e.target.value)} placeholder="Tên bộ từ mới"/><button className="btn study-primary" type="submit">+ Tạo bộ</button></form>{sets.map(s=><div key={s.id} className="study-set"><div className="study-between"><b>{s.name} · {s.words.length} từ</b><div className="study-actions"><Link to={'/tu-vung/set-'+s.id}>Học bộ</Link><Button onClick={()=>{const n=prompt('Tên mới',s.name)?.trim();if(n===undefined)return;if(!n||n.length>50||sets.some(x=>x.id!==s.id&&searchKey(x.name)===searchKey(n))){notify('Tên bộ từ phải riêng và dài từ 1 đến 50 ký tự.');return}patch(d=>({customSets:d.customSets.map(x=>x.id===s.id?{...x,name:n}:x)}))}}>Đổi tên</Button><Button onClick={()=>{if(confirm('Xóa bộ từ? Từ đã lưu và lịch ôn không bị xóa.'))patch(d=>({customSets:d.customSets.filter(x=>x.id!==s.id)}))}}>Xóa bộ</Button></div></div><div className="study-actions">{s.words.map(w=><Button key={w} onClick={()=>patch(d=>({customSets:d.customSets.map(x=>x.id===s.id?{...x,words:x.words.filter(a=>a!==w)}:x)}))}>{w} ×</Button>)}</div></div>)}{data.sets?.length>0&&<p className="muted">Tên bộ cũ V4: {data.sets.join(', ')}. Tạo bộ mới và thêm từ để học theo nội dung thật.</p>}</section><section className="study-card"><h2>Từ đã lưu</h2><select aria-label="Chọn bộ từ" value={selected} onChange={e=>S(e.target.value)}><option value="">Chọn bộ để thêm từ</option>{sets.map(s=><option key={s.id} value={s.id}>{s.name}</option>)}</select><div className="study-wordlist">{saved.map(w=><div key={w.id}><button className="study-word" onClick={()=>openDictionary(w.en)}><b>{w.en}</b><small>{w.vi} · Ôn: {data.srs?.[w.en]?.due||'Chưa ôn'}</small></button>{selected&&sets.some(s=>s.id===selected)&&<Button onClick={()=>patch(d=>({customSets:d.customSets.map(s=>s.id===selected?{...s,words:[...new Set([...s.words,w.en])]}:s)}))}>+ Thêm vào bộ</Button>}<Button onClick={()=>patch(d=>({saved:d.saved.filter(x=>x!==w.en)}))}>Bỏ lưu</Button></div>)}</div>{!saved.length&&<p>Chưa có từ. <Button onClick={()=>openDictionary('')}>Tra từ ngay</Button></p>}</section></>:<><div className="study-grid study-quick-links">
     <CardLink title="Ôn từ đến hạn" sub={due.length + ' từ cần ôn'} to="/tu-vung/review" kind="Vocabulary"/>
     <CardLink title="Từ đã lưu" sub={saved.length + ' từ'} to="/tu-vung/saved" kind="Vocabulary"/>
   </div><section className="study-card"><h2>Bộ từ theo trình độ</h2><div className="study-feature-grid">
   {vocabularyLevels.map(level => <CardLink key={level} title={'Từ vựng '+level} icon={level} feature showArrow={false}
     sub={words.filter(word => word.level === level).length+' từ'} to={'/tu-vung/mo-rong-'+level.toLowerCase()}/>)}
 </div></section><section className="study-card"><h2>Học theo chủ đề</h2><div className="study-grid">{vocabTopics.map((t,i)=><CardLink key={t} title={viTopics[i]} sub={words.filter(w=>w.topic===t).length + ' từ'} kind="Vocabulary" showArrow={false} to={'/tu-vung/chu-de-'+slug(t)}/>)}</div></section><section className="study-card"><h2>Kho từ EStudy · {words.length} mục</h2><Filter {...{query,Q,level,L}} count={filtered.length}/><div className="study-wordlist">{filtered.map(w=><div key={w.id}><button className="study-word" onClick={()=>openDictionary(w.en)}><b>{w.en}</b><small>{w.vi} · {w.type}</small></button><span className="study-tag">{w.level||'—'}</span><Button disabled={data.saved.includes(w.en)} onClick={()=>patch(d=>({saved:[...new Set([...d.saved,w.en])]}))}>{data.saved.includes(w.en)?'✓ Đã lưu':'☆ Lưu'}</Button></div>)}</div>{!filtered.length&&<p>Không có từ phù hợp.</p>}</section></>}<History ctx={ctx} kind="Vocabulary"/></>}
export function GrammarPage(ctx){const {parts,data,notify}=ctx;const content=getContent();const catalog=[...grammarCatalog(content),{id:'kho-cau-hoi-chung',title:'Kho câu hỏi ngữ pháp chung',level:'—',rule:'Câu hỏi mẫu để ôn nhiều chủ điểm ngữ pháp.',examples:[],errors:[],items:content.questions.filter(q=>q[0]&&Array.isArray(q[1])&&q[1].includes(q[2])&&new Set(q[1]).size===q[1].length).map(([prompt,options,correct],i)=>({id:'shared-q-'+i,type:'choice',prompt,options,correct,explanation:'Đáp án theo kho câu hỏi chung.'}))}];const [query,Q]=useState(''),[level,L]=useState(''),[mode,M]=useStudyMode(ctx,'choice');const g=catalog.find(g=>g.id===parts[1]);if(parts[1]&&!g)return <Empty back="/ngu-phap"/>;if(g)return <><Head title={g.title} kind="Grammar" sub={`${g.level} · ${g.items.length} câu luyện riêng`} back="/ngu-phap"/><section className="study-card"><h2>Quy tắc cần nhớ</h2><p className="study-rule">{g.rule||'Chưa có nội dung lý thuyết.'}</p><h3>Ví dụ</h3>{g.examples.map(x=><div key={x} className="study-example"><span>{x}</span><AudioButton text={x} {...{data,notify}}>🔊</AudioButton></div>)}{g.errors.length>0&&<><h3>Lỗi thường gặp</h3>{g.errors.map(e=><p key={e} className="study-hint">{e}</p>)}</>}</section><section className="study-card"><h2>Luyện tập chủ điểm</h2><Modes modes={[["choice","Trắc nghiệm"],["fill","Điền từ"]]} mode={mode} M={M}/></section><Runner key={g.id+mode} activity={grammarActivity(g,mode)} ctx={ctx} back="/ngu-phap"/></>;
 const filtered = catalog.filter(item => includes(item.title, query) && (!level || item.level === level));
 return <>
   <Head title="Ngữ pháp" kind="Grammar"/>
   <Stats ctx={ctx} kind="Grammar"/>
   <section className="study-card">
     <h2>Chủ điểm ngữ pháp</h2>
     <Filter {...{query, Q, level, L}} count={filtered.length}/>
     {[...new Set(filtered.map(item => item.level))].map(groupLevel => <section className="study-catalog-section" key={groupLevel}>
       <h3>{groupLevel === '—' ? 'Ôn tổng hợp' : 'Trình độ ' + groupLevel}</h3>
       <div className="study-grid">{filtered.filter(item => item.level === groupLevel).map(item =>
         <CardLink key={item.id} title={item.title} sub={item.items.length + ' câu · Lý thuyết và bài tập'}
           tag={data.done.includes('ngu-phap/' + item.id) ? 'Đã học' : undefined}
           kind="Grammar" to={'/ngu-phap/' + item.id} showArrow={false}/>)}</div>
     </section>)}
     {!filtered.length && <p className="study-empty">Chưa có chủ điểm phù hợp.</p>}
   </section>
   <History ctx={ctx} kind="Grammar"/>
 </>;
}
export function PronunciationPage(ctx){const {parts,data,patch,notify}=ctx;const sounds=getContent().sounds.map(soundInfo);const [mode,M]=useStudyMode(ctx,'imitate'),[query,Q]=useState(''),[savingAccent,setSavingAccent]=useState(false);async function changeAccent(accent){if(accent===data.accent)return;setSavingAccent(true);try{await patch({accent});notify('Đã đổi giọng học mặc định toàn hệ thống sang '+accent+'.')}catch{}finally{setSavingAccent(false)}}let symbol;try{symbol=parts[1]==='i-long'?'iː':decodeURIComponent(parts[1]||'')}catch{}const info=sounds.find(s=>s.symbol===symbol);if(parts[1]&&!info)return <Empty back="/phat-am"/>;if(info){const id='phat-am/'+parts[1];return <><Head title={'Luyện âm /'+info.symbol+'/'} kind="Pronunciation" sub={info.group} back="/phat-am"/><section className="study-card"><div className="study-between"><h2>Vị trí miệng và luồng hơi</h2><span className="study-ipa">/{info.symbol}/</span></div><p className="study-rule">{info.note}</p><p className="muted">Bảng IPA minh họa Anh-Anh; một số âm khác theo giọng. Hai mục t/d và s/z là nhóm đuôi từ, không phải âm vị riêng.</p>{info.targets.map((w,i)=><div className="study-example" key={w}><b>{w}</b><AudioButton text={w} {...{data,notify}}>🔊 Nghe</AudioButton>{info.contrasts[i]&&<><span>Đối chiếu: {info.contrasts[i]}</span><AudioButton text={info.contrasts[i]} {...{data,notify}}>🔊</AudioButton></>}</div>)}</section><Modes modes={[["imitate","Nghe & nhại"],...(info.contrasts.length?[["contrast","Phân biệt từ"]]:[])]} mode={mode} M={M}/><Runner key={id+mode} activity={soundActivity(info,id,mode)} ctx={ctx} back="/phat-am"/></>}
 const rows = sounds.filter(sound => includes(sound.symbol + ' ' + sound.example + ' ' + sound.group, query));
 return <>
   <Head title="Phát âm" kind="Pronunciation"/>
   <Stats ctx={ctx} kind="Pronunciation"/>
   <section className="study-card">
     <div className="study-between"><h2>Bảng âm IPA & âm cuối</h2>
       <Modes modes={[['Anh-Anh', 'Anh-Anh'], ['Anh-Mỹ', 'Anh-Mỹ']]} mode={data.accent} M={changeAccent} disabled={savingAccent}/>
     </div>
     <Filter {...{query, Q}} count={rows.length}/>
     <div className="study-sound-groups">{[...new Set(rows.map(sound => sound.group))].map(group =>
       <section className="study-sound-group" key={group}>
         <h3>{group}</h3>
         <div className="study-sounds">{rows.filter(sound => sound.group === group).map(sound => {
           const id = sound.symbol === 'iː' ? 'i-long' : encodeURIComponent(sound.symbol);
           return <div className="study-sound" key={sound.symbol}>
             <a href={'#/phat-am/' + id}><b>/{sound.symbol}/</b><small>{sound.example}</small></a>
             <AudioButton text={sound.example} {...{data, notify}}>Nghe<span className="study-sr-only"> {sound.example}</span></AudioButton>
           </div>;
         })}</div>
       </section>)}</div>
     {!rows.length && <p className="study-empty">Không tìm thấy âm phù hợp.</p>}
   </section>
   <History ctx={ctx} kind="Pronunciation"/>
 </>;
}
export function ReadingPage(ctx){const {parts,data,notify,openDictionary}=ctx;const catalog=readingCatalog(getContent());const [query,Q]=useState(''),[level,L]=useState(''),[mode,M]=useStudyMode(ctx,'comprehension'),[bilingual,B]=useState(false),[group,G]=useState('lo-trinh-'+data.level.toLowerCase());if(parts[1]==='tung-cau'){const pack=packs.find(p=>p.id===group)||packs[0];return <><Head title="Luyện dịch từng câu" kind="Reading" back="/luyen-dich-thuat"/><section className="study-card"><label>Chọn bộ câu <select value={pack.id} onChange={e=>G(e.target.value)}>{packs.map(p=><option key={p.id} value={p.id}>{p.title} · {p.level}</option>)}</select></label><p>So sánh với bản dịch tham chiếu, không chấm ngữ nghĩa tự do.</p></section><Runner key={pack.id} activity={translationActivity(pack.pairs,'luyen-dich-thuat/tung-cau/'+pack.id)} ctx={ctx} back="/luyen-dich-thuat"/></>}
 const a=catalog.find(a=>a.id===parts[2]);const readingMode=a&&!a.questions.length&&mode==='comprehension'?'read':mode;if(parts[1]&&!a)return <Empty back="/luyen-dich-thuat"/>;if(a)return <><Head title={a.title} kind="Reading" sub={`${a.level} · ${a.topic} · ${a.paragraphs.join(' ').length? a.paragraphs.map(x=>x[0]).join(' ').split(/\s+/).length:0} từ`} back="/luyen-dich-thuat"/>{readingMode!=='translate'&&<section className="study-card"><div className="study-between"><h2>Bài đọc</h2><div className="study-actions"><AudioButton text={a.paragraphs.map(x=>x[0]).join(' ')} {...{data,notify}}>🔊 Nghe toàn bài</AudioButton><Button onClick={()=>B(!bilingual)}>{bilingual?'Ẩn bản dịch':'Hiện bản dịch'}</Button></div></div>{a.paragraphs.map(([en,vi],i)=><div className="study-paragraph" key={i}><p>{en.split(/(\p{L}[\p{L}\p{M}]*(?:['’\-‐‑]\p{L}[\p{L}\p{M}]*)*)/u).map((w,n)=>/^\p{L}/u.test(w)?<button key={n} className="study-inline-word" onClick={()=>openDictionary(w)}>{w}</button>:<React.Fragment key={n}>{w}</React.Fragment>)}</p>{bilingual&&<p className="muted">{vi||'Chưa có bản dịch.'}</p>}<AudioButton text={en} {...{data,notify}}>🔊 Nghe đoạn {i+1}</AudioButton></div>)}<div className="study-actions">{a.words.map(w=><Button key={w} onClick={()=>openDictionary(w)}>{w} ↗</Button>)}</div><small>Chạm vào từ để tra ngay bằng cú EStudy.</small></section>}<Modes modes={[["read","Xác nhận đã đọc"],...(a.questions.length?[["comprehension","Đọc hiểu"]]:[]),["translate","Dịch sang Anh"]]} mode={readingMode} M={M}/><Runner key={a.id+readingMode} activity={readingActivity(a,readingMode)} ctx={ctx} back="/luyen-dich-thuat"/></>;
 const filtered = catalog.filter(article => includes(article.title + ' ' + article.topic, query) && (!level || article.level === level));
 return <>
   <Head title="Đọc & dịch" kind="Reading" action={{ to: '/luyen-dich-thuat/tung-cau/theo-bai', label: 'Luyện dịch từng câu' }}/>
   <Stats ctx={ctx} kind="Reading"/>
   <section className="study-card">
     <h2>Thư viện bài đọc</h2>
     <Filter {...{query, Q, level, L}} count={filtered.length}/>
     <div className="study-reading-grid">{filtered.map(article => <a key={article.id} className="study-tile study-reading-tile"
       href={'#/luyen-dich-thuat/bai-doc/' + article.id}>
       <span className="study-tag">{article.level} · {article.paragraphs.length} đoạn</span>
       <b>{article.title}</b>
       <p>{article.paragraphs[0]?.[0]}</p>
       <span className="study-reading-action">Mở bài đọc <span aria-hidden="true">→</span></span>
     </a>)}</div>
     {!filtered.length && <p className="study-empty">Không có bài đọc phù hợp.</p>}
   </section>
   <History ctx={ctx} kind="Reading"/>
 </>;
}
function VideoPlayer({ v, ctx }) {
  const video = useRef(null);
  const end = useRef(null);
  const played = useRef(null);
  const [selection, setMode] = useStudyMode(ctx, 'watch');
  const [openTestMode, setOpenTestMode] = useState(null);
  const activeTest = ctx.data.sessions?.find(row => row.activityId === 'video/' + v.id &&
    row.status === 'InProgress' && row.intent === 'Test');
  const mode = activeTest?.mode ?? openTestMode ?? selection;
  const watching = mode === 'watch';
  const [caption, setCaption] = useState('off');
  const [captionStatus, setCaptionStatus] = useState({});
  const [cue, setCue] = useState(0);
  const [error, setError] = useState('');
  const [transcript, setTranscript] = useState(false);
  const tracks = v.media.replace('.mp4', '');

  function play(index, rate = 1, onFinished) {
    const element = video.current;
    const clip = v.cues[index];
    if (!element || !clip) return;
    setCue(index);
    setError('');
    end.current = clip.end;
    played.current = onFinished;
    if (!watching) element.muted = false;
    element.currentTime = clip.start;
    element.playbackRate = rate;
    element.play().catch(() => {
      played.current = null;
      setError('Không thể phát đoạn video. Hãy thử lại.');
    });
  }

  function updateTime() {
    const element = video.current;
    if (end.current !== null && element.currentTime >= end.current) {
      element.pause();
      end.current = null;
      const finished = played.current;
      played.current = null;
      finished?.();
    }
    const index = v.cues.findIndex(clip => element.currentTime >= clip.start && element.currentTime < clip.end);
    if (index >= 0) setCue(index);
  }

  useEffect(() => {
    for (const track of video.current?.textTracks ?? []) track.mode = caption === track.language ? 'showing' : 'disabled';
  }, [caption, watching]);
  useEffect(() => {
    const element = video.current;
    if (!element) return;
    const elements = [...element.querySelectorAll('track')];
    function mark(track, value) {
      setCaptionStatus(previous => ({ ...previous, [track.srclang]: value }));
    }
    const loaded = event => mark(event.currentTarget, 'ready');
    const failed = event => mark(event.currentTarget, 'failed');
    for (const track of elements) {
      track.addEventListener('load', loaded);
      track.addEventListener('error', failed);
      if (track.readyState === HTMLTrackElement.LOADED) mark(track, 'ready');
      if (track.readyState === HTMLTrackElement.ERROR) mark(track, 'failed');
    }
    return () => {
      element.pause();
      for (const track of elements) {
        track.removeEventListener('load', loaded);
        track.removeEventListener('error', failed);
      }
    };
  }, [v.media, watching]);

  return <><section className="study-card"><div className="study-video-layout"><div>
    <video ref={video} hidden={!watching} controls={watching} preload="metadata" playsInline src={v.media} onTimeUpdate={updateTime}
      onError={() => setError('Video không tải được. Tệp nội bộ nằm trong public/media.')}>
      {watching && [['en', 'English'], ['vi', 'Tiếng Việt']].map(([language, label]) => <track key={language} kind="subtitles"
        srcLang={language} label={label} src={`${tracks}-${language}.vtt`}/>)}
    </video>
    {error && <p role="alert">{error}</p>}
    {watching && <><div className="study-actions">
      <label>Phụ đề <select aria-label="Phụ đề" value={caption} onChange={event => setCaption(event.target.value)}>
        <option value="off">Tắt</option><option value="en">English</option><option value="vi">Tiếng Việt</option>
      </select></label>
      <Button onClick={() => {
        end.current = null;
        video.current.currentTime = 0;
        video.current.play().catch(() => setError('Không phát được video.'));
      }}>Phát từ đầu</Button>
      <Button onClick={() => play(cue)}>↺ Lặp đoạn</Button>
    </div>
    {caption !== 'off' && !captionStatus[caption] && <p role="status">Đang tải phụ đề…</p>}
    {captionStatus[caption] === 'failed' && <p role="status">Không tải được phụ đề. Bạn có thể xem lời thoại.</p>}
    <small>Video minh họa tự tạo, giọng đọc tổng hợp.</small></>}
    {!watching && <p>Bài luyện phát từng đoạn. Với Học hoặc Luyện tập, đáp án hỗ trợ chỉ mở cho câu đang làm và câu đó nhận 0 điểm.</p>}
  </div><div><h3>Đoạn nghe</h3>
    {watching && <Button onClick={() => setTranscript(value => !value)}>{transcript ? 'Ẩn lời thoại' : 'Xem lời thoại'}</Button>}
    {v.cues.map((clip, index) => <div key={clip.start} className={'study-cue ' + (cue === index ? 'active' : '')}>
      {mode !== 'translate' && <Button onClick={() => play(index)}>▶ {clip.start}s–{clip.end}s</Button>}
      {watching && transcript && <><p>{clip.en}</p><small>{clip.vi}</small></>}
    </div>)}
  </div></div></section>
    <Modes modes={[["watch", "Xem video"], ["dictation", "Nghe chép"], ["shadowing", "Nghe & nhại"], ["quiz", "Chọn nghĩa"], ["translate", "Dịch"]]}
      mode={mode} disabled={Boolean(activeTest || openTestMode)} M={value => { setMode(value); setCaption('off'); setTranscript(false); end.current = null; played.current = null; video.current?.pause(); } }/>
    {!watching && <Runner key={v.id + mode} activity={videoActivity(v, mode)} ctx={ctx} onPlay={play} onTestState={open => setOpenTestMode(open ? mode : null)} back="/video"/>}
  </>;
}
export function VideoPage(ctx){const {parts,data,patch,notify,params}=ctx;const content=getContent();const [query,Q]=useState(''),[level,L]=useState(''),[url,U]=useState(''),[tab,T]=useState(params.get('tab')==='cua-toi'?'mine':'explore');useEffect(()=>T(params.get('tab')==='cua-toi'?'mine':'explore'),[params.get('tab')]);const v=videoLessons.find(v=>v.id===parts[1]&&content.videos.some(x=>x[0]===v.title));if(parts[1]){if(v)return <><Head title={v.title} kind="Video" sub={`${v.level} · ${v.duration} giây · ${v.cues.length} đoạn`} back="/video"/><VideoPlayer v={v} ctx={ctx}/></>;const personal=parts[1].startsWith('ca-nhan-')?data.videos[Number(parts[1].slice(8))]:null;const meta=content.videos.find(x=>slug(x[0])===parts[1]);return <><Head title={meta?.[0]||'Video cá nhân'} kind="Video" back="/video"/><section className="study-card"><p>Chưa có transcript và media được cấp quyền cho bài này; chưa tạo bài tập hoặc điểm số.</p>{personal&&/^https:\/\/(www\.)?(youtube\.com|youtu\.be)\//i.test(personal)&&<a href={personal} target="_blank" rel="noreferrer">Mở video ngoài ↗</a>}</section></>}
 const ready=videoLessons.filter(v=>content.videos.some(x=>x[0]===v.title)&&includes(v.title+' '+v.topic,query)&&(!level||v.level===level));const meta=content.videos.filter(x=>!videoLessons.some(v=>v.title===x[0])&&includes(x[0],query)&&!level);return <><Head title="Video luyện tập" kind="Video"/><Stats ctx={ctx} kind="Video"/><Modes modes={[["explore","Khám phá"],["mine","Video của tôi"]]} mode={tab} M={T}/>{tab==='mine'?<section className="study-card"><h2>Video đã lưu</h2><form className="study-actions" onSubmit={e=>{e.preventDefault();try{const u=new URL(url);if(u.protocol!=='https:'||!['www.youtube.com','youtube.com','youtu.be'].includes(u.hostname))throw Error();patch(d=>({videos:[...new Set([...d.videos,u.href])]}));U('')}catch{notify('Chỉ hỗ trợ liên kết HTTPS YouTube hợp lệ.')}}}><input value={url} onChange={e=>U(e.target.value)} aria-label="Liên kết YouTube" placeholder="https://youtu.be/…" required/><button type="submit" className="btn study-primary">Lưu liên kết</button></form>{data.videos.map((u,i)=><div className="study-between" key={u}><Link to={'/video/ca-nhan-'+i}>{u}</Link><Button onClick={()=>patch(d=>({videos:d.videos.filter(x=>x!==u)}))}>Bỏ lưu</Button></div>)}</section>:<section className="study-card"><h2>Video có bài luyện</h2><Filter {...{query,Q,level,L}} count={ready.length+meta.length}/><div className="study-video-grid">{ready.map(video => <a className="study-tile study-video-tile" href={'#/video/' + video.id} key={video.id}>
       <div className="study-video-cover"><StudyGlyph kind="Video"/><span>{video.duration} giây</span></div>
       <div className="study-video-caption"><span className="study-tag">{video.level}</span><b>{video.title}</b>
         <small>{video.cues.length} đoạn · 4 chế độ luyện</small></div>
     </a>)}</div>{!ready.length && !meta.length && <p className="study-empty">Không có video phù hợp.</p>}{meta.length>0&&<><h3>Danh mục tham khảo · chưa có media</h3><div className="study-grid">{meta.map(x=><CardLink key={x[0]} title={x[0]} sub={x[1]+' · Chưa có bài luyện'} to={'/video/'+slug(x[0])} kind="Video"/>)}</div></>}</section>}<History ctx={ctx} kind="Video"/></>}
export function RoadmapStudy({ data }) {
  const pack = packs.find(item => item.id === 'lo-trinh-' + data.level.toLowerCase()) || packs[0];
  const lessons = typingLessons(pack);
  const finished = lessons.filter(lesson => data.done.includes('go-cau/' + pack.id + '/' + lesson.id)).length;
  const percent = Math.round(100 * finished / lessons.length);
  return <>
    <Head title="Lộ trình học tập" kind="Roadmap" sub={`Trình độ ${data.level} · Mục tiêu ${data.targetLevel}`}
      action={{ to: '/go-cau/' + pack.id, label: 'Mở lộ trình gõ câu' }}/>
    <section className="study-card study-roadmap">
      <div className="study-roadmap-meter">
        <h2>Lộ trình tự học {pack.level}</h2>
        <strong>{percent}%</strong>
        <p>{finished}/{lessons.length} bài gõ đã học</p>
        <progress aria-label="Tiến độ lộ trình gõ câu" value={finished} max={lessons.length}/>
        <div className="study-actions"><Link to="/ngu-phap">Ngữ pháp</Link><Link to="/tu-vung">Từ vựng</Link></div>
        <small className="study-note">Tiến độ dựa trên học liệu mẫu của EStudy.</small>
      </div>
      <LessonPath lessons={lessons} groupId={pack.id} done={data.done}/>
    </section>
  </>;
}
