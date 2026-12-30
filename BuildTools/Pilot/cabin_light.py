"""Vertex occlusion for the fitted cabin uniform. Units are millimetres."""
import numpy as np
from embreex.rtcore_scene import EmbreeScene
from embreex.mesh_construction import TriangleMesh
from scipy.sparse import coo_matrix,diags

def graph(p,f):
    a,b=f.ravel(),f[:,[1,2,0]].ravel()
    length=np.linalg.norm(p[a]-p[b],axis=1).astype('f')
    net=coo_matrix((length,(a,b)),shape=(len(p),len(p))).tocsr()
    links=net.copy()
    links.data[:]=1.
    mean=(diags(1/np.maximum(1,links.sum(1).A1))@links).tocsr()
    return net,mean

def bake(p,n,f,links,cache=None):
    if cache and cache.is_file():
        return np.load(cache)
    scene=EmbreeScene()
    shape=TriangleMesh(scene,np.ascontiguousarray(p,'f'),np.ascontiguousarray(f,'i'))
    # Hollow sockets and creases keep the stronger contact shadows. Surfaces
    # more than 155 mm away only weakly occlude the light in the cabin.
    samples=96
    total=np.zeros(len(p))
    light=np.zeros(len(p))
    start=(p+.6*n).astype('f')
    for j in range(samples):
        y=2*(j+.5)/samples-1
        radius=np.sqrt(1-y*y)
        v=np.array([radius*np.cos(j*2.39996323),y,radius*np.sin(j*2.39996323)])
        cos=(v*n).sum(1)
        mask=cos>.005
        strength=cos[mask]*(1+.26*y)
        dist=scene.run(start[mask],np.tile(v.astype('f'),(int(mask.sum()),1)),query='DISTANCE')
        total[mask]+=strength
        light[mask]+=strength*np.clip(1-dist/155,0,1)**1.39
    loss=light/np.maximum(.001,total)
    for _ in range(3):
        loss=.3*loss+.7*(links@loss)
    if cache: np.save(cache,loss)
    return loss
