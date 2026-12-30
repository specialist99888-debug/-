"""Adapt the supplied textured Mira-stylized.glb. Preserve the actual UVs,
portrait and clothes. The file hash also pins our skinning landmarks.
"""
import sys
import json
import struct
from pathlib import Path
import numpy as np


def mesh(filepath):
    source = Path(filepath)
    with source.open('rb') as f:
        magic, version, length, size, kind = struct.unpack('<4s4I', f.read(20))
        if (magic, version, kind) != (b'glTF', 2, 0x4e4f534a):
            raise ValueError('Expected binary glTF 2.0')
        data = json.loads(f.read(size))
        size, kind = struct.unpack('<II', f.read(8))
        if kind != 0x004e4942:
            raise ValueError('Missing binary data')
        content = f.read(size)
    def view(i):
        part = data['bufferViews'][i]
        offset = part.get('byteOffset', 0)
        return memoryview(content)[offset:offset+part['byteLength']]
    def accessor(i):
        a = data['accessors'][i]
        elem = {'SCALAR':1,'VEC2':2,'VEC3':3}[a['type']]
        dtype = {5126:'<f4',5125:'<u4',5123:'<u2'}[a['componentType']]
        return np.frombuffer(view(a['bufferView']),dtype=dtype,count=a['count']*elem,
                             offset=a.get('byteOffset', 0)).reshape(-1,elem)
    prim = data['meshes'][0]['primitives'][0]
    attr = prim['attributes']
    albedo = data['materials'][prim['material']]['pbrMetallicRoughness']['baseColorTexture']['index']
    image = data['images'][data['textures'][albedo]['source']]
    return (accessor(attr['POSITION']),accessor(attr['NORMAL']),accessor(attr['TEXCOORD_0']),
            accessor(prim['indices']).reshape(-1,3),view(image['bufferView']))
import subprocess
import hashlib

HASH='eb0f2b4eda222042724a803df172ba76e930dc4af3bbbed8120320d3040ddd7e'

def optimize(file,work):
    work.mkdir(exist_ok=True,parents=True)
    if hashlib.sha256(file.read_bytes()).hexdigest()!=HASH:
        raise ValueError("This rig and its measurements belong to Mira-stylized.glb")
    p,n,uv,f,albedo=mesh(file)
    (work/'MiraCoat.jpg').write_bytes(albedo)
    # Retain clean faces around the lips, eyes, finger joints and earring.
    # Shared seams must carry identical weights even if the UVs differ.
    x,y,z=p.T
    hero=((y>.57)&(y<.752)&(np.abs(x)<.096)&(z>.094))
    priority=hero*2.+((y>.545)|(np.abs(x)>.369))*1.
    p.astype('<f4').tofile(work/'base.pos')
    np.c_[n,uv,n*priority[:,None]].astype('<f4').tofile(work/'detail.attr')
    f.astype('<u4').tofile(work/'source.idx')
    subprocess.run(['node',str(Path(__file__).with_name('reduce.mjs')),str(work)],check=True)
    simp=np.fromfile(work/'pilot.idx',dtype='<u4').reshape(-1,3)
    # After decimation some thin UV islands collapse to paired opposite
    # triangles, each pair sharing an otherwise unused third point. Keeping
    # either one makes black needles on the outline and cancels normals.
    welded=np.unique(p,axis=0,return_inverse=True)[1].ravel()
    query=np.sort(welded[simp],axis=1)
    _,key,count=np.unique(query,axis=0,return_inverse=True,return_counts=True)
    simp=simp[count[key.ravel()]==1]
    v,tris=np.unique(simp,return_inverse=True)
    np.savez(work/"uniform.npz",p=p[v],n=n[v],uv=uv[v],f=tris.reshape(-1,3).astype('i'))
    print('compact vertices',len(v),'faces',len(tris.reshape(-1,3)))

if __name__=="__main__":
    optimize(Path(sys.argv[1]),Path(sys.argv[2]))
