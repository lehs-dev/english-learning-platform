import {KEY,byEmail} from './model.js';
import {seed} from './seed.js';
import {execute,reconcile,authenticate} from './service.js';
export function readState(){const raw=localStorage.getItem(KEY);if(raw){try{const s=JSON.parse(raw);if(s.schemaVersion===6){s.legacyLibraryVersions||=[];return s}}catch{}}const s=seed();localStorage.setItem(KEY,JSON.stringify(s));return s}
function writeState(s){localStorage.setItem(KEY,JSON.stringify(s));window.dispatchEvent(new CustomEvent('aio-change',{detail:KEY}));return s}
export function syncState(){const s=readState();if(reconcile(s))writeState(s);return s}
export function command(actor,action,input={}){const {state,result}=execute(syncState(),actor,action,input);writeState(state);return result}
export function login(email,password,admin=false){return authenticate(readState(),email,password,admin)}
export const actorFor=email=>byEmail(readState(),email)?.id;
export function reset(){writeState(seed());sessionStorage.removeItem('estudy-v6-admin');localStorage.removeItem('aio-demo')}
export function watch(fn){const listener=e=>{if(!e.key||e.key===KEY||e.detail===KEY)fn()};window.addEventListener('storage',listener);window.addEventListener('aio-change',listener);return()=>{window.removeEventListener('storage',listener);window.removeEventListener('aio-change',listener)}}
