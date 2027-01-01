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
const forestry=!online||process.argv.includes('--forest');
// Full reliable events in addition to movement deltas. Only observe the
// server; no camera, device, game client or synthetic checkpoint is needed.
function fieldEvent(seat,b){
 assert(b.length<=2049);
 if(b[1]===6){assert.equal(b[2],3);seat.ops=true;return}
 if(b[1]===8){
  assert.equal(b.length,15);
  for(const off of [3,7,11])assert(Number.isFinite(b.readFloatLE(off)));
  seat.effects++;return
 }
 if(b[1]!==7)return;
 assert.equal(b[2],4,'woodland edition');
 assert(b[3]<=100,'rage');assert(b[6]<=2,'instinct');
 let p=7+8+(b[6]===0?0:24)+12+6*5;
 // Public tests run a new contract and never use the rack.
 assert.deepEqual([...b.subarray(p,p+3)],[1,1,1]);p+=3;
 for(let i=0;i<9;i++)assert.equal(b[p++],0);
 let count=0,species=0;
 const animals=[];
 for(let i=0;i<18;i++){
  const kind=b[p++];if(!kind)continue;
  assert(kind<=4);count++;species|=1<<kind;
  assert(b[p]<=7);
  assert(Math.abs(b.readInt16LE(p+2))<=30000);
  assert(Math.abs(b.readInt16LE(p+4))<=30000);
  assert(Number.isFinite(b.readFloatLE(p+11)));
  animals.push({index:i,kind,serial:b[p+1],x:b.readInt16LE(p+2),z:b.readInt16LE(p+4),health:b[p+15]});
  p+=16;
 }
 assert.equal(p+18+4,b.length,'tape and stare');
 assert.equal(b[p+3],0,'no unsolicited hunt at camp');
 seat.forest++;seat.animals=animals;
 if(count>=3){
  seat.maxCount=Math.max(seat.maxCount,count);
  seat.species|=species;
  seat.shared.push(b);
  if(seat.shared.length>36)seat.shared.shift();
 }
}
function sameHerd(team){
 return team[0].shared.some(snapshot=>team.every(q=>q.ops&&q.shared.some(b=>snapshot.equals(b))));
}
class Seat{
 constructor(i,pass=randomBytes(16).toString('hex')){
  this.grove=forestry;
  this.forest=this.species=this.maxCount=this.effects=0;this.ops=false;this.shared=[];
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
 cmd(op,extra={}){this.s.send(JSON.stringify({v:12,grove:this.grove||undefined,op,name:this.name,pass:this.pass,...extra}))}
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
  if(this.classic&&b[0]===2)assert(![6,7,8].includes(b[1]),'new-only event in classic room');
  else if(forestry&&b[0]===2)fieldEvent(this,b);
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
  const ms=v=>v.length?Math.round(median(v))+"ms":"pending";
  console.log("slot",this.room?.slot,"frames",this.frames,"save count",this.saved,"time",this.time.toFixed(2),"net",ms(this.delays),"frame",ms(gaps),"bytes",this.bytes)
 }
}
async function test(){
 let first=new Seat(0);let t0=now();
 await first.connect();first.cmd('create',{open:testOpen});
 await until(()=>first.room?.ready&&first.gather,"create world",75000);
 console.log('World ready in',Math.round(now()-t0),'ms',first.room.region);
 const code=first.room.code;assert.match(code,/^[A-Z2-9]{8}$/);
 if(!online&&forestry){
  const legacy=new Seat(9);legacy.grove=false;legacy.expected=true;
  await legacy.connect();legacy.cmd('list');await until(()=>legacy.list,'legacy directory');
  assert(!legacy.list.rooms.some(r=>r.Code===code));
  legacy.cmd('quick');await until(()=>legacy.problem,'legacy quick');
  assert.equal(legacy.problem,'empty');legacy.problem=null;
  legacy.cmd('join',{code});await until(()=>legacy.problem,'legacy room guard');
  assert.equal(legacy.problem,'version');legacy.s.close();
  console.log('PASS older clients cannot enter the new hunt');
 }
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
 if(forestry){
  await until(()=>team.every(q=>q.species===30&&q.maxCount>=9)&&sameHerd(team),'six seats looking at one herd');
  console.log('PASS six matching forest frames, four species, 3 traps,',first.maxCount,'animals');
 }
 await first.leave();await until(()=>team[1].room.leader===1,'leader succession');
 let back=new Seat(0,first.pass);await back.connect();back.cmd('join',{code});
 await until(()=>back.room?.slot===0&&back.time>=first.time,'reconnect');
 console.log('Host migration, live movement and reconnect PASS');
 team[0]=back;
 if(forestry){
  await until(()=>back.frames>=4&&back.maxCount>=9&&sameHerd(team),'reconnected client receives the same forest');
  console.log('PASS reconnect shares the same herd and supplies');
 }
 const latest=team[5];for(let p of team){await p.leave();p.info();assert.ok(p.save)}
 const baseline=latest.savedTime;
 await delay(35);
 let again=new Seat(5,latest.pass);await again.connect();
 again.cmd('resume',{save:latest.save});
 await until(()=>again.gather&&again.room.ready,'cold resume',70000);
 assert(again.room.code===code&&again.room.slot===5&&again.room.leader===5);
 assert.equal(again.room.id,latest.room.id);assert.equal(Math.floor(again.time),baseline);
 if(forestry){
  // Compare before time starts. A newly generated herd can have the same size.
  await until(()=>again.ops&&again.animals?.length>=9,'frozen woodland on resume');
  for(const old of latest.animals){
   const same=again.animals.find(a=>a.index===old.index);
   assert(same&&same.serial===old.serial&&same.kind===old.kind&&same.health===old.health,'same individual returned');
   assert(Math.hypot(old.x-same.x,old.z-same.z)<25*4,'animal did not relocate');
  }
  console.log('PASS saved animal identities, health and positions restored before countdown');
 }
 again.cmd('start');await until(()=>!again.gather&&again.time>baseline+.8,'resumed time');
 if(forestry){
  await until(()=>again.ops&&again.maxCount>=latest.maxCount&&again.species===30,'saved forest after cold restart');
  console.log('PASS restored forest,',again.maxCount,'animals after restart');
 }
 await again.leave();again.info();
 console.log("PASS New Unity process restored campaign and crew progress");
}
// Optional one-off migration test. A pair of synthetic clients finish
// leaving the old server before a human operator deploys the new one. The
// checkpoint stays in RAM. This test never triggers a deployment itself.
const cross=process.argv.includes('--across-release');
async function health(){
 const endpoint=new URL('/healthz',url);endpoint.protocol='https:';
 endpoint.searchParams.set('check',String(Date.now()));
 const response=await fetch(endpoint,{cache:'no-store',signal:AbortSignal.timeout(12000)});
 assert(response.ok);const data=await response.json();assert.equal(data.version,12);
 return data;
}
async function classic(){
 if(cross){
  assert(online&&forestry&&!testOpen);
  const h=await health();assert.equal(h.build,4);assert.equal(h.workers,0);
 }
 // Deliberately omit the new client flag, as in 0.11.0. No user slots.
 const old=new Seat(0);old.grove=false;old.classic=true;
 await old.connect();old.cmd('create',{open:!cross});
 await until(()=>old.room?.ready&&old.gather,'classic room',75000);
 const code=old.room.code;
 const guest=new Seat(1);guest.classic=true;
 await guest.connect();guest.cmd('list');await until(()=>guest.list,'classic directory');
 assert(!guest.list.rooms.some(r=>r.Code===code));
 guest.cmd('join',{code});await until(()=>guest.room?.ready&&guest.gather,'direct invitation');
 old.cmd('start');await until(()=>!old.gather&&!guest.gather,'classic start');
 old.input(76);guest.input(76);
 await until(()=>old.time>=1.2&&guest.time>=1.2,'classic landing',18000);
 await guest.leave();await old.leave();assert.ok(old.save);
 console.log('PASS classic compatibility, invite and exit without invisible field events');
 if(cross){
  console.log('PASS private build 4 save in memory. All seats left. Awaiting build 5.');
  const untilTime=now()+20*60*1000;
  let ready=false;
  do{
   await delay(12000);
   try{const h=await health();ready=h.build===5&&h.workers===0;}catch{}
  }while(!ready&&now()<untilTime);
  assert(ready,'new build not available for migration test');
 }
 const upgrade=new Seat(0,old.pass);
 await upgrade.connect();upgrade.cmd('resume',{save:old.save});
 await until(()=>upgrade.gather&&upgrade.room?.ready&&upgrade.ops,'upgrade classic checkpoint',75000);
 assert.equal(upgrade.room.id,old.room.id);assert.equal(Math.floor(upgrade.time),old.savedTime);
 upgrade.cmd('start');await until(()=>!upgrade.gather&&upgrade.time>old.savedTime+.8&&upgrade.species===30&&upgrade.maxCount>=9,'classic to forest');
 await upgrade.leave();assert.ok(upgrade.save);
 const legacy=new Seat(0,old.pass);legacy.expected=true;legacy.grove=false;
 await legacy.connect();legacy.cmd('resume',{save:upgrade.save});await until(()=>legacy.problem,'cannot downgrade');
 assert.equal(legacy.problem,'version');legacy.s.close();
 console.log('PASS classic migration at same timestamp, new wildlife and no accidental downgrade');
}
try{if(!cross)await test();if(cross||!online&&forestry)await classic()}finally{for(let p of people){clearInterval(p.timer);p.s?.close()}}
