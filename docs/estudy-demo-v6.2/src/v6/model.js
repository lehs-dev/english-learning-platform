export const KEY='estudy-v6-state';
export const TYPES=['Practice','Placement Test','Skill Assessment','Practice Exam','Final Assessment'];
export const SKILLS=['Grammar','Vocabulary','Reading','Listening'];
export const BLOCKS=['Text','Document','Video','Audio','Typing','Vocabulary','Grammar','Reading','IPA','PracticeRef','SharedResourceRef'];
export const PERMISSIONS={Dashboard:['DASHBOARD_VIEW'],Users:['USER_VIEW','STUDENT_CREATE','TEACHER_CREATE','USER_UPDATE','USER_STATUS_MANAGE','USER_TYPE_CHANGE'],Administration:['ADMIN_ACCOUNT_VIEW','ADMIN_ACCOUNT_MANAGE','ROLE_VIEW','ROLE_MANAGE','ROLE_ASSIGN'],Resources:['RESOURCE_VIEW','RESOURCE_CREATE','RESOURCE_UPDATE','RESOURCE_PUBLISH','RESOURCE_ARCHIVE'],CMS:['CMS_VIEW','CMS_UPDATE','CMS_PUBLISH'],Courses:['COURSE_VIEW','COURSE_REVIEW','COURSE_SUSPEND','COURSE_TRANSFER','ENROLLMENT_VIEW'],Schedule:['SCHEDULE_VIEW'],Results:['LEARNING_RESULT_VIEW'],Commerce:['ORDER_VIEW','REFUND_MANAGE','REVENUE_VIEW'],Support:['TICKET_VIEW','TICKET_HANDLE'],Reports:['REPORT_VIEW','AUDIT_VIEW']};
export const ALL_PERMISSIONS=Object.values(PERMISSIONS).flat();
export const SUPER_ONLY=['ADMIN_ACCOUNT_MANAGE','ROLE_MANAGE','ROLE_ASSIGN'];
export const DEPS=Object.fromEntries(Object.values(PERMISSIONS).flatMap(group=>group.slice(1).filter(p=>!['ROLE_VIEW','ROLE_MANAGE','ROLE_ASSIGN','ENROLLMENT_VIEW','AUDIT_VIEW'].includes(p)).map(p=>[p,group[0]])));
export const uid=()=>{if(globalThis.crypto?.randomUUID)return globalThis.crypto.randomUUID();const b=globalThis.crypto.getRandomValues(new Uint8Array(16));b[6]=(b[6]&15)|64;b[8]=(b[8]&63)|128;const hex=Array.from(b,x=>x.toString(16).padStart(2,'0')).join('');return `${hex.slice(0,8)}-${hex.slice(8,12)}-${hex.slice(12,16)}-${hex.slice(16,20)}-${hex.slice(20)}`};
export const iso=(t=Date.now())=>new Date(t).toISOString();
export const time=x=>Date.parse(x);
export const day=(x=Date.now())=>new Date(Number(x)+7*3600000).toISOString().slice(0,10);
export const fmt=x=>x?new Date(x).toLocaleString('vi-VN',{timeZone:'Asia/Ho_Chi_Minh'}):'—';
export const money=x=>Number(x||0).toLocaleString('vi-VN')+' ₫';
export const get=(rows,id)=>rows.find(x=>x.id===id);
export const user=(s,id)=>get(s.users,id);
export const byEmail=(s,email)=>s.users.find(u=>u.email===email?.toLowerCase());
export const isSuper=(s,id)=>user(s,id)?.type==='Admin'&&user(s,id)?.status==='Active'&&user(s,id).roleIds.includes('super');
export function permissions(s,id){const u=user(s,id);if(u?.status!=='Active'||u.type!=='Admin')return [];if(isSuper(s,id))return ALL_PERMISSIONS;return [...new Set(s.roles.filter(r=>r.active&&u.roleIds.includes(r.id)).flatMap(r=>r.permissions))].filter(p=>!SUPER_ONLY.includes(p));}
export const can=(s,id,p)=>permissions(s,id).includes(p);
export class DomainError extends Error{constructor(code,message){super(message);this.code=code;}}
export function check(condition,message,code='VALIDATION'){if(!condition)throw new DomainError(code,message)}
export function need(s,id,type){const u=user(s,id);check(u?.status==='Active'&&(!type||u.type===type),'403 · Tài khoản không có quyền hoặc không hoạt động','FORBIDDEN');return u}
export function requirePermission(s,id,p){need(s,id,'Admin');check(can(s,id,p),'403 · Thiếu quyền '+p,'FORBIDDEN')}
export function entity(rows,id){const x=get(rows,id);check(x,'404 · Không tìm thấy dữ liệu','NOT_FOUND');return x}
export const published=(s,c)=>get(s.versions,c?.publishedVersionId);
export const draft=(s,c)=>s.versions.filter(v=>v.courseId===c?.id&&v.reviewStatus!=='Approved').at(-1);
export const activeEnrollments=(s,cid)=>s.enrollments.filter(e=>e.courseId===cid&&e.accessStatus==='Active');
export const enrollment=(s,uid,cid)=>s.enrollments.find(e=>e.studentId===uid&&e.courseId===cid);
export function windowStatus(s,c,now=Date.now()){const v=published(s,c);if(c.publicationStatus!=='Published'||!v||c.registrationClosed||user(s,c.ownerId)?.status!=='Active'||now>time(v.registrationClosesAt))return 'Closed';if(now<time(v.registrationOpensAt))return 'NotOpen';if(activeEnrollments(s,c.id).length>=v.capacity)return 'Full';return 'Open'}
export function phase(v,now=Date.now()){return !v||now<time(v.startsAt)?'Upcoming':now>time(v.endsAt)?'Ended':'Ongoing'}
export function canLearn(s,id,cid){const c=get(s.courses,cid);return user(s,id)?.status==='Active'&&user(s,id)?.type==='Student'&&['Published','Archived'].includes(c?.publicationStatus)&&enrollment(s,id,cid)?.accessStatus==='Active'}
export function learn(s,id,cid){need(s,id,'Student');check(canLearn(s,id,cid),'403 · Không có quyền học khóa này','FORBIDDEN');return enrollment(s,id,cid)}
export function own(s,id,cid){need(s,id,'Teacher');const c=entity(s.courses,cid);check(c.ownerId===id,'403 · Không thuộc khóa phụ trách','FORBIDDEN');return c}
export const lessons=v=>v?.sections?.flatMap(x=>x.lessons)||[];
export const blocks=v=>lessons(v).flatMap(l=>l.blocks);
export const required=v=>lessons(v).filter(l=>l.required);
export const progress=(s,e)=>{const req=required(published(s,get(s.courses,e.courseId)));return req.length?Math.round(req.filter(l=>s.progress.some(p=>p.enrollmentId===e.id&&p.lessonId===l.id)).length/req.length*100):0};
export const latestSubmission=(s,rid)=>s.submissions.filter(x=>x.recipientId===rid).at(-1);
export const recipientDue=(a,r)=>r.extendedDueAt||a.dueAt;
export function recipientState(s,r,now=Date.now()){const a=get(s.assignments,r.assignmentId),sub=latestSubmission(s,r.id);return {status:a.status==='Withdrawn'?'Withdrawn':sub?(sub.feedbackPublishedAt||sub.autoScore!=null?'Graded':'Submitted'):r.startedAt?'InProgress':'NotStarted',overdue:!sub&&now>time(recipientDue(a,r)),late:!!sub&&time(sub.submittedAt)>time(sub.dueSnapshot)}}
export function revenue(s,courseIds=null,from='',to=''){const rows=s.transactions.filter(t=>t.status==='Success'&&(!courseIds||courseIds.includes(get(s.orders,t.orderId)?.courseId))&&(!from||day(time(t.occurredAt))>=from)&&(!to||day(time(t.occurredAt))<=to));const gross=rows.filter(t=>t.type==='Payment').reduce((a,t)=>a+t.amount,0),refund=rows.filter(t=>t.type==='Refund').reduce((a,t)=>a+t.amount,0);return {gross,refund,net:gross-refund}}
export const validUrl=x=>typeof x==='string'&&(/^https:\/\/[^\s]+$/i.test(x)||/^\/media\/[\w.-]+$/.test(x));
export function validatePayload(type,p){check(p&&typeof p==='object','Thiếu nội dung');if(type==='Typing')check(Array.isArray(p.pairs)&&p.pairs.length&&p.pairs.every(x=>x.length===2&&x.every(t=>t.trim())),'Cần cặp câu EN–VI hợp lệ');else if(type==='Vocabulary')check(Array.isArray(p.words)&&p.words.length&&p.words.every(w=>w.en?.trim()&&w.vi?.trim()),'Cần từ và nghĩa');else if(['Document','Video'].includes(type))check(validUrl(p.url),'URL HTTPS hoặc media mẫu hợp lệ');else if(type==='Audio')check(validUrl(p.url)||p.text?.trim(),'Cần audio hoặc văn bản TTS');else if(type==='IPA')check(p.text?.trim()&&p.example?.trim(),'Cần âm và từ mẫu');else check(p.text?.trim(),'Nội dung không được trống');}
export function blockData(s,b){if(b.resourceVersionId){const rv=get(s.resourceVersions,b.resourceVersionId),r=get(s.resources,rv?.resourceId);return {type:r?.type,payload:rv?.payload,title:rv?.title}}return {type:b.type,payload:b.payload,title:b.title}}
export const requiresRun=(s,b)=>['Typing','PracticeRef'].includes(blockData(s,b).type);
export function validateQuestion(q){check(q.stem?.trim()&&SKILLS.includes(q.skill)&&q.options?.length>=2&&q.options.every(x=>x.trim())&&new Set(q.options).size===q.options.length&&q.options.includes(q.correct)&&q.explanation?.trim()&&Number.isFinite(q.weight)&&q.weight>0,'Câu hỏi/đáp án/trọng số/lời giải không hợp lệ');check(!['Reading','Listening'].includes(q.skill)||q.stimulus?.trim(),'Cần ngữ liệu đọc/nghe');}
export function grade(a){let earned=0,total=0;const skills={};for(const q of a.questions){let k=skills[q.skill]??={earned:0,total:0};k.total+=q.weight;total+=q.weight;if(a.answers[q.id]===q.correct){earned+=q.weight;k.earned+=q.weight}}return {earned,total,percent:total?100*earned/total:0,skills}}
export function publicCourse(s,c,now=Date.now()){if(c.publicationStatus!=='Published')return null;const v=published(s,c);if(!v)return null;return {id:c.id,ownerId:c.ownerId,author:user(s,c.ownerId)?.name,title:v.title,description:v.description,level:v.level,topic:v.topic,skills:v.skills,objectives:v.objectives,benefits:v.benefits,price:v.price,capacity:v.capacity,seats:v.capacity-activeEnrollments(s,c.id).length,window:windowStatus(s,c,now),startsAt:v.startsAt,endsAt:v.endsAt,registrationOpensAt:v.registrationOpensAt,registrationClosesAt:v.registrationClosesAt,sections:v.sections.map(sec=>({id:sec.id,title:sec.title,lessons:sec.lessons.map(l=>({id:l.id,title:l.title,required:l.required}))}))}}
export function publicCatalog(s,now=Date.now()){return s.courses.map(c=>publicCourse(s,c,now)).filter(Boolean)}
export const overlap=(a,b)=>time(a.startAt)<time(b.endAt)&&time(b.startAt)<time(a.endAt);

export const LEGACY_COLLECTIONS=['grammarNotes','chapters','sounds','articles','words','sentences','grammar','questions','videos','plan'];
