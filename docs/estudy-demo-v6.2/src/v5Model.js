// Browser-only domain helpers. API/SQL must revalidate every command.
export const TYPES=['Practice','Placement Test','Skill Assessment','Practice Exam','Final Assessment'];
export const SKILLS=['Grammar','Vocabulary','Reading','Listening'];
export const money=n=>Number(n||0).toLocaleString('vi-VN')+' ₫';
export const vnDay=(d=new Date())=>new Intl.DateTimeFormat('sv-SE',{timeZone:'Asia/Ho_Chi_Minh',year:'numeric',month:'2-digit',day:'2-digit'}).format(d);
export const price=c=>Math.max(0,Number(c?.price)||0);
export const isEnrolled=(enrollments,email,courseId)=>enrollments.some(e=>e.email===email&&e.courseId===courseId);
export function grant(enrollments,email,courseId,source,id,at){return isEnrolled(enrollments,email,courseId)?enrollments:[...enrollments,{id,email,courseId,source,at}];}
export function grade(attempt){const qs=attempt.questions;let total=0,earned=0;const skills={};for(const q of qs){const w=attempt.type==='Practice'?1:Number(q.weight)||1;const s=skills[q.skill]??={earned:0,total:0,count:0};total+=w;s.total+=w;s.count++;if(attempt.answers[q.id]===q.correct){earned+=w;s.earned+=w;}}return {score:total?earned/total*100:0,earned,total,skills};}
export function finalize(attempt,now=Date.now()){if(attempt.status==='submitted')return attempt;const result=grade(attempt);return {...attempt,...result,status:'submitted',submittedAt:new Date(now).toISOString(),reason:attempt.deadline&&now>=attempt.deadline?'Hết giờ':'Đã nộp',passed:attempt.type==='Placement Test'||attempt.type==='Practice'?null:result.score>=attempt.pass};}
export function validateQuestion(q){return Boolean(q.text.trim()&&q.options.length>=2&&q.options.every(s=>s.trim())&&new Set(q.options).size===q.options.length&&q.options.includes(q.correct)&&SKILLS.includes(q.skill));}
export function eligibleExam(e,owner,bank){return !!(e.title.trim()&&e.questionIds.length&&new Set(e.questionIds).size===e.questionIds.length&&e.questionIds.every(id=>bank.some(q=>q.id===id&&q.owner===owner&&!q.archived&&validateQuestion(q)))&&e.minutes>=1&&e.minutes<=180&&e.limit>=1&&e.limit<=20&&e.pass>=0&&e.pass<=100&&(e.type!=='Skill Assessment'||SKILLS.includes(e.skill)));}
