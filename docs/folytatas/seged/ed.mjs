import fs from 'fs';
export const ed=(p,...r)=>{let s=fs.readFileSync(p,'utf8');for(const [a,b,all] of r){const re=a instanceof RegExp;if(re?!a.test(s):!s.includes(a)){console.error('NINCS: '+p+': '+String(a).slice(0,90));continue;}s=all&&!re?s.split(a).join(b):s.replace(a,()=>b);}fs.writeFileSync(p,s);};
