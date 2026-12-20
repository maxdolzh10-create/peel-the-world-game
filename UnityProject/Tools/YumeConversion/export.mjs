import { readFile, writeFile } from 'node:fs/promises';
import { stripTypeScriptTypes } from 'node:module';
import { dirname, join, resolve } from 'node:path';
import { fileURLToPath, pathToFileURL } from 'node:url';
import * as T from 'three';

const here=dirname(fileURLToPath(import.meta.url));
const source=resolve(process.argv[2] || join(here,'models.ts'));
const output=resolve(process.argv[3] || join(here,'YumeModels.json'));
const script=join(here,'models.generated.mjs');
await writeFile(script,stripTypeScriptTypes(await readFile(source,'utf8'),{mode:'strip'}));
const { models }=await import(pathToFileURL(script).href);
const beacon=models[0].getObjectByName('Beacon').clone(true);
beacon.position.set(0,0,0); beacon.quaternion.identity(); beacon.scale.setScalar(1);
const selection=[['Cottage',models[1]],['Lighthouse',beacon],['AutoReel',models[3]],
  ['Station',models[4]],['Journal',models[5]]];
const round=x=>Math.round(x*100000)/100000;
const vec=new T.Vector3(), normal=new T.Vector3(), normalMatrix=new T.Matrix3();
const result=[];
for(const [name,root] of selection){
  root.updateMatrixWorld(true);
  const drum=root.getObjectByName('Drum_X');
  const pivot=drum ? drum.getWorldPosition(new T.Vector3()) : new T.Vector3();
  const parts=new Map();
  root.traverse(obj=>{
    if(!obj.isMesh) return;
    let moving=false;
    for(let p=obj;p && p!==root;p=p.parent) if(p.name==='Drum_X') moving=true;
    const mat=obj.material;
    const color=mat.color.getHex(T.SRGBColorSpace);
    const emission=mat.emissive ? mat.emissive.getHex(T.SRGBColorSpace) : 0;
    const strength=mat.emissiveIntensity||0;
    const key=[moving,color,emission,strength].join('_');
    if(!parts.has(key)) parts.set(key,{moving,color,emission,strength,positions:[],normals:[],triangles:[]});
    const part=parts.get(key), geo=obj.geometry;
    const positions=geo.getAttribute('position');
    if(!geo.getAttribute('normal')) geo.computeVertexNormals();
    const normals=geo.getAttribute('normal');
    const offset=part.positions.length/3;
    normalMatrix.getNormalMatrix(obj.matrixWorld);
    for(let i=0;i<positions.count;i++){
      vec.fromBufferAttribute(positions,i).applyMatrix4(obj.matrixWorld);
      if(moving) vec.sub(pivot);
      part.positions.push(round(vec.x),round(vec.y),round(-vec.z));
      normal.fromBufferAttribute(normals,i).applyMatrix3(normalMatrix).normalize();
      part.normals.push(round(normal.x),round(normal.y),round(-normal.z));
    }
    const index=geo.getIndex(), count=index?index.count:positions.count;
    for(let i=0;i<count;i+=3){
      const a=index?index.getX(i):i,b=index?index.getX(i+1):i+1,c=index?index.getX(i+2):i+2;
      part.triangles.push(offset+a,offset+c,offset+b);
    }
  });
  result.push({name,hasDrum:!!drum,pivot:[round(pivot.x),round(pivot.y),round(-pivot.z)],parts:[...parts.values()]});
}
await writeFile(output,JSON.stringify({models:result}));
for(const model of result) console.log(model.name,model.parts.length,'material groups');
