using UnityEngine;
using V=UnityEngine.Vector3;

public sealed partial class Shift
{
    readonly Vector4[] roofs=new Vector4[8],roofTop=new Vector4[2];
    // Match the footprint of each overhead slab. Outdoors remains rainy through a doorway.
    float SetRoofs(V eyePos){
        int count=0;float shelter=0;
        int site=District.Site(eyePos,68);
        V origin=site<0?V.zero:District.Sites[site];
        void Cover(float x,float z,float width,float depth,float top){
            x+=origin.x;z+=origin.z;top+=origin.y;
            roofs[count]=new Vector4(x,z,width*.5f,depth*.5f);
            roofTop[count/4][count%4]=top;count++;
            float edge=Mathf.Min(width*.5f-Mathf.Abs(eyePos.x-x),depth*.5f-Mathf.Abs(eyePos.z-z));
            if(eyePos.y<top)shelter=Mathf.Max(shelter,Mathf.SmoothStep(0,1,Mathf.InverseLerp(-.25f,1.3f,edge)));
        }
        if(site>=0)Cover(Contract.ArchiveOffset.x,Contract.ArchiveOffset.z,6.8f,6.97f,3.54f);
        switch(site){
            case 0:
                Cover(-7.71f,1.84f,13.37f,8.4f,6.51f);
                Cover(5,9,15.151f,10.803f,3.8f);Cover(5,9,13.2f,9.5f,14.4f);break;
            case 1:
                Cover(-14,5.48f,8.72f,8.61f,7);Cover(14,12,8.72f,8.61f,7);Cover(0,19,8.72f,8.61f,9.74f);
                for(int i=0;i<2;i++){
                    var s=Outposts.Station(1,i);Cover(s.x,s.z-.319f,3.35f,2.43f,3.16f);
                }
                break;
            case 2:Cover(4,10.05f,46,36.16f,13);break;
            case 3:Cover(-10.51f,-5.09f,9.373f,9.393f,4.63f);break;
            case 4:Cover(0,2,29.03f,33.092f,7);break;
            case -1:
                if(Contract.Flat(eyePos)<46){
                    Cover(Contract.Lodge.x,Contract.Lodge.z,6.4f,8.8f,5.14f);
                    Cover(Contract.Lodge.x+3.89f,Contract.Lodge.z,2.52f,8.53f,3.43f);
                    Cover(Contract.Bench.x,.155f,5.39f,4.53f,3.755f);
                    Cover(4.755f,1.2f,6.41f,6.21f,3.755f);
                    if(ship&&ship.gameObject.activeSelf)Cover(0,-23,8,11,ship.position.y+7);
                }
                break;
        }
        Shader.SetGlobalInt("_RoofCount",count);
        if(count>0){Shader.SetGlobalVectorArray("_ShelterRect",roofs);Shader.SetGlobalVectorArray("_ShelterTop",roofTop);}
        return shelter;
    }
}
