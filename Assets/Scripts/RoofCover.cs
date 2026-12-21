using UnityEngine;
using V=UnityEngine.Vector3;

public sealed partial class Shift
{
    readonly Vector4[] roofs=new Vector4[4];
    // Match the footprint of each overhead slab. Outdoors remains rainy through a doorway.
    float SetRoofs(V eyePos){
        int count=0;float shelter=0;
        var heights=Vector4.zero;
        int site=District.Site(eyePos,68);
        V origin=site<0?V.zero:District.Sites[site];
        void Cover(float x,float z,float width,float depth,float top){
            x+=origin.x;z+=origin.z;top+=origin.y;
            roofs[count]=new Vector4(x,z,width*.5f,depth*.5f);
            heights[count++]=top;
            float edge=Mathf.Min(width*.5f-Mathf.Abs(eyePos.x-x),depth*.5f-Mathf.Abs(eyePos.z-z));
            if(eyePos.y<top)shelter=Mathf.Max(shelter,Mathf.SmoothStep(0,1,Mathf.InverseLerp(-.25f,1.3f,edge)));
        }
        switch(site){
            case 0:
                Cover(-7.71f,1.84f,13.37f,8.4f,6.51f);
                Cover(5,9,15.151f,10.803f,3.8f);Cover(5,9,13.2f,9.5f,14.4f);break;
            case 1:
                Cover(-14,5.48f,8.72f,8.61f,7);Cover(14,12,8.72f,8.61f,7);Cover(0,19,8.72f,8.61f,9.74f);break;
            case 2:Cover(4,10.05f,46,36.16f,13);break;
            case 3:Cover(-10.51f,-5.09f,9.373f,9.393f,4.63f);break;
            case 4:Cover(0,2,29.03f,33.092f,7);break;
            case -1:
                if(Contract.Flat(eyePos)<46){
                    Cover(-8.57f,3,6.4f,8.8f,5.14f);
                    Cover(-4.68f,3,2.52f,8.53f,3.43f);
                    if(ship&&ship.gameObject.activeSelf)Cover(0,-23,8,11,ship.position.y+7);
                }
                break;
        }
        Shader.SetGlobalInt("_RoofCount",count);
        if(count>0){Shader.SetGlobalVectorArray("_Roofs",roofs);Shader.SetGlobalVector("_RoofY",heights);}
        return shelter;
    }
}
