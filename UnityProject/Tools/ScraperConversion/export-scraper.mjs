import { readFile,writeFile } from 'node:fs/promises';
import { stripTypeScriptTypes } from 'node:module';
import { dirname,join,resolve } from 'node:path';
import { fileURLToPath,pathToFileURL } from 'node:url';
import * as T from 'three';

const here=dirname(fileURLToPath(import.meta.url));
const source=resolve(process.argv[2]||join(here,'model.ts'));
const output=resolve(process.argv[3]||join(here,'ScraperMKII.json'));
// The source canvas is only used for the steel finish. Unity generates that texture on import.
globalThis.document={createElement(){return {getContext(){return {
  createLinearGradient(){return {addColorStop(){}}},fillRect(){}
}}}}};
const script=join(here,'scraper.generated.mjs');
await writeFile(script,stripTypeScriptTypes(await readFile(source,'utf8'),{mode:'strip'}));
const { model,defaults }=await import(pathToFileURL(script).href);
const root=model(defaults); root.updateMatrixWorld(true);
const groups=new Map(),v=new T.Vector3(),n=new T.Vector3(),nm=new T.Matrix3();
const round=x=>Math.round(x*1000000)/1000000;
root.traverse(obj=>{
  if(!obj.isMesh)return;
  const m=obj.material,g=obj.geometry;
  if(!groups.has(m))groups.set(m,{color:m.color.getHex(T.SRGBColorSpace),metallic:m.metalness,
    roughness:m.roughness,emission:m.emissive.getHex(T.SRGBColorSpace),strength:m.emissiveIntensity||0,
    textured:!!m.map,positions:[],normals:[],uv:[],triangles:[]});
  const part=groups.get(m),p=g.getAttribute('position'),normal=g.getAttribute('normal'),uv=g.getAttribute('uv');
  const offset=part.positions.length/3;
  nm.getNormalMatrix(obj.matrixWorld);
  for(let i=0;i<p.count;i++){
    v.fromBufferAttribute(p,i).applyMatrix4(obj.matrixWorld);
    // Orient the blade along Unity's forward axis and change handedness.
    part.positions.push(round(-v.z),round(v.y),round(-v.x));
    n.fromBufferAttribute(normal,i).applyMatrix3(nm).normalize();
    part.normals.push(round(-n.z),round(n.y),round(-n.x));
    let u=uv?uv.getX(i):0,w=uv?uv.getY(i):0;
    if(m.map){u=u*.48+.8;w=w*.25+.5;}
    part.uv.push(round(u),round(w));
  }
  const index=g.getIndex(),count=index?index.count:p.count;
  for(let i=0;i<count;i+=3){
    const a=index?index.getX(i):i,b=index?index.getX(i+1):i+1,c=index?index.getX(i+2):i+2;
    part.triangles.push(offset+a,offset+c,offset+b);
  }
});
await writeFile(output,JSON.stringify({parts:[...groups.values()]}));
console.log('Scraper MK-II:',groups.size,'materials');
