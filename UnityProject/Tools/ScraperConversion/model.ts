import * as T from 'three'
import {RoundedBoxGeometry} from 'three/examples/jsm/geometries/RoundedBoxGeometry.js'
export type Settings={color:string; light:string; on:boolean; blade:number}
export const defaults:Settings={color:'#ff6819',light:'#37eaff',on:true,blade:0}
export function model(s:Settings){
 const root=new T.Group()
 const paint=(color:string,metalness=.25,roughness=.38)=>new T.MeshStandardMaterial({color,metalness,roughness})
 const shell=paint(s.color,.32,.31),dark=paint('#262b33',.52),black=paint('#0c1016'),rubber=paint('#20232a',.09,.64),steel=paint('#adb8c5',.84,.28),silver=paint('#e3eaf1',.78,.22),gun=paint('#555e6b',.74),led=paint(s.on?s.light:'#252933',.1)
 if(s.on){led.emissive.set(s.light);led.emissiveIntensity=1.35}
 const canvas=document.createElement('canvas');canvas.width=canvas.height=512
 const ctx=canvas.getContext('2d')!,shine=ctx.createLinearGradient(0,0,512,210)
 ;['#798295','#f4f6ff','#909bad','#ffffff','#a5adbd'].forEach((color,i)=>shine.addColorStop(i/4,color))
 ctx.fillStyle=shine;ctx.fillRect(0,0,512,512)
 for(let i=0;i<2000;i++){ctx.fillStyle=i%2?'#ffffff22':'#10192818';ctx.fillRect(Math.random()*512,Math.random()*512,1,Math.random()*150)}
 steel.map=new T.CanvasTexture(canvas);steel.map.colorSpace=T.SRGBColorSpace;steel.map.wrapS=steel.map.wrapT=T.RepeatWrapping;steel.map.repeat.set(.48,.25);steel.map.offset.set(.8,.5);steel.map.anisotropy=4
 type M=T.MeshStandardMaterial
 function put(g:T.BufferGeometry,m:M,x:number,y:number,z:number){const mesh=new T.Mesh(g,m);mesh.position.set(x,y,z);root.add(mesh);return mesh}
 function box(m:M,x:number,y:number,z:number,a:number,b:number,c:number,r=.03){return put(r?new RoundedBoxGeometry(a,b,c,2,r):new T.BoxGeometry(a,b,c),m,x,y,z)}
 function ring(m:M,x:number,r:number,w:number,n=48){return put(new T.CylinderGeometry(r,r,w,n),m,x,0,0).rotateZ(Math.PI/2)}
 function plate(m:M,pts:number[][],y:number,h:number,b=.025){const shape=new T.Shape(pts.map(([x,z])=>new T.Vector2(x,-z)));return put(new T.ExtrudeGeometry(shape,{depth:h,bevelThickness:b,bevelSize:b,bevelSegments:3}),m,0,y,0).rotateX(-Math.PI/2)}
 function bolt(x:number,y:number,z:number){for(const [r,h,mat,n] of [[.103,0,black,24],[.076,.014,gun,24],[.04,.026,black,6]] as const)put(new T.CylinderGeometry(r,r,.022,n),mat,x,y+h,z)}
 const w=[1.86,2.23,1.56][s.blade]
 plate(steel,[[-3.42,-w],[-2.08,-1.39],[-1.6,-1.23],[-1.6,1.23],[-2.08,1.39],[-3.42,w]],-.095,.14,.012)
 const edge=box(silver,-3.51,-.057,0,.21,.055,2*w,.012);edge.rotation.z=.32
 if(s.blade===2)for(let i=-9;i<=9;i++)box(steel,-3.66,-.09,i*.16,.18,.05,.12,.01)
 for(const d of [-1,1]){
 box(gun,-2.49,.06,d*1.11,.42,.012,.105);box(black,-2.49,.067,d*1.11,.36,.01,.063)
 }
 box(black,-1.92,.01,0,.65,.42,2.98,.089);box(gun,-2.17,.015,0,.19,.39,3.02,.055)
 box(dark,-1.86,.05,0,.54,.46,2.99,.07)
 const outline=[[-2,-1.34],[-1.85,-1.5],[-1.23,-1.5],[-.39,-.72],[-.18,-.58],[-.18,.58],[-.39,.72],[-1.23,1.5],[-1.85,1.5],[-2,1.34]]
 plate(black,outline,-.24,.4,.07);plate(shell,outline,.01,.33,.06)
 for(const d of [-1,1]){
 bolt(-1.76,.405,d*1.26);bolt(-1.32,.405,d*1.26)
 box(dark,-1.61,.18,d*1.556,.45,.17,.025);box(led,-1.61,.18,d*1.574,.29,.06,.016)
 for(let i=0;i<3;i++)box(black,-1.15+i*.14,.406,d*(.91-i*.128),.075,.018,.31,.009).rotation.y=-d*.28
 }
 box(black,-1.82,.402,0,.166,.032,2.06);box(led,-1.82,.426,0,.072,.035,1.92)
 box(dark,-.59,.165,0,1.85,.78,1.14,.17);box(black,-.53,.39,0,1.51,.38,1,.12)
 box(shell,-.54,.46,0,1.48,.31,.94,.095)
 box(dark,-.54,.622,0,1.12,.026,.594,.013)
 for(let i=0;i<4;i++)box(i===3?gun:led,-.87+i*.218,.641,0,.118,.016,.34,.008).rotation.y=-.27
 for(const d of [-1,1]){box(gun,-.55,.245,d*.571,1.11,.134,.018);box(black,-.55,.245,d*.583,.96,.082,.013)}
 ring(black,1.98,.38,3.74);ring(gun,.35,.5,.42,12);ring(dark,.43,.526,.23,12);ring(shell,.59,.5,.104,12);ring(black,.71,.484,.14);ring(led,.81,.454,.057);ring(gun,.88,.456,.073)
 for(let i=0;i<17;i++){const x=.99+i*.145;const r=.422+.036*Math.cos(i*.39);ring(rubber,x,r,.125);ring(dark,x-.056,r-.005,.015)}
 for(let j=0;j<4;j++){
 const a=j*Math.PI/2;const rail=box(black,2.15,.414*Math.cos(a),.414*Math.sin(a),2.33,.085,.265,.04);rail.rotation.x=a
 const inset=box(gun,2.15,.458*Math.cos(a),.458*Math.sin(a),1.96,.018,.045);inset.rotation.x=a
 }
 ring(black,3.43,.483,.12);ring(shell,3.58,.505,.2,12);ring(dark,3.78,.51,.22,12);ring(gun,3.915,.404,.065,12);ring(black,3.956,.31,.04)
 root.position.x=-.12;return root
}
