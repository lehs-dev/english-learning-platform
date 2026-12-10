import {getContent} from './content';
export {levels,life,work,topics,topicVi,people,slug} from './baseData';
export let {modules,words,sentences,grammar,questions,videos,teachers,plan,chapters}=getContent();
export function refreshContent(){({modules,words,sentences,grammar,questions,videos,teachers,plan,chapters}=getContent())}
