export const DAYS=['Thứ 2','Thứ 3','Thứ 4','Thứ 5','Thứ 6','Thứ 7','Chủ nhật'];
export const DEFAULT_SCHEDULES=[{id:'s-office',courseId:'paid-a2',days:[1,3,5],start:'19:00',end:'20:30',note:'Buổi học nhóm trực tuyến',url:''},{id:'s-daily',courseId:'daily',days:[2,4],start:'19:00',end:'20:00',note:'Thực hành giao tiếp cùng lớp',url:''}];
export const validateSchedule=s=>!!s.courseId&&Array.isArray(s.days)&&s.days.length>0&&s.days.every(d=>Number.isInteger(d)&&d>=1&&d<=7)&&new Set(s.days).size===s.days.length&&/^([01]\d|2[0-3]):[0-5]\d$/.test(s.start)&&/^([01]\d|2[0-3]):[0-5]\d$/.test(s.end)&&s.start<s.end&&(!s.url||/^https:\/\/[^\s/]+(?:\/[^\s]*)?$/i.test(s.url));
export const scheduleLabel=s=>`${[...s.days].sort((a,b)=>a-b).map(d=>DAYS[d-1]).join(', ')} · ${s.start}–${s.end} (UTC+7)`;
export const visibleSchedules=(rows,courses,enrollments,email)=>rows.filter(s=>courses.some(c=>c.id===s.courseId&&c.state==='Đã xuất bản')&&enrollments.some(e=>e.courseId===s.courseId&&e.email===email));
