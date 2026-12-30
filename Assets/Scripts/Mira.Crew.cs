using System.IO;
using UnityEngine;
using UnityEngine.Rendering;
using V=UnityEngine.Vector3;

internal sealed partial class Mira
{
    SkinnedMeshRenderer pilotBody;
    MaterialPropertyBlock expression;
    static readonly int gazeId=Shader.PropertyToID("_Gaze");
    void Expression(float gap,float across,float up,float hello,float beat){
        var next=new Vector4(Mathf.Clamp(-across*.021f,-.68f,.68f),
            Mathf.Clamp(up*.021f,-.51f,.37f),gap,hello+.68f*beat);
        expression.SetVector(gazeId,next);
        pilotBody.SetPropertyBlock(expression);
    }
    void FlightModel(){
        var model=Resources.Load<TextAsset>("MiraDispatch");
        using var r=new BinaryReader(new MemoryStream(model.bytes,false));
        int tag=r.ReadInt32(),n=r.ReadInt32(),count=r.ReadInt32();
        if(tag!=0x3449524d||n<1||n>150000||count<3||count%3!=0||
           r.BaseStream.Length!=12L+52L*n+4L*count)throw new InvalidDataException("Pilot mesh");
        Transform[] bones={root,spine,head,tail,scribe,rest};
        var bind=new Matrix4x4[bones.Length];
        for(int i=0;i<bind.Length;i++)bind[i]=bones[i].worldToLocalMatrix*root.localToWorldMatrix;
        V ReadPoint()=>new(r.ReadSingle(),r.ReadSingle(),r.ReadSingle());
        var pos=new V[n];var normals=new V[n];var uv=new Vector2[n];var landmarks=new Vector4[n];
        for(int i=0;i<n;i++){
            pos[i]=ReadPoint();normals[i]=ReadPoint();uv[i]=new Vector2(r.ReadSingle(),r.ReadSingle());
            landmarks[i]=new Vector4(r.ReadSingle(),r.ReadSingle(),r.ReadSingle(),r.ReadSingle());
        }
        var weights=new BoneWeight[n];
        var groups=new Color32[n];
        for(int i=0;i<n;i++){
            int a=r.ReadByte(),b=r.ReadByte();
            if(a>=bones.Length||b>=bones.Length)throw new InvalidDataException("Pilot joint");
            float w=r.ReadByte()/255f;
            weights[i]=new BoneWeight{boneIndex0=a,boneIndex1=b,weight0=w,weight1=1-w};
            groups[i]=new Color32(r.ReadByte(),0,0,255);
        }
        int[] tris=new int[count];
        for(int i=0;i<count;i++)tris[i]=r.ReadInt32();
        var mesh=new Mesh{name="Мира  Рейс 17",indexFormat=IndexFormat.UInt32,vertices=pos,
            normals=normals,uv=uv,colors32=groups,bindposes=bind,boneWeights=weights,triangles=tris};
        mesh.SetUVs(1,landmarks);
        mesh.RecalculateBounds();
        var bounds=mesh.bounds;bounds.Expand(.225f);
        var skin=root.gameObject.AddComponent<SkinnedMeshRenderer>();
        skin.bones=bones;skin.rootBone=root;skin.sharedMesh=mesh;
        skin.localBounds=bounds;skin.quality=SkinQuality.Bone2;
        skin.sharedMaterial=new Material(Resources.Load<Shader>("CabinPilot")) {
            mainTexture=Resources.Load<Texture2D>("MiraCoat")
        };
        skin.shadowCastingMode=ShadowCastingMode.TwoSided;
        pilotBody=skin;
        expression=new MaterialPropertyBlock();
    }
}
