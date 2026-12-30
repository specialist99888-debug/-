// End-to-end test through the same public WebSocket API used by players.
// Keep room codes, credentials and checkpoint contents in process memory.
import assert from 'node:assert/strict';
import {randomBytes} from 'node:crypto';
import {inflateRawSync} from 'node:zlib';
import {setTimeout as delay} from 'node:timers/promises';
const url=process.argv[2]||"ws://127.0.0.1:18370/play";
const online=url.startsWith('wss:');
const testOpen=process.argv.includes('--open');
const people=[];
const now=()=>performance.now();
async function until(test,label,ms=12000){
 const deadline=now()+ms;
 do{if(test())return;await delay(15)}while(now()<deadline);
 throw new Error("Timeout: "+label);
}
class Seat{
 constructor(i,pass=randomBytes(16).toString('hex')){
  this.name='Бригада '+(i+1);this.pass=pass;this.seq=0;this.bytes=0;this.frames=0;this.saved=0;this.stamps=[];this.delays=[];this.pulses=new Map();people.push(this)
 }
 async connect(){
  const s=this.s=new WebSocket(url);s.binaryType="arraybuffer";
  s.onmessage=e=>this.receive(e.data);
  s.onclose=()=>{this.off=true;clearInterval(this.timer)};
  await new Promise((ok,no)=>{s.onopen=ok;s.onerror=no});
  this.timer=setInterval(()=>this.ping(),650);
  this.ping()
 }
 ping(){
  if(this.s.readyState!==1)return;
  const id=Math.floor(now())>>>0;
  let m=Buffer.alloc(7);m[0]=10;m.writeUInt32LE(id,1);m.writeUInt16LE(Math.min(5000,Math.round(this.delays.at(-1)||0)),5);this.s.send(m);this.pulses.set(id,now());
 }
 cmd(op,extra={}){this.s.send(JSON.stringify({v:12,op,name:this.name,pass:this.pass,...extra}))}
 input(action=0,z=0){
  let b=Buffer.alloc(16);b[0]=4;b.writeInt8(z,2);b[8]=255;b[9]=action;b.writeUInt32LE(++this.seq,12);this.s.send(b)
 }
 receive(d){
  if(typeof d==='string'){
   let msg=JSON.parse(d);
   if(msg.op==='error'){this.problem=msg.why;if(!this.expected)throw Error('Rejected '+msg.why+' in '+Math.round(now())+'ms')}
   if(msg.op==='party')this.room=msg;
   if(msg.op==='list')this.list=msg;
   if(msg.op==='bye')this.done=true;
   return;
  }
  let b=Buffer.from(d);this.bytes+=b.length;
  if(b[0]===10){let stamp=b.readUInt32LE(1);this.delays.push(now()-this.pulses.get(stamp));this.pulses.delete(stamp)}
  if(b[0]===5){this.saved++;this.savedTime=b.readInt32LE(6);this.save=b.subarray(11).toString('base64')}
  if(b[0]===3)this.voice=true;
  if(b[0]!==1)return;
  let n=b.readUInt16LE(5);
  if(!b[7])this.state=inflateRawSync(b.subarray(8));
  else for(let j=8;j<b.length;){
   const start=b.readUInt16LE(j),size=b[j+2];j+=3;
   assert.ok(size>0&&start+size<=n&&j+size<=b.length);
   b.copy(this.state,start,j,j+size);j+=size
  }
  assert.equal(this.state.length,n);assert.equal(this.state[0],1);
  this.gather=this.state[1]!==0;this.time=this.state.readFloatLE(3);this.frames++;this.stamps.push(now());
 }
 async leave(){
  if(this.off)return;
  this.cmd('leave');await until(()=>this.done,'checkpoint on exit',5000);
  this.s.close();await until(()=>this.off,'close')
 }
 info(){
  const median=v=>[...v].sort((a,b)=>a-b)[Math.floor(v.length/2)];
  const gaps=this.stamps.slice(1).map((t,j)=>t-this.stamps[j]);
  console.log("slot",this.room?.slot,"frames",this.frames,"save count",this.saved,"time",this.time.toFixed(2),"net",Math.round(median(this.delays))+"ms","frame",Math.round(median(gaps))+"ms","bytes",this.bytes)
 }
}
async function test(){
 let first=new Seat(0);let t0=now();
 await first.connect();first.cmd('create',{open:testOpen});
 await until(()=>first.room?.ready&&first.gather,"create world",75000);
 console.log('World ready in',Math.round(now()-t0),'ms',first.room.region);
 const code=first.room.code;assert.match(code,/^[A-Z2-9]{8}$/);
 let team=[first];
 for(let i=1;i<6;i++){
  const p=new Seat(i);await p.connect();team.push(p);
  if(i===1){
   p.cmd('list');await until(()=>p.list,'list');
   assert.equal(p.list.rooms.some(r=>r.Code===code),testOpen);
   if(testOpen)assert.equal(p.list.rooms.find(r=>r.Code===code).Count,1);
   console.log(testOpen?'Public directory listing PASS':'Unlisted room privacy PASS')
  }
  p.cmd('join',{code});await until(()=>p.room?.ready&&p.gather,'seat '+i)
 }
 let refused=new Seat(9);await refused.connect();refused.expected=true;
 refused.cmd('join',{code});await until(()=>refused.problem,'capacity');assert.equal(refused.problem,'full');refused.s.close();
 team[2].cmd('start');await delay(590);assert(team.every(p=>p.gather));
 first.cmd('start');await until(()=>team.every(p=>!p.gather),'start');
 for(let p of team.slice(0,4))p.input(76);
 await until(()=>team.every(p=>p.time>.2),'land',18000);
 for(let i=0;i<42;i++){
  for(let p of team)p.input(0,i<25?1:0);
  await delay(33)
 }
 await first.leave();await until(()=>team[1].room.leader===1,'leader succession');
 let back=new Seat(0,first.pass);await back.connect();back.cmd('join',{code});
 await until(()=>back.room?.slot===0&&back.time>=first.time,'reconnect');
 console.log('Host migration, live movement and reconnect PASS');
 team[0]=back;
 const latest=team[5];for(let p of team){await p.leave();p.info();assert.ok(p.save)}
 const baseline=latest.savedTime;
 await delay(35);
 let again=new Seat(5,latest.pass);await again.connect();
 again.cmd('resume',{save:latest.save});
 await until(()=>again.gather&&again.room.ready,'cold resume',70000);
 assert(again.room.code===code&&again.room.slot===5&&again.room.leader===5);
 assert.equal(again.room.id,latest.room.id);assert.equal(Math.floor(again.time),baseline);
 again.cmd('start');await until(()=>!again.gather&&again.time>baseline+.8,'resumed time');
 await again.leave();again.info();
 console.log("PASS New Unity process restored campaign and crew progress");
}
try{await test()}finally{for(let p of people){clearInterval(p.timer);p.s?.close()}}
