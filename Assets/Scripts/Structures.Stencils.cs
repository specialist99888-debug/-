using UnityEngine;
using K=Contract.PackageKind;

// Solvent stencils, cut from the same shapes on the lid and both ends.
// Keep the district number for freight. Other loads have their own pictogram.
public static partial class Structures
{
    static void CargoStencil(Geo g,K type,Vector3 centre,Vector3 right,Vector3 up,float size,string colour){
        Vector3 Pt(float x,float y)=>centre+(right*x+up*y)*size;
        void Line(float x,float y,float a,float b,float w=.154f){
            var v=Pt(x,y);var end=Pt(a,b);
            var side=(right*(b-y)-up*(a-x)).normalized*(w*size*.5f);
            g.Quad(v-side,v+side,end+side,end-side,colour);
        }
        void Box(float x,float y,float w,float h)=>Line(x-w*.5f,y,x+w*.5f,y,h);
        void Circle(float x,float y,float radius,float thickness,int count=10){
            float arc=6.2831853f/count;
            for(int i=0;i<count;i++){
                float a=i*arc-.031f,b=(i+1)*arc+.031f;
                Line(x+Mathf.Sin(a)*radius,y+Mathf.Cos(a)*radius,x+Mathf.Sin(b)*radius,y+Mathf.Cos(b)*radius,thickness);
            }
        }
        switch(type){
            case K.Timber:
                Circle(0,.39f,.35f,.131f);Circle(-.43f,-.363f,.35f,.131f);Circle(.43f,-.363f,.35f,.131f);break;
            case K.Freight:
                Line(-.8f,.42f,-.4f,.76f);Line(-.42f,.77f,-.42f,-.71f);Box(-.42f,-.74f,.62f,.15f);
                Box(.39f,.705f,.79f,.153f);Line(.72f,.68f,.083f,-.795f);break;
            case K.Crystal:
                Line(-.37f,.37f,.19f,.86f);Line(.14f,.846f,.573f,.36f);
                Line(-.352f,.42f,-.504f,-.711f);Line(.57f,.396f,.34f,-.776f);
                Line(.117f,.79f,-.101f,-.72f);Box(-.045f,-.735f,1.115f,.16f);break;
            case K.Cell:
                g.Tri(Pt(.12f,.913f),Pt(-.67f,-.099f),Pt(.123f,-.099f),colour);
                g.Tri(Pt(-.193f,-.93f),Pt(-.095f,.13f),Pt(.651f,.13f),colour);
                Line(-.25f,0,.03f,0,.27f);break;
            case K.Vessel:
                Box(0,.72f,.78f,.15f);
                for(int s=-1;s<=1;s+=2){
                    Line(.216f*s,.72f,.216f*s,.21f);
                    Line(.216f*s,.22f,.727f*s,-.745f);
                }
                Box(0,-.718f,1.531f,.16f);Box(0,-.42f,1.039f,.41f);break;
            case K.Diving:
                Circle(0,.551f,.232f,.13f);
                Box(0,-.082f,.16f,1.274f);Box(0,.138f,1.095f,.152f);
                for(int s=-1;s<=1;s+=2){Line(0,-.708f,.67f*s,-.361f);Line(.675f*s,-.394f,.717f*s,-.091f);}
                break;
            case K.Survey:
                for(int s=-1;s<=1;s+=2){
                    Line(.224f*s,.154f,.342f*s,.387f);Line(.342f*s,.387f,.224f*s,.616f);
                    Line(.493f*s,.024f,.706f*s,.387f);Line(.706f*s,.387f,.493f*s,.748f);
                    Line(0,.077f,.427f*s,-.739f);
                }
                Box(0,.168f,.163f,.583f);Box(0,-.461f,.62f,.147f);break;
            case K.Vault:
                for(int s=-1;s<=1;s+=2){
                    Box(0,.74f*s,1.61f,.132f);Box(.747f*s,0,.142f,1.477f);
                    Line(0,.361f,.374f*s,-.225f,.114f);
                }
                Circle(0,0,.417f,.135f);break;
            case K.Post:
                for(int s=-1;s<=1;s+=2){
                    Box(0,.593f*s,1.672f,.146f);Box(.791f*s,0,.144f,1.177f);
                    Line(.76f*s,.529f,0,-.161f);
                }
                break;
            case K.Wild:
                for(int k=-1;k<=1;k++)Line(k*.39f-.16f,-.69f,k*.39f+.19f,.73f,.158f);
                break;
            default:
                for(int j=0;j<3;j++){
                    float y=.708f-j*.44f,w=.266f+j*.244f;
                    g.Tri(Pt(0,y+.116f),Pt(-w,y-.446f),Pt(w,y-.446f),colour);
                }
                Box(0,-.633f,.262f,.391f);break;
        }
    }
}
