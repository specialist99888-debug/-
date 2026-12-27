import {MeshoptSimplifier as sim} from 'meshoptimizer';
import fs from 'node:fs';
await sim.ready;
function read(arr,ext){const b=fs.readFileSync('Logs/fit-'+ext+'.bin');return new arr(b.buffer,b.byteOffset,b.byteLength/arr.BYTES_PER_ELEMENT)}
const pos=read(Float32Array,'pos'),idx=read(Uint32Array,'faces'),feat=read(Float32Array,'attrs');
const flags=['RegularizeLight','PreserveFolds'];
let [out,error]=sim.simplifyWithAttributes(idx,pos,3,feat,5,[.014,.014,.014,.52,.52],null,3*94500,0.015,flags);
fs.writeFileSync('Logs/fit-tris.bin',Buffer.from(out.buffer,out.byteOffset,out.byteLength));
console.log(out.length/3, error);
