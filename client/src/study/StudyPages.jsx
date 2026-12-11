import React,{useEffect,useRef,useState} from 'react';
import {contentDefault as authored} from '../authored.js';
const getContent=()=>authored;
const uid=()=>crypto.randomUUID();
import {videoLessons} from './catalog.js';
import {vocabActivity,vocabTopics,slug} from './activities.js';
import {typingGroups, typingPath} from './managed-materials.js';
import {rankWords,searchKey,vnDay} from './model.js';
import {Runner,Button,Link,AudioButton} from './Runner.jsx';
import {StudyHistory} from './StudyHistory.jsx';
import { LessonPath, StudyGlyph, StudyHero } from './StudyUI.jsx';
import { ConfirmAction, Modal } from '../v6/ui';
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
  const continued = ctx.data.materials?.filter(material => material.isArchived && material.module === kind) ?? [];
  return <>
    <dl className="study-stats">
      <div><dt>Phiên hoàn thành</dt><dd>{values?.completed ?? 0}</dd></div>
      <div><dt>Phiên đang học</dt><dd>{values?.inProgress ?? 0}</dd></div>
      <div><dt>Đúng không hỗ trợ</dt><dd>{accuracy}</dd></div>
    </dl>
    {continued.length > 0 && <section className="study-card">
      <h2>Tiếp tục phiên đang học</h2>
      <div className="study-actions">{continued.map(material =>
        <Link key={material.id} to={'/' + material.id}>{material.title}</Link>)}</div>
    </section>}
  </>;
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
const practiceModes = {
  Typing: [['translate', 'Dịch sang Anh'], ['copy', 'Gõ lại'], ['listen', 'Nghe chép']],
  Grammar: [['choice', 'Trắc nghiệm'], ['fill', 'Điền từ']],
  Reading: [['read', 'Xác nhận đã đọc'], ['comprehension', 'Đọc hiểu'], ['translate', 'Dịch sang Anh']],
  Pronunciation: [['imitate', 'Nghe & nhại'], ['contrast', 'Phân biệt từ']],
  Video: [['dictation', 'Nghe chép'], ['shadowing', 'Nghe & nhại'], ['quiz', 'Chọn nghĩa'], ['translate', 'Dịch']],
};

function MaterialModes({ material, mode, M }) {
  const modes = practiceModes[material.module].filter(([key]) => material.modes.includes(key));
  return modes.length > 1 && <Modes {...{ modes, mode, M }}/>;
}

function MaterialRunner({ material, mode, ...props }) {
  const { id, title, module, level, practice } = material;
  const preview = practice?.[mode];
  return <Runner key={id + ':' + mode} activity={{ id, title, module, level, mode, items: [], preview,
    resumeOnly: !preview }} {...props}/>;
}

function visible(materials) {
  return materials.filter(item => !item.isArchived);
}

function availableMode(material, mode) {
  return material.modes.includes(mode) ? mode : material.modes[0];
}

export function TypingPage(ctx) {
  const { parts, data } = ctx;
  const [query, Q] = useState('');
  const [level, L] = useState('');
  const [selection, M] = useStudyMode(ctx, 'translate');
  const catalog = typingGroups(data.materials);
  const group = catalog.find(pack => pack.id === parts[1]);
  if (parts[1] && !group) return <Empty back="/go-cau"/>;

  if (group) {
    const lessons = visible(group.lessons);
    const lesson = group.lessons.find(item => item.id === parts.join('/'));
    const groupRoute = '/go-cau/' + group.id;
    if (parts[2] && !lesson) return <Empty back={groupRoute}/>;

    if (lesson) {
      const mode = availableMode(lesson, selection);
      return <>
        <Head title={lesson.title} kind="Typing" sub={lesson.itemCount + ' câu'} back={groupRoute}/>
        <MaterialModes material={lesson} {...{ mode, M }}/>
        <MaterialRunner material={lesson} {...{ mode, ctx }} back={groupRoute}/>
        <p className="study-note">Bài gõ đối chiếu với kho đáp án mẫu. Một số cách dịch đúng có thể chưa có trong kho.</p>
      </>;
    }

    const completed = lessons.filter(item => data.done.includes(item.id)).length;
    const sentenceCount = lessons.reduce((total, item) => total + item.itemCount, 0);
    return <>
      <Head title={group.title} kind="Typing" sub={sentenceCount + ' câu · ' + lessons.length + ' bài'} back="/go-cau"/>
      <section className="study-card">
        <div className="study-between"><h2>Danh sách bài học</h2><span className="study-tag">{completed}/{lessons.length} bài đã học</span></div>
        <LessonPath lessons={lessons} done={data.done}/>
        {!lessons.length && <p className="study-empty">Chưa có bài được công bố.</p>}
      </section>
      <History ctx={ctx} kind="Typing" scope={'go-cau/' + group.id + '/'}/>
    </>;
  }

  const published = catalog.map(pack => ({ ...pack, lessons: visible(pack.lessons) })).filter(pack => pack.lessons.length);
  const filtering = Boolean(query.trim() || level);
  const matches = filtering ? published.flatMap(pack => pack.lessons
    .filter(item => (!level || item.level === level) && includes(`${pack.title} ${item.title}`, query))
    .map(item => ({ item, topic: pack.title }))) : [];
  const routes = published.filter(pack => pack.id.startsWith('lo-trinh-'));
  const topics = published.filter(pack => !pack.id.startsWith('lo-trinh-'));
  const recommended = !filtering && routes.find(pack => pack.id === 'lo-trinh-' + data.level.toLowerCase());
  const count = filtering ? matches.length : published.length;
  return <>
    <Head title="Học qua gõ câu" kind="Typing" action={recommended && {
      to: '/go-cau/' + recommended.id, label: 'Mở lộ trình ' + recommended.level,
    }}/>
    <Stats ctx={ctx} kind="Typing"/>
    <section className="study-card">
      <h2>Chọn bài luyện</h2>
      <Filter {...{ query, Q, level, L, count }}/>
      {filtering && matches.length > 0 && <div className="study-grid">{matches.map(({ item, topic }) =>
        <CardLink key={item.id} title={item.title} sub={topic + ' · ' + item.itemCount + ' câu'}
          tag={item.level === '—' ? undefined : item.level} to={'/' + item.id} kind="Typing"/>)}</div>}
      {!filtering && routes.length > 0 && <section className="study-catalog-section">
        <h3>Lộ trình theo trình độ</h3>
        <div className="study-feature-grid">{routes.map(pack =>
          <CardLink key={pack.id} title={pack.title} sub={pack.lessons.length + ' bài'} icon={pack.level}
            to={'/go-cau/' + pack.id} tag={pack === recommended ? 'Cấp của bạn' : undefined}
            feature showArrow={pack.level !== 'C2'}/>)}</div>
      </section>}
      {!filtering && topics.length > 0 && <section className="study-catalog-section">
        <h3>Luyện theo tình huống</h3>
        <div className="study-grid">{topics.map(pack =>
          <CardLink key={pack.id} title={pack.title} sub={pack.lessons.length + ' bài'}
            tag={pack.level !== '—' && pack.lessons.every(item => item.level === pack.level) ? pack.level : undefined}
            to={'/go-cau/' + pack.id} kind="Typing" showArrow={false}/>)}</div>
      </section>}
      {!count && <p className="study-empty">Không có bài phù hợp.</p>}
    </section>
    <History ctx={ctx} kind="Typing"/>
  </>;
}
const vocabularyLevels = ['A1', 'A2', 'B1', 'B2', 'C1', 'C2'];
const viTopics=['Du lịch','Đời sống','Ẩm thực','Con người','Giáo dục','Công việc','Sức khỏe','Thiên nhiên'];
export function VocabularyPage(ctx) {
 const {data,parts,params,patch,notify,openDictionary}=ctx;
 const words=data.words;
 const [query,Q]=useState(''),[level,L]=useState(''),[mode,M]=useStudyMode(ctx,'flash'),[setName,N]=useState(''),[selected,S]=useState(''),[tab,T]=useState(params.get('tab')==='cua-toi'?'mine':'explore');
 const [setEdit, setSetEdit] = useState(null);
 const [nameDraft, setNameDraft] = useState('');
 const [setBusy, setSetBusy] = useState(false);
 const [setError, setSetError] = useState('');
 const saved=words.filter(w=>data.saved.includes(w.en)),due=words.filter(w=>data.saved.includes(w.en)&&Date.parse(data.srs?.[w.en]?.dueAt)<=Date.parse(data.calculatedAt)),sets=data.customSets||[];
 useEffect(()=>T(params.get('tab')==='cua-toi'?'mine':'explore'),[params.get('tab')]);

 function openSetEdit(set, action) {
   setSetEdit({ set, action });
   setNameDraft(set.name);
   setSetError('');
 }

 async function saveSetEdit() {
   if (!setEdit || setBusy) return;
   const { set, action } = setEdit;
   const removing = action === 'remove';
   const name = nameDraft.trim();
   setSetBusy(true);
   setSetError('');
   try {
     await patch(current => {
       const currentSets = current.customSets ?? [];
       if (removing) return { customSets: currentSets.filter(item => item.id !== set.id) };
       if (!name || name.length > 50 || currentSets.some(item => item.id !== set.id && searchKey(item.name) === searchKey(name))) {
         throw new Error('Tên bộ từ phải riêng và dài từ 1 đến 50 ký tự.');
       }
       return { customSets: currentSets.map(item => item.id === set.id ? { ...item, name } : item) };
     });
     if (removing && selected === set.id) S('');
     setSetEdit(null);
   } catch (error) {
     setSetError(error.message);
   } finally {
     setSetBusy(false);
   }
 }

 const closeSetEdit = () => { if (!setBusy) setSetEdit(null); };
 const bank=parts[1];let rows=[],title='';if(bank){if(bank==='review'){rows=due;title='Ôn từ đến hạn'}else if(bank==='saved'){rows=saved;title='Từ đã lưu'}else if(bank.startsWith('set-')){const set=sets.find(s=>s.id===bank.slice(4));rows=words.filter(w=>set?.words.includes(w.en));title=set?.name||'Bộ từ không tồn tại'}else if(bank.startsWith('ca-nhan-')){title=data.sets?.[Number(bank.slice(8))]||'Bộ từ cũ';rows=[]}else if(bank.startsWith('chu-de-')){const t=vocabTopics.find(t=>slug(t)===bank.slice(7));rows=words.filter(w=>w.topic===t);title=viTopics[vocabTopics.indexOf(t)]||'Chủ đề'}else if(bank==='oxford-3000'||bank==='oxford-5000'){rows=words.filter(w=>(bank==='oxford-3000'?['A1','A2','B1']:['B2','C1','C2']).includes(w.level));title=bank==='oxford-3000'?'Từ căn bản · kho EStudy':'Từ mở rộng · kho EStudy'}else if(/^(ielts|toeic|mo-rong)-/.test(bank)){const l=bank.split('-').at(-1).toUpperCase();rows=words.filter(w=>w.level===l);title=bank.startsWith('mo-rong-')?'Từ vựng '+l:'Từ theo trình độ '+l}else return <Empty back="/tu-vung"/>;
 // Preserve the old links without inventing word sets. vset-N selects an actual topic subset.
 if(parts[2]?.startsWith('vset-')&&parts[2]!=='vset-demo'&&!bank.startsWith('ca-nhan-')&&!bank.startsWith('set-')){const idx=Number(parts[2].slice(5));if(Number.isInteger(idx)&&vocabTopics[idx]){rows=rows.filter(w=>w.topic===vocabTopics[idx]);title+=' · '+viTopics[idx]}}
 const filtered=rows.filter(w=>!level||w.level===level).filter(w=>!query||rankWords([w],query).length);const reviewMode=bank==='review'?'review':mode;const lessonId='tu-vung/'+bank+(parts[2]&&parts[2]!=='hoc'?'/'+parts[2]:'');const completed=(data.sessions||[]).find(x=>x.activityId===lessonId&&x.mode===reviewMode&&x.status==='InProgress');const activeItems=completed?.items||[];const available=reviewMode==='review'&&completed?words.filter(w=>activeItems.some(i=>i.id===w.id)):filtered;
 return <><Head title={title} kind="Vocabulary" sub={`${rows.length} từ trong bộ`} back="/tu-vung"/>{bank!=='review'&&<Modes modes={[["flash","Thẻ ghi nhớ"],["meaning","Chọn nghĩa"],["spell","Gõ từ"]]} mode={mode} M={M}/>}<Filter {...{query,Q,level,L}} count={filtered.length}/>
 <Runner key={lessonId+reviewMode} activity={vocabActivity(available,words,lessonId,title,reviewMode)} ctx={ctx} back="/tu-vung?tab=cua-toi"/>
 <section className="study-card"><h2>Từ trong bộ</h2><div className="study-wordlist">{filtered.map(w=><div key={w.id}><button className="study-word" onClick={()=>openDictionary(w.en)}><b>{w.en}</b><small>{w.ipa} · {w.vi}</small></button><span className="study-tag">{w.level||'—'}</span><AudioButton text={w.en} {...{data,notify}}>🔊</AudioButton><Button disabled={data.saved.includes(w.en)} onClick={()=>patch(d=>({saved:[...new Set([...d.saved,w.en])]}))}>{data.saved.includes(w.en)?'✓':'☆ Lưu'}</Button></div>)}</div>{!filtered.length&&<p className="muted">{bank==='review'?'Không có từ đến hạn trong bộ lọc.':'Bộ này chưa có từ phù hợp.'}</p>}</section></>}
 const filtered=words.filter(w=>(!level||w.level===level)&&(!query||rankWords([w],query).length));return <><Head title="Từ vựng" kind="Vocabulary"/><Stats ctx={ctx} kind="Vocabulary"/><Modes modes={[["explore","Khám phá"],["mine","Từ vựng của tôi"]]} mode={tab} M={T}/>{tab==='mine'?<><div className="study-grid"><CardLink title="Ôn từ đến hạn" sub={`${due.length} từ cần ôn · ${vnDay()}`} to="/tu-vung/review" kind="Vocabulary"/><CardLink title="Tất cả từ đã lưu" sub={`${saved.length} từ`} to="/tu-vung/saved" kind="Vocabulary"/></div><section className="study-card"><h2>Bộ từ cá nhân</h2><form className="study-actions" onSubmit={e=>{e.preventDefault();const n=setName.trim();if(!n||sets.some(s=>searchKey(s.name)===searchKey(n))){notify('Tên bộ từ trống hoặc đã tồn tại');return}patch(d=>({customSets:[...(d.customSets||[]),{id:uid(),name:n,words:[]}]})).then(()=>{N('');notify('Đã tạo bộ từ.')}).catch(()=>{})}}><input value={setName} maxLength={50} aria-label="Tên bộ từ mới" required onChange={e=>N(e.target.value)} placeholder="Tên bộ từ mới"/><button className="btn study-primary" type="submit">+ Tạo bộ</button></form>{sets.map(s=><div key={s.id} className="study-set"><div className="study-between"><b>{s.name} · {s.words.length} từ</b><div className="study-actions"><Link to={'/tu-vung/set-'+s.id}>Học bộ</Link><Button onClick={() => openSetEdit(s, 'rename')}>Đổi tên</Button>
      <Button onClick={() => openSetEdit(s, 'remove')}>Xóa bộ</Button></div></div><div className="study-actions">{s.words.map(w=><Button key={w} onClick={()=>patch(d=>({customSets:d.customSets.map(x=>x.id===s.id?{...x,words:x.words.filter(a=>a!==w)}:x)}))}>{w} ×</Button>)}</div></div>)}{data.sets?.length>0&&<p className="muted">Tên bộ cũ V4: {data.sets.join(', ')}. Tạo bộ mới và thêm từ để học theo nội dung thật.</p>}</section>
   {setEdit?.action === 'rename' && <Modal title="Đổi tên bộ từ" close={closeSetEdit}>
     <form className="academic-form" onSubmit={event => { event.preventDefault(); saveSetEdit(); }}>
       <label>Tên bộ từ<input value={nameDraft} onChange={event => setNameDraft(event.target.value)}
         required maxLength={50} disabled={setBusy}/></label>
       {setError && <p className="v6-error" role="alert">{setError}</p>}
       <div className="v6-actions">
         <Button onClick={closeSetEdit} disabled={setBusy}>Hủy</Button>
         <button className="btn study-primary" type="submit" disabled={setBusy || !nameDraft.trim()}>
           {setBusy ? 'Đang lưu…' : 'Lưu tên'}
         </button>
       </div>
     </form>
   </Modal>}
   {setEdit?.action === 'remove' && <ConfirmAction title="Xóa bộ từ" danger confirmLabel="Xóa bộ"
     message={`Xóa bộ “${setEdit.set.name}”? Từ đã lưu và lịch ôn vẫn được giữ.`}
     close={closeSetEdit} onConfirm={saveSetEdit} busy={setBusy} error={setError}/>}
   <section className="study-card"><h2>Từ đã lưu</h2><select aria-label="Chọn bộ từ" value={selected} onChange={e=>S(e.target.value)}><option value="">Chọn bộ để thêm từ</option>{sets.map(s=><option key={s.id} value={s.id}>{s.name}</option>)}</select><div className="study-wordlist">{saved.map(w=><div key={w.id}><button className="study-word" onClick={()=>openDictionary(w.en)}><b>{w.en}</b><small>{w.vi} · Ôn: {data.srs?.[w.en]?.due||'Chưa ôn'}</small></button>{selected&&sets.some(s=>s.id===selected)&&<Button onClick={()=>patch(d=>({customSets:d.customSets.map(s=>s.id===selected?{...s,words:[...new Set([...s.words,w.en])]}:s)}))}>+ Thêm vào bộ</Button>}<Button onClick={()=>patch(d=>({saved:d.saved.filter(x=>x!==w.en)}))}>Bỏ lưu</Button></div>)}</div>{!saved.length&&<p>Chưa có từ. <Button onClick={()=>openDictionary('')}>Tra từ ngay</Button></p>}</section></>:<><div className="study-grid study-quick-links">
     <CardLink title="Ôn từ đến hạn" sub={due.length + ' từ cần ôn'} to="/tu-vung/review" kind="Vocabulary"/>
     <CardLink title="Từ đã lưu" sub={saved.length + ' từ'} to="/tu-vung/saved" kind="Vocabulary"/>
   </div><section className="study-card"><h2>Bộ từ theo trình độ</h2><div className="study-feature-grid">
   {vocabularyLevels.map(level => <CardLink key={level} title={'Từ vựng '+level} icon={level} feature showArrow={false}
     sub={words.filter(word => word.level === level).length+' từ'} to={'/tu-vung/mo-rong-'+level.toLowerCase()}/>)}
 </div></section><section className="study-card"><h2>Học theo chủ đề</h2><div className="study-grid">{vocabTopics.map((t,i)=><CardLink key={t} title={viTopics[i]} sub={words.filter(w=>w.topic===t).length + ' từ'} kind="Vocabulary" showArrow={false} to={'/tu-vung/chu-de-'+slug(t)}/>)}</div></section><section className="study-card"><h2>Kho từ EStudy · {words.length} mục</h2><Filter {...{query,Q,level,L}} count={filtered.length}/><div className="study-wordlist">{filtered.map(w=><div key={w.id}><button className="study-word" onClick={()=>openDictionary(w.en)}><b>{w.en}</b><small>{w.vi} · {w.type}</small></button><span className="study-tag">{w.level||'—'}</span><Button disabled={data.saved.includes(w.en)} onClick={()=>patch(d=>({saved:[...new Set([...d.saved,w.en])]}))}>{data.saved.includes(w.en)?'✓ Đã lưu':'☆ Lưu'}</Button></div>)}</div>{!filtered.length&&<p>Không có từ phù hợp.</p>}</section></>}<History ctx={ctx} kind="Vocabulary"/></>}
export function GrammarPage(ctx) {
  const { parts, data, notify } = ctx;
  const [query, Q] = useState('');
  const [level, L] = useState('');
  const [selection, M] = useStudyMode(ctx, 'choice');
  const lesson = data.materials.find(item => item.id === parts.join('/'));
  if (parts[1] && !lesson) return <Empty back="/ngu-phap"/>;
  if (lesson) {
    const mode = availableMode(lesson, selection);
    return <>
      <Head title={lesson.title} kind="Grammar" sub={[lesson.level, lesson.itemCount + ' câu luyện riêng'].filter(Boolean).join(' · ')}
        back="/ngu-phap"/>
      <section className="study-card">
        <h2>Quy tắc cần nhớ</h2>
        <p className="study-rule study-material-body">{lesson.body}</p>
        {lesson.examples?.length > 0 && <>
          <h3>Ví dụ</h3>
          {lesson.examples.map((text, index) => <div key={index} className="study-example">
            <span>{text}</span><AudioButton {...{ text, data, notify }}>🔊</AudioButton>
          </div>)}
        </>}
        {lesson.notes?.length > 0 && <>
          <h3>Lỗi thường gặp</h3>
          {lesson.notes.map((text, index) => <p key={index} className="study-hint">{text}</p>)}
        </>}
      </section>
      <MaterialModes material={lesson} {...{ mode, M }}/>
      <MaterialRunner material={lesson} {...{ mode, ctx }} back="/ngu-phap"/>
    </>;
  }

  const filtered = visible(data.materials).filter(item => includes(item.title, query) && (!level || item.level === level));
  return <>
    <Head title="Ngữ pháp" kind="Grammar"/>
    <Stats ctx={ctx} kind="Grammar"/>
    <section className="study-card">
      <h2>Chủ điểm ngữ pháp</h2>
      <Filter {...{ query, Q, level, L }} count={filtered.length}/>
      {[...new Set(filtered.map(item => item.level))].map(groupLevel => <section className="study-catalog-section" key={groupLevel || 'general'}>
        <h3>{!groupLevel || groupLevel === '—' ? 'Ôn tổng hợp' : 'Trình độ ' + groupLevel}</h3>
        <div className="study-grid">{filtered.filter(item => item.level === groupLevel).map(item =>
          <CardLink key={item.id} title={item.title} sub={item.itemCount + ' câu · Lý thuyết và bài tập'}
            tag={data.done.includes(item.id) ? 'Đã học' : undefined} kind="Grammar" to={'/' + item.id} showArrow={false}/>)}
        </div>
      </section>)}
      {!filtered.length && <p className="study-empty">Chưa có chủ điểm phù hợp.</p>}
    </section>
    <History ctx={ctx} kind="Grammar"/>
  </>;
}

export function PronunciationPage(ctx) {
  const { parts, data, patch, notify } = ctx;
  const [selection, M] = useStudyMode(ctx, 'imitate');
  const [query, Q] = useState('');
  const [savingAccent, setSavingAccent] = useState(false);
  async function changeAccent(accent) {
    if (accent === data.accent) return;
    setSavingAccent(true);
    try {
      await patch({ accent });
      notify('Đã đổi giọng học mặc định toàn hệ thống sang ' + accent + '.');
    } catch {} finally { setSavingAccent(false); }
  }

  // Normalize copied hashes for IPA names, which can arrive with lower-case escape sequences.
  const id = parts[1] ? 'phat-am/' + normalizeSoundRoute(parts[1]) : '';
  const lesson = data.materials.find(item => item.id === id);
  if (parts[1] && !lesson) return <Empty back="/phat-am"/>;
  if (lesson) {
    const mode = availableMode(lesson, selection);
    return <>
      <Head title={lesson.title} kind="Pronunciation" sub={lesson.topic} back="/phat-am"/>
      <section className="study-card">
        <div className="study-between"><h2>Vị trí miệng và luồng hơi</h2><span className="study-ipa">/{lesson.symbol}/</span></div>
        <p className="study-rule study-material-body">{lesson.body}</p>
        {lesson.pairs.map(({ en, vi }, index) => <div className="study-example" key={index}>
          <b>{en}</b><AudioButton text={en} {...{ data, notify }}>🔊 Nghe</AudioButton>
          {vi && <><span>Đối chiếu: {vi}</span><AudioButton text={vi} {...{ data, notify }}>🔊</AudioButton></>}
        </div>)}
      </section>
      <MaterialModes material={lesson} {...{ mode, M }}/>
      <MaterialRunner material={lesson} {...{ mode, ctx }} back="/phat-am"/>
    </>;
  }

  const rows = visible(data.materials).filter(sound => includes([sound.symbol, sound.title, sound.pairs[0]?.en, sound.topic].join(' '), query));
  return <>
    <Head title="Phát âm" kind="Pronunciation"/>
    <Stats ctx={ctx} kind="Pronunciation"/>
    <section className="study-card">
      <div className="study-between"><h2>Bảng âm IPA & âm cuối</h2>
        <Modes modes={[['Anh-Anh', 'Anh-Anh'], ['Anh-Mỹ', 'Anh-Mỹ']]} mode={data.accent} M={changeAccent} disabled={savingAccent}/>
      </div>
      <Filter {...{ query, Q }} count={rows.length}/>
      <div className="study-sound-groups">{[...new Set(rows.map(sound => sound.topic))].map(group =>
        <section className="study-sound-group" key={group || 'general'}>
          <h3>{group || 'Luyện tổng hợp'}</h3>
          <div className="study-sounds">{rows.filter(sound => sound.topic === group).map(sound => {
            const example = sound.pairs[0]?.en;
            return <div className="study-sound" key={sound.id}>
              <a href={'#/' + sound.id}><b>/{sound.symbol}/</b><small>{example}</small></a>
              {example && <AudioButton text={example} {...{ data, notify }}>
                Nghe<span className="study-sr-only"> {example}</span>
              </AudioButton>}
            </div>;
          })}</div>
        </section>)}
      </div>
      {!rows.length && <p className="study-empty">Không tìm thấy âm phù hợp.</p>}
    </section>
    <History ctx={ctx} kind="Pronunciation"/>
  </>;
}

function normalizeSoundRoute(value) {
  try {
    const symbol = decodeURIComponent(value);
    return symbol === 'iː' ? 'i-long' : encodeURIComponent(symbol);
  } catch { return value; }
}

export function ReadingPage(ctx) {
  const { parts, data, notify, openDictionary } = ctx;
  const [query, Q] = useState('');
  const [level, L] = useState('');
  const [selection, M] = useStudyMode(ctx, 'comprehension');
  const [bilingual, B] = useState(false);
  if (parts[1] === 'tung-cau') return <TranslationPage ctx={ctx}/>;

  const lesson = data.materials.find(item => item.id === parts.join('/'));
  if (parts[1] && !lesson) return <Empty back="/luyen-dich-thuat"/>;
  if (lesson) {
    const mode = availableMode(lesson, selection);
    const fullText = lesson.pairs.map(pair => pair.en).join(' ');
    return <>
      <Head title={lesson.title} kind="Reading" back="/luyen-dich-thuat"
        sub={[lesson.level, lesson.topic, fullText.trim().split(/\s+/).length + ' từ'].filter(Boolean).join(' · ')}/>
      {mode !== 'translate' && <section className="study-card">
        <div className="study-between"><h2>Bài đọc</h2><div className="study-actions">
          <AudioButton text={fullText} {...{ data, notify }}>🔊 Nghe toàn bài</AudioButton>
          <Button onClick={() => B(!bilingual)}>{bilingual ? 'Ẩn bản dịch' : 'Hiện bản dịch'}</Button>
        </div></div>
        {lesson.pairs.map(({ en, vi }, index) => <div className="study-paragraph" key={index}>
          <p className="study-material-body">{en.split(/(\p{L}[\p{L}\p{M}]*(?:['’\-‐‑]\p{L}[\p{L}\p{M}]*)*)/u).map((word, n) =>
            /^\p{L}/u.test(word) ? <button key={n} className="study-inline-word" onClick={() => openDictionary(word)}>{word}</button>
              : <React.Fragment key={n}>{word}</React.Fragment>)}</p>
          {bilingual && <p className="muted study-material-body">{vi || 'Chưa có bản dịch.'}</p>}
          <AudioButton text={en} {...{ data, notify }}>🔊 Nghe đoạn {index + 1}</AudioButton>
        </div>)}
        <div className="study-actions">{lesson.examples?.map((word, index) =>
          <Button key={index} onClick={() => openDictionary(word)}>{word} ↗</Button>)}</div>
        <small>Chạm vào từ để tra ngay bằng cú EStudy.</small>
      </section>}
      <MaterialModes material={lesson} {...{ mode, M }}/>
      <MaterialRunner material={lesson} {...{ mode, ctx }} back="/luyen-dich-thuat"/>
    </>;
  }

  const filtered = visible(data.materials).filter(item => item.id.startsWith('luyen-dich-thuat/bai-doc/') &&
    includes(item.title + ' ' + (item.topic || ''), query) && (!level || item.level === level));
  return <>
    <Head title="Đọc & dịch" kind="Reading" action={{ to: '/luyen-dich-thuat/tung-cau/theo-bai', label: 'Luyện dịch từng câu' }}/>
    <Stats ctx={ctx} kind="Reading"/>
    <section className="study-card">
      <h2>Thư viện bài đọc</h2>
      <Filter {...{ query, Q, level, L }} count={filtered.length}/>
      <div className="study-reading-grid">{filtered.map(article => <a key={article.id} className="study-tile study-reading-tile"
        href={'#/' + article.id}>
        <span className="study-tag">{article.level || 'Tổng hợp'} · {article.itemCount} đoạn</span>
        <b>{article.title}</b>
        <p>{article.pairs[0]?.en}</p>
        <span className="study-reading-action">Mở bài đọc <span aria-hidden="true">→</span></span>
      </a>)}</div>
      {!filtered.length && <p className="study-empty">Không có bài đọc phù hợp.</p>}
    </section>
    <History ctx={ctx} kind="Reading"/>
  </>;
}

function TranslationPage({ ctx }) {
  const { data, parts } = ctx;
  const requested = parts[2] === 'theo-bai' ? '' : parts.join('/');
  const all = data.materials.filter(item => item.id.startsWith('luyen-dich-thuat/tung-cau/'));
  const rows = visible(all);
  const initial = all.find(item => item.id === requested) ?? rows.find(item => item.level === data.level) ?? rows[0];
  const [selected, setSelected] = useState(initial?.id);
  const lesson = all.find(item => item.id === selected);
  if (!lesson) return <Empty back="/luyen-dich-thuat" msg="Chưa có bộ câu để luyện dịch."/>;
  const options = lesson.isArchived ? [lesson, ...rows] : rows;
  return <>
    <Head title="Luyện dịch từng câu" kind="Reading" back="/luyen-dich-thuat"/>
    <section className="study-card">
      <label>Chọn bộ câu <select value={lesson.id} onChange={event => setSelected(event.target.value)}>
        {options.map(item => <option key={item.id} value={item.id}>{item.title} · {item.level}</option>)}
      </select></label>
      <p>So sánh với bản dịch tham chiếu.</p>
    </section>
    <MaterialRunner material={lesson} mode="translate" ctx={ctx} back="/luyen-dich-thuat"/>
  </>;
}

function subtitleSource(video, language) {
  if (!video.customCaptions) return video.media.replace('.mp4', '') + '-' + language + '.vtt';
  const time = seconds => new Date(seconds * 1000).toISOString().slice(11, 23);
  const text = value => value.replace(/\s+/g, ' ').replaceAll('&', '&amp;').replaceAll('<', '&lt;').replaceAll('>', '&gt;');
  const cues = video.cues.map(cue => time(cue.start) + ' --> ' + time(cue.end) + '\n' + text(cue[language]));
  return 'data:text/vtt;charset=utf-8,' + encodeURIComponent('WEBVTT\n\n' + cues.join('\n\n'));
}

function VideoPlayer({ material, ctx }) {
  const v = material.video;
  const video = useRef(null);
  const end = useRef(null);
  const played = useRef(null);
  const [selection, setMode] = useStudyMode(ctx, 'watch');
  const [openTestMode, setOpenTestMode] = useState(null);
  const activeTest = ctx.data.sessions?.find(row => row.activityId === material.id &&
    row.status === 'InProgress' && row.intent === 'Test');
  const modes = [...(material.isArchived ? [] : [['watch', 'Xem video']]),
    ...practiceModes.Video.filter(([key]) => material.modes.includes(key))];
  const selected = modes.some(([key]) => key === selection) ? selection : modes[0]?.[0];
  const mode = activeTest?.mode ?? openTestMode ?? selected;
  const watching = mode === 'watch';
  const [caption, setCaption] = useState('off');
  const [captionStatus, setCaptionStatus] = useState({});
  const [cue, setCue] = useState(0);
  const [error, setError] = useState('');
  const [transcript, setTranscript] = useState(false);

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
        srcLang={language} label={label} src={subtitleSource(v, language)}/>)}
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
    <Modes modes={modes}
      mode={mode} disabled={Boolean(activeTest || openTestMode)} M={value => { setMode(value); setCaption('off'); setTranscript(false); end.current = null; played.current = null; video.current?.pause(); } }/>
    {!watching && <MaterialRunner material={material} {...{ mode, ctx }} onPlay={play}
      onTestState={open => setOpenTestMode(open ? mode : null)} back="/video"/>}
  </>;
}
const videoReferences = getContent().videos.filter(row => !videoLessons.some(video => video.title === row[0]));

export function VideoPage(ctx) {
  const { parts, data, patch, notify, params } = ctx;
  const [query, Q] = useState('');
  const [level, L] = useState('');
  const [url, U] = useState('');
  const [tab, T] = useState(params.get('tab') === 'cua-toi' ? 'mine' : 'explore');
  useEffect(() => T(params.get('tab') === 'cua-toi' ? 'mine' : 'explore'), [params.get('tab')]);
  const lesson = data.materials.find(item => item.id === parts.join('/'));
  if (parts[1]) {
    if (lesson) return <>
      <Head title={lesson.title} kind="Video" back="/video"
        sub={[lesson.level, lesson.video.duration + ' giây', lesson.itemCount + ' đoạn'].filter(Boolean).join(' · ')}/>
      <VideoPlayer material={lesson} ctx={ctx}/>
    </>;
    const personal = parts[1].startsWith('ca-nhan-') ? data.videos[Number(parts[1].slice(8))] : null;
    const reference = videoReferences.find(row => slug(row[0]) === parts[1]);
    if (!personal && !reference) return <Empty back="/video"/>;
    return <>
      <Head title={reference?.[0] || 'Video cá nhân'} kind="Video" back="/video"/>
      <section className="study-card">
        <p>Chưa có transcript và media được cấp quyền cho bài này.</p>
        {personal && /^https:\/\/(www\.)?(youtube\.com|youtu\.be)\//i.test(personal) &&
          <a href={personal} target="_blank" rel="noreferrer">Mở video ngoài ↗</a>}
      </section>
    </>;
  }

  const ready = visible(data.materials).filter(item => includes(item.title + ' ' + (item.topic || ''), query) && (!level || item.level === level));
  const references = videoReferences.filter(row => includes(row[0], query) && !level);
  function saveLink(event) {
    event.preventDefault();
    try {
      const link = new URL(url);
      if (link.protocol !== 'https:' || !['www.youtube.com', 'youtube.com', 'youtu.be'].includes(link.hostname)) throw Error();
      patch(current => ({ videos: [...new Set([...current.videos, link.href])] }));
      U('');
    } catch { notify('Chỉ hỗ trợ liên kết HTTPS YouTube hợp lệ.'); }
  }

  return <>
    <Head title="Video luyện tập" kind="Video"/>
    <Stats ctx={ctx} kind="Video"/>
    <Modes modes={[['explore', 'Khám phá'], ['mine', 'Video của tôi']]} mode={tab} M={T}/>
    {tab === 'mine' ? <section className="study-card">
      <h2>Video đã lưu</h2>
      <form className="study-actions" onSubmit={saveLink}>
        <input value={url} onChange={event => U(event.target.value)} aria-label="Liên kết YouTube" placeholder="https://youtu.be/…" required/>
        <button type="submit" className="btn study-primary">Lưu liên kết</button>
      </form>
      {data.videos.map((link, index) => <div className="study-between" key={link}>
        <Link to={'/video/ca-nhan-' + index}>{link}</Link>
        <Button onClick={() => patch(current => ({ videos: current.videos.filter(item => item !== link) }))}>Bỏ lưu</Button>
      </div>)}
    </section> : <section className="study-card">
      <h2>Video có bài luyện</h2>
      <Filter {...{ query, Q, level, L }} count={ready.length + references.length}/>
      <div className="study-video-grid">{ready.map(item => <a className="study-tile study-video-tile" href={'#/' + item.id} key={item.id}>
        <div className="study-video-cover"><StudyGlyph kind="Video"/><span>{item.video.duration} giây</span></div>
        <div className="study-video-caption">
          <span className="study-tag">{item.level || 'Tổng hợp'}</span><b>{item.title}</b>
          <small>{item.itemCount} đoạn · {item.modes.length} chế độ luyện</small>
        </div>
      </a>)}</div>
      {!ready.length && !references.length && <p className="study-empty">Không có video phù hợp.</p>}
      {references.length > 0 && <>
        <h3>Danh mục tham khảo · chưa có media</h3>
        <div className="study-grid">{references.map(row => <CardLink key={row[0]} title={row[0]}
          sub={row[1] + ' · Chưa có bài luyện'} to={'/video/' + slug(row[0])} kind="Video"/>)}
        </div>
      </>}
    </section>}
    <History ctx={ctx} kind="Video"/>
  </>;
}

export function RoadmapStudy({ data }) {
  const pack = typingPath(data.materials, data.level);
  if (!pack) return <Empty back="/go-cau" msg="Chưa có bài gõ trong lộ trình tự học."/>;
  const lessons = visible(pack.lessons);
  const finished = lessons.filter(lesson => data.done.includes(lesson.id)).length;
  const percent = Math.round(100 * finished / lessons.length);
  return <>
    <Head title="Lộ trình học tập" kind="Roadmap" sub={['Trình độ ' + data.level, 'Mục tiêu ' + data.targetLevel].join(' · ')}
      action={{ to: '/go-cau/' + pack.id, label: 'Mở lộ trình gõ câu' }}/>
    <section className="study-card study-roadmap">
      <div className="study-roadmap-meter">
        <h2>Lộ trình tự học {pack.level}</h2>
        <strong>{percent}%</strong>
        <p>{finished}/{lessons.length} bài gõ đã học</p>
        <progress aria-label="Tiến độ lộ trình gõ câu" value={finished} max={lessons.length}/>
        <div className="study-actions"><Link to="/ngu-phap">Ngữ pháp</Link><Link to="/tu-vung">Từ vựng</Link></div>
      </div>
      <LessonPath lessons={lessons} done={data.done}/>
    </section>
  </>;
}
