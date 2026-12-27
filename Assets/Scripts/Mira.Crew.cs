using System.IO;
using UnityEngine;
using UnityEngine.Rendering;
using V=UnityEngine.Vector3;

internal sealed partial class Mira
{
    // Baked rest pose from the pilot's GLB. The UV seams remain split, but
    // share normals and weights. Only the hands use the desk's reference frame.
    void FlightModel(){
        var model=Resources.Load<TextAsset>("Pilot17");
        using var r=new BinaryReader(new MemoryStream(model.bytes,false));
        int tag=r.ReadInt32(),n=r.ReadInt32(),count=r.ReadInt32();
        if(tag!=0x4152494d||n<1||n>150000||count<3||count%3!=0||
           r.BaseStream.Length!=12L+36L*n+4L*count)throw new InvalidDataException("Pilot mesh");
        Transform[] bones={root,spine,head,tail};
        var bind=new Matrix4x4[bones.Length];
        for(int i=0;i<bind.Length;i++)bind[i]=bones[i].worldToLocalMatrix*root.localToWorldMatrix;
        V ReadPoint()=>new(r.ReadSingle(),r.ReadSingle(),r.ReadSingle());
        var pos=new V[n];var normals=new V[n];var uv=new Vector2[n];
        for(int i=0;i<n;i++){
            pos[i]=ReadPoint();normals[i]=ReadPoint();uv[i]=new Vector2(r.ReadSingle(),r.ReadSingle());
        }
        var weights=new BoneWeight[n];
        for(int i=0;i<n;i++){
            // Keep the strongest influences first, including on low quality presets.
            int a=r.ReadByte()*4,b=r.ReadByte()*4+1,c=r.ReadByte()*4+2,d=r.ReadByte()*4+3;
            float total=(a+b+c+d-6)/4;
            if(total==0)throw new InvalidDataException("Pilot weight");
            if(a<b)(a,b)=(b,a);
            if(c<d)(c,d)=(d,c);
            if(a<c)(a,c)=(c,a);
            if(b<d)(b,d)=(d,b);
            if(b<c)(b,c)=(c,b);
            weights[i]=new BoneWeight{boneIndex0=a%4,boneIndex1=b%4,boneIndex2=c%4,boneIndex3=d%4,
                weight0=(a/4)/total,weight1=(b/4)/total,weight2=(c/4)/total,weight3=(d/4)/total};
        }
        int[] tris=new int[count];
        for(int i=0;i<count;i++)tris[i]=r.ReadInt32();
        var mesh=new Mesh{name="Мира  Рейс 17",indexFormat=IndexFormat.UInt32,vertices=pos,
            normals=normals,uv=uv,bindposes=bind,boneWeights=weights,triangles=tris};
        mesh.RecalculateBounds();
        var bounds=mesh.bounds;bounds.Expand(.18f);
        var skin=root.gameObject.AddComponent<SkinnedMeshRenderer>();
        skin.bones=bones;skin.rootBone=root;skin.sharedMesh=mesh;
        skin.localBounds=bounds;skin.quality=SkinQuality.Bone4;
        skin.sharedMaterial=new Material(Resources.Load<Shader>("Woodcut"));
        skin.shadowCastingMode=ShadowCastingMode.TwoSided;
        var props=new MaterialPropertyBlock();
        props.SetFloat("_PilotCut",4f);
        props.SetTexture("_FlightColour",Resources.Load<Texture2D>("Pilot17Colour"));
        skin.SetPropertyBlock(props);
    }
}
