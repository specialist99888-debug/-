"""Flight 17. Pose the original uniform in welded space before restoring UV splits.
Coordinates are centimetres, +X right in the portrait, +Z towards customers.
The original file and its albedo atlas are read only.
"""
import numpy as np
from pathlib import Path
import struct
import sys
from scipy.sparse import coo_matrix
from scipy.sparse.csgraph import connected_components
from scipy.spatial.transform import Rotation
from scipy.interpolate import CubicSpline, PchipInterpolator
sys.path.insert(0,str(Path(__file__).parent.parent))
from cabin_light import graph,bake

def arr(x):
    return np.asarray(x,dtype=float)

def sat(x):
    return np.clip(x,0.,1.)

def unit(x):
    return x/np.maximum(np.linalg.norm(x,axis=-1,keepdims=True),1e-8)

def turn(x=0,y=0,z=0):
    return Rotation.from_euler('xyz',[x,y,z],degrees=True).as_matrix()

def align(a,b):
    a=unit(a);b=unit(b)
    return Rotation.from_rotvec(unit(np.cross(a,b))*np.arccos(np.clip(a@b,-1,1))).as_matrix()

def ramp(a,b,x):
    k=sat((x-a)/(b-a))
    return k*k*(3-2*k)

def blend(a,b,t):
    return a+(b-a)*t[:,None]

X,Y,Z=np.eye(3)
def wrist_basis(axis,normal):
    d=unit(axis)
    s=unit(np.cross(d,normal))
    return np.array([d,s,np.cross(s,d)])

def hand(p,sign,wrist):
    # Local wrist, the side of the index finger and the back of the hand.
    # Roll the two palms independently. Fingers on the writing hand curl
    # around a real pencil. The other glove takes weight on the desk.
    a,s,h=((p*[sign,1,1]-[40.9,9.1,11.4])@wrist_basis(arr([.462,-.812,.356]),arr([.60,.60,.46])).T).T
    if sign>0:
        aim=unit(arr([-.65,-.064,.76]))
        cross=unit(np.cross(aim,Y))
        up=np.cross(cross,aim)
        t=ramp(12,21,a)
        tip=ramp(4,-3,s)
        h=h+-.05*t-2.28*t*(1-tip)-.38*t*tip
        h+=1.2*ramp(4,7,s)*ramp(9,15,a)
        end=wrist+np.outer(a*.846,aim)+np.outer(s*.857,cross)+np.outer(h*.881,up)
        return end
    aim=unit(arr([.622,-.029,.782]))
    axis=unit(-np.cross(aim,Y))
    high=np.cross(aim,axis)
    palm=np.deg2rad(64)
    cross=axis*np.cos(palm)+high*np.sin(palm)
    up=high*np.cos(palm)-axis*np.sin(palm)
    # Fold the four individual knuckles. The thumb and index oppose one
    # another on the shaft, leaving a gap for the graphite tip.
    thumb=ramp(3.55,5.25,s)*ramp(7.7,12.,a)
    index=ramp(.1,.98,s)*(1-thumb)
    little=ramp(-1.6,-4.5,s)
    bend=1.53+little*.26-index*.11
    angle=ramp(10.6,22.,a)*bend*(1-thumb)
    t=np.maximum(a-10.6,0)
    # Average arc velocity over the knuckle, with a second joint near the tip.
    arc=t*(np.sinc(angle/np.pi)-1)
    drop=-t*(1-np.cos(angle))/np.maximum(.00001,angle)
    side=h*np.sin(angle)
    h2=h*np.cos(angle)+drop
    a2=a+arc+side
    s2=s
    h2+=.73*little*ramp(10.,19.,a)
    a2-=.74*index*ramp(14.,21.,a)
    s2=s2-.35*index*ramp(14.,21.,a)
    s2-=3.58*thumb*ramp(8.5,15.,a)
    h2-=1.17*thumb*ramp(10.,15.,a)
    a2+=.58*thumb
    tip=wrist+(np.outer(a2,aim)+np.outer(s2,cross)+np.outer(h2,up))*.836
    return tip

def normals(p,f):
    dp=np.cross(p[f[:,1]]-p[f[:,0]],p[f[:,2]]-p[f[:,0]])
    vn=np.zeros_like(p)
    for k in range(3):np.add.at(vn,f[:,k],dp)
    return unit(vn)

def seat(work):
    src=np.load(work/"uniform.npz")
    p,uv,f=[src[k] for k in ('p','uv','f')]
    P,index=np.unique(p,axis=0,return_inverse=True)
    index=index.ravel()
    F=index[f]
    P=arr(P)*100
    x,y,z=P.T
    size=len(P)
    net,links=graph(P,F)
    def heat(a,k):
        for _ in range(k):
            a=.21*a+.79*(links@a)
        return a
    def branch(mask,seed):
        data=F[mask[F].all(1)]
        m=coo_matrix((np.ones(data.size),(data.ravel(),np.roll(data,1,1).ravel())),shape=(size,size))
        _,tag=connected_components(m,directed=False)
        return tag==tag[np.argmin(np.sum((P-seed)**2,axis=1))]
    hip=arr([0,8,4])
    waist=arr([0,102.7,4.6])
    rot=turn(31.5)
    def lean(points):
        return (points-hip)@rot.T+waist
    def legs(points):
        return points*[1,.995,1]+[0,94.683,1.34]
    body=ramp(-6,21,y)
    # Pelvis moves away from the back edge of the tabletop to balance
    # the forward lean, with the soles of both boots planted.
    q=blend(legs(P),lean(P),body)
    pivot=arr([0,55.8,.4])
    neck=lean(pivot)+[0,.21,.56]
    head=ramp(52.,60.1,y)
    head=np.maximum(head,((z< -8.)&(y>48.)&(x>4.))*ramp(48,55,y))
    head=np.maximum(head,((x< -6.)&(z>9.2))*ramp(51.,56.,y))
    head=ramp(.015,.988,heat(head,4))
    q=blend(q,P-pivot+neck,head)
    tail=heat(head*ramp(-7,-16,z)*ramp(-3,6,x)*ramp(85,77,y),5)
    tail=np.minimum(tail,head)
    # The shoulder seam is continuous, even on the white reflective tape.
    spine=body*(1-head)
    group=np.zeros(size,dtype='u1')
    group[y< -70]=1
    group[head>.6]=2
    group[tail>.34]=3
    pen=np.zeros(size);free=np.zeros(size)
    for sign in (-1,1):
        inside=(x*sign>11.)&(y<36.)&(y> -13)
        sleeve=branch(inside,[sign*29,25,4])
        cap=ramp(13.9,23.1,x*sign)*ramp(29,35.9,y)*ramp(57.,49.,y)
        mask=np.maximum(sleeve,cap)
        shoulder=arr([sign*18.6,46.6,1.4])
        elbow=arr([sign*30.6,23.1,3.54])
        wrist=arr([sign*40.9,9.1,11.4])
        goal=arr([-28.6,105.63,36.75] if sign<0 else [31.3,105.55,37.6])
        target=arr([-22.1,110.85,57.5] if sign<0 else [17.6,104.51,55.3])
        start=lean(shoulder)
        # Allow the rolled sleeve to accordion at the elbow.
        def swing(a,b,c,d,stretch):
            src=b-a;dst=d-c
            t=((P-a)@src)/(src@src)
            t=np.clip(t,-.5,1.25)
            return c+(P-a)@align(src,dst).T+np.outer(t,dst-unit(dst)*np.linalg.norm(src))*stretch
        upper=swing(shoulder,elbow,start,goal,1.)
        lower=swing(elbow,wrist,goal,target,1.)
        mid=(unit(elbow-shoulder)+unit(wrist-elbow))*.5
        bend=(P-elbow)@mid
        chain=blend(upper,lower,ramp(-5.65,5.24,bend))
        along=(P-wrist)@unit(wrist-elbow)
        grip=hand(P,sign,target)
        chain=blend(chain,grip,ramp(-5.4,.4,along))
        w=ramp(.02,.986,heat(mask,9))
        r=ramp(39.2,24.5,y)*w
        spine*=1-r
        chain[:,1]+=ramp(34,40,chain[:,2])*ramp(27,15,y)*.12
        q=blend(q,chain,w)
        group[w>.65]=4 if sign<0 else 5
        group[(along>-3.6)&(w>.8)]=6 if sign<0 else 7
        move=ramp(-18.,-1.,along)*r
        if sign<0:pen=move
        else:free=move
        # The weight of the pilot compresses the lower part of the cuffs.
        seat=(q[:,1]<102.72)&(w>.88)
        q[seat,1]=101.125+1.595*np.exp((q[seat,1]-102.72)/.866)
        print("arm",sign,"shoulder",start.round(2),"elbow",goal,"wrist",target)
    j=1-head-spine-pen-free
    weights=np.stack([j,spine,head-tail,tail,pen,free],axis=1).clip(0,1)
    # Seat the pads of the thumb and index on the six-sided barrel.
    # Their seam is welded to the entire glove, so use a soft exclusion.
    d=q-[-6.4,103.65,64.14]
    axis=unit(arr([-.65,1,.115]))
    across=d-np.outer(d@axis,axis)
    radius=np.linalg.norm(across,axis=1)
    q+=unit(across)*(np.maximum(.445-radius,0)*(group==6))[:,None]
    print("neck",neck,"eyes",neck+arr([0,14,13]))
    return P,q,index,F,uv,weights,group

def export(work):
    P,q,ii,F,uv,weights,group=seat(work)
    n=normals(q,F)
    # Use the original smooth normals in almost-rigid regions.
    source=np.load(work/"uniform.npz")
    old=np.zeros_like(n)
    np.add.at(old,ii,source['n'])
    chin=weights[:,2]+weights[:,3]
    blendN=unit(blend(n,unit(old),ramp(.82,.99,chin)*.9))
    n=unit(blend(blendN,unit(old),ramp(-12.,-30.,P[:,1])*.8))
    assert np.isfinite(n).all() and (np.linalg.norm(n,axis=1)>.91).all()
    loss=bake(q*10,n,F,graph(P,F)[1])
    indices=source['f']
    # Select the largest influences only, ordered for every Unity preset.
    selected=np.argsort(-weights,axis=1)[:,:2]
    strength=np.take_along_axis(weights,selected,axis=1)
    skin=np.c_[selected,np.rint(strength[:,0]/np.maximum(.0001,strength.sum(1))*255.),group].astype('u1')
    assert (skin[:,2]>=127).all()
    # The authoring portrait is mirrored in Unity object space. Wind it once
    # here, preserving the original orientation of the UV islands.
    flip=arr([-1,1,1])
    tex=uv.copy();tex[:,1]=1-tex[:,1]
    vertex=np.c_[q[ii]*flip*.01,n[ii]*flip,tex,P[ii],loss[ii]]
    with (work/'MiraDispatch.bytes').open('wb') as out:
        out.write(struct.pack('<III',0x3449524d,len(vertex),indices.size))
        out.write(vertex.astype('<f4').tobytes())
        out.write(skin[ii].tobytes())
        out.write(indices[:,::-1].astype('<i4').tobytes())
    np.savez(work/"posed.npz",q=q,n=n,uv=tex,ii=ii,tri=indices,skin=skin,faces=F)
    print("exported",len(vertex),"verts",len(indices),"faces",len(F))

if __name__=="__main__":
    export(Path(sys.argv[1]))
