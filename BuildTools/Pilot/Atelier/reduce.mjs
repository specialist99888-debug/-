import fs from 'node:fs';
import {MeshoptSimplifier as sim} from 'meshoptimizer';
await sim.ready;
const dir=process.argv[2]+'/';
function read(type,file) {
    const b=fs.readFileSync(dir+file);
    return new type(b.buffer,b.byteOffset,b.byteLength/type.BYTES_PER_ELEMENT);
}
const p=read(Float32Array,'base.pos'), f=read(Uint32Array,'source.idx');
const surface=read(Float32Array,'detail.attr');
const weights=[.009,.009,.009,.23,.23,.006,.006,.006];
const [idx,error]=sim.simplifyWithAttributes(f,p,3,surface,weights.length,weights,
    null,3*89800,.014,['RegularizeLight','PreserveFolds']);
fs.writeFileSync(dir+'pilot.idx',Buffer.from(idx.buffer,idx.byteOffset,idx.byteLength));
console.log('Reduced faces',idx.length/3,'error',error);
