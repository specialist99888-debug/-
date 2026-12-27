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


if len(sys.argv)<2: raise SystemExit("Pass the original orange-jacket-character.glb path")
p,n,uv,f,albedo=mesh(sys.argv[1])
P,inv=np.unique(p,axis=0,return_inverse=True)
inv=inv.ravel()
F=inv[f]
Path("Logs").mkdir(exist_ok=True)

from PIL import Image
import io
texture=np.asarray(Image.open(io.BytesIO(albedo)))
rgb=np.empty_like(P);rgb[inv]=texture[(uv[:,1]*texture.shape[0]).astype(int),(uv[:,0]*texture.shape[1]).astype(int)]
r,g,b=rgb.T
x,y,z=P.T


from scipy.sparse.csgraph import connected_components
from scipy.sparse import coo_matrix
def components(mask):
 a=F[mask[F].all(1)]
 adj=coo_matrix((np.ones(a.size,dtype=np.uint8),(a.flatten(),np.roll(a,1,1).flatten())),shape=(len(P),len(P))).tocsr()
 _,labels=connected_components(adj,directed=False)
 sizes=np.bincount(labels)
 return [labels==k for k in sizes.argsort()[::-1][:12] if sizes[k]>=35]


gloves=((x>.049)&(x<.245)&(y<.273)&(y>.123))|((x<-.061)&(x>-.28)&(y<.18)&(y>.034)&(z>.02))
gloved=gloves&(r>108)&(g>81)&(g>1.75*b)&(r<1.998*g)
skinCandidate=(r>147)&(g>91)&(r<1.66*g)&(b>.63*g)
fore=skinCandidate&(np.abs(x)>.117)&(y>.077)&(y<.332)


# Arm rings at the two points where skin leaves the rolled sleeve.
# Segment in welded position space; UV islands must not split a weight.
from scipy.sparse.csgraph import dijkstra
from scipy.sparse import coo_matrix

a=F.flatten();e=F[:,[1,2,0]].flatten()
diff=P[a]-P[e]
network=coo_matrix((np.sqrt((diff*diff).sum(1)),(a,e)),shape=(len(P),len(P))).tocsr()
del a,e,diff
def morph(mask,width):
    result=mask.copy()
    grow=width>0
    seed=~mask if grow else mask
    seam=(network@seed.astype('f')>0)&~seed
    distances=dijkstra(network,directed=True,indices=np.flatnonzero(seam),min_only=True,limit=abs(width))
    result[distances<=abs(width)]=grow
    return result
def flood(mask):
    return components(mask)[0]
def tidy(mask,radius=.006):
    return morph(morph(mask,radius),-radius*.65)

hands=[flood(gloved&(x<0)),flood(gloved&(x>0))]
# Forearm axes (wrist toward the elbow)
wristA=np.array([-.221,.155,.086])
wristB=np.array([.193,.192,.005])
upperA=np.array([-.304,.275,.032])
upperB=np.array([.279,.29,-.063])
def project(a,b):
    v=b-a; t=(P-a)@v/(v@v)
    offset=P-(a+t[:,None]*v)
    return t, np.sqrt(np.sum(offset*offset,axis=1))
tA,rA=project(wristA,upperA); tB,rB=project(wristB,upperB)
# End in exposed skin on both sides, inside the future cuff.
cutL=(tA>-.18)&(tA<.78)&(rA<.059)
cutR=(tB>-.18)&(tB<.77)&(rB<.057)
cutL=flood(cutL&((x<-.221)|(z>.079)|(y<.168))&((tA>.12)|(rA<.046)))
cutR=flood(cutR&((x>.165)|(z>.017))&((tB>.12)|(rB<.049)))
gloveTrim=gloved&(((x>.059)&(x<.138)&(y>.153)&(y<.26)&(z>.029))|((x<-.106)&(y<.171)&(x>-.176)&(z>.04)))
foreSkin=components(fore)
holes=tidy(hands[0]|hands[1]|gloveTrim|cutL|cutR,.008)|foreSkin[0]|foreSkin[1]
keep=flood(~holes)


from scipy.spatial.transform import Rotation
def rot(x,y=0,z=0):
    return Rotation.from_euler('xyz',[x,y,z],degrees=True).as_matrix()
def smooth(a,b,val):
    t=np.clip((val-a)/(b-a),0,1)
    return t*t*(3-2*t)
def mul(t):
    return np.expand_dims(t,-1)
def blend(a,b,t):
    return a+(b-a)*mul(t)
def norm(a):
    return a/np.maximum(np.linalg.norm(a,axis=-1,keepdims=True),1e-8)
def pt(t):
    return np.array(t,np.float64)
def align(a,b):
    v=np.cross(norm(a),norm(b))
    return Rotation.from_rotvec(norm(v)*np.arccos(norm(a)@norm(b))).as_matrix()
# Preserve a continuous chain of weights across split UV coordinates.
links=network.copy()
links.data[:]=1
from scipy.sparse import diags
links=diags(1/np.maximum(1,links.sum(1).A1))@links
def heat(v,amount=24):
    for k in range(amount):
        v=.08*v+.92*(links@v)
    return v
hip=pt([0,.076,-.023])
centre=pt([.018,.974,.055])
coat=rot(26,0,3.8)
def upper(pos):
    return (pos-hip)@coat.T+centre
body=smooth(-.065,.194,y)
leg=P*np.array([1,.948,1])+pt([.018,.90208,.078])
new=blend(leg,upper(P),body)
pivot=pt([-.012,.615,-.022])
chin=upper(pivot)+pt([-.008,.005,.006])
headTurn=rot(2,2,1.75)
# Free the long locks of hair from motion of the collar.
head=smooth(.544,.617,y)
hair=(r>1.21*g)&(g<84)&(b>.41*g)&(r<178)&(z>.012)&(np.abs(x)<.139)&(np.abs(x+.012)>.062)&(y>.451)&(y<.628)
head=np.maximum(head,hair*smooth(.464,.53,y))
head=heat(head,48)
new=blend(new,(P-pivot)@headTurn.T+chin,head)
weight=np.zeros(len(y))
label=np.zeros(len(y))
for sign in (-1,1):
    shoulder=pt([-.188,.472,-.018] if sign<0 else [.189,.484,-.074])
    reach=pt([-.299,.281,.022] if sign<0 else [.291,.316,-.082])
    goal=pt([-.258,1.065,.395] if sign<0 else [.26,1.075,.394])
    start=upper(shoulder)
    a=reach-shoulder; b2=goal-start
    centerline=(P-shoulder)@a/(a@a)
    spin=align(a,b2)
    shift=(P-shoulder)@spin.T+start+mul(centerline)*(b2-norm(b2)*np.linalg.norm(a))
    arm=components((y>.21)&(y<.377)&(x*sign>.162))[0]
    w=smooth(.154,.256,x*sign)*smooth(.264,.342,y)*smooth(.586,.451,y)
    w=np.maximum(w,arm*smooth(.402,.312,y))
    w=heat(w,44)
    w=smooth(.005,.989,w)
    new=blend(new,shift,w)
    weight+=w
    label+=w*sign
    print('elbow',sign,start.round(3),goal.round(3))
pad=(weight>.78)&(new[:,1]<1.023)
new[pad,1]=1.0113+.0117*np.exp((new[pad,1]-1.023)/.006)
new[:,2]-=smooth(-.41,-.8,y)*.032
new=new.astype('f')
newN=np.zeros_like(new)
slab=F[keep[F].all(1)]
fn=np.cross(new[slab[:,1]]-new[slab[:,0]],new[slab[:,2]]-new[slab[:,0]])
for j in range(3):np.add.at(newN,slab[:,j],fn)
newN=norm(newN)


new[inv].astype('f').tofile('Logs/fit-pos.bin')
np.c_[newN[inv],uv].astype('f').tofile('Logs/fit-attrs.bin')
f[keep[F].all(1)].astype('u4').tofile('Logs/fit-faces.bin')
import subprocess
subprocess.run(['node','BuildTools/Pilot/reduce.mjs'],check=True)

# Compact, loadable runtime mesh. Bone order is hip, spine, head, hair.
game=np.fromfile('Logs/fit-tris.bin',dtype='<u4').reshape(-1,3)
keep_ids, indices=np.unique(game,return_inverse=True)
geom=inv[keep_ids]
# Restrict the ponytail separately, shoulders follow only up to the elbow.
lock=head* np.clip((-z-.113)/.072,0,1)*np.clip((y-.561)/.17,0,1)
spine=body*(1-head)*(1-weight*np.clip((1.37-new[:,1])/.22,0,1))
w=np.stack([1-spine-head,spine,head-lock,lock],axis=1).clip(0,1)
w=np.clip(np.round(w[geom]*255),0,255).astype('u1')
assert len(geom)<100000 and game.size<=3*151000
destination=Path(sys.argv[2]) if len(sys.argv)>2 else Path("Assets/Resources")
with open(destination/'Pilot17.bytes','wb') as stream:
    stream.write(struct.pack('<III',0x4152494d,len(geom),game.size))
    coords=new[geom].copy();coords[:,0]*=-1
    normals=newN[geom].copy();normals[:,0]*=-1
    tex=uv[keep_ids].copy();tex[:,1]=1-tex[:,1]
    stream.write(np.c_[coords,normals,tex].astype('<f4').tobytes())
    stream.write(w.tobytes())
    stream.write(indices.astype('<i4').tobytes())
(destination/'Pilot17Colour.jpg').write_bytes(albedo)
print('Exported',len(geom),'vertices,',len(indices),'faces')
