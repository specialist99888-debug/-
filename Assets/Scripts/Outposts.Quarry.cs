using UnityEngine;
using V=UnityEngine.Vector3;

public static partial class Outposts
{
    // One continuous rock face round the five exposed walls. The aperture stays
    // 10.4 m wide, including the approach to panel 1 and both rails.
    static void Escarpment(Site s,Geo g){
        var face=new Geo();
        string[] granite={"50464c","534b4a","493f48","5d5253","493f43","59494a","564c54","65565a"};
        string[] moss={"485237","676439","464932","4e5436","585732"};
        var dice=new System.Random(27103);
        float Pick(float min,float max)=>Mathf.Lerp(min,max,(float)dice.NextDouble());
        var corners=new[]{
            P(5.38f,0,-8.22f),P(27.29f,0,-8.22f),P(27.29f,0,28.28f),
            P(-19.22f,0,28.28f),P(-19.22f,0,-8.22f),P(-5.31f,0,-8.22f)
        };
        var outward=new[]{-Z,X-Z,X+Z,Z-X,-X-Z,-Z};
        V[] last=null;
        float[] levels={-.74f,.85f,3.98f,5.64f,6.18f,9.54f,12.67f,13.85f,16.3f,16.65f};
        float[] depth={5.5f,4.77f,3.25f,3.16f,2.24f,1.98f,1.39f,1.55f,.39f,-3.1f};
        for(int edge=0;edge<5;edge++){
            V delta=corners[edge+1]-corners[edge],along=delta.normalized,normal=V.Cross(Y,along);
            int steps=Mathf.CeilToInt(delta.magnitude/2.63f);
            for(int j=edge==0?0:1;j<=steps;j++){
                float t=(j+(j==steps||j==0?0:Pick(-.27f,.27f)))/steps;
                V a=corners[edge]+delta*t;
                V outDir=j==0?outward[0]:j==steps?outward[edge+1]:normal;
                if(j==steps&&edge<4)outDir*=.724f;
                bool lip=edge==0&&j==0||edge==4&&j==steps;
                float facet=Pick(.61f,1.09f), tilt=Pick(-.81f,.81f);
                float rise=Pick(-.77f,2.03f)+Mathf.Sin((a.x+a.z)*.37f)*1.24f;
                V[] column=new V[levels.Length];
                for(int k=0;k<levels.Length;k++){
                    float y=levels[k]+(k<2?0:k<7?tilt+1.39f*Mathf.Sin(.215f*a.x+.282f*a.z):Mathf.Max(-.39f,rise)*(k==7?.54f:1));
                    float offset=depth[k]*facet+Pick(-.17f,.17f);
                    if(lip)offset=offset>0?offset*.24f:offset;
                    float lean=lip||j==steps?0:Pick(-.22f,.22f)+tilt*.048f*k;
                    column[k]=a+outDir*offset+along*lean+Y*y;
                    if(last==null||k==0)continue;
                    bool shelf=k==4||k==9;
                    string baseTint=granite[dice.Next(8)];
                    string shade=shelf&&dice.Next(4)!=1?moss[dice.Next(5)]:granite[dice.Next(8)];
                    var u=last[k-1];var v=last[k];var w=column[k];var r=column[k-1];
                    if((j+k)%2==0){
                        face.Tri(u,v,r,baseTint);face.Tri(r,v,w,shade);
                    }else{
                        face.Tri(u,v,w,baseTint);face.Tri(u,w,r,shade);
                    }
                    if(shelf&&!lip&&j>1&&j<steps&&dice.Next(3)==0){
                        V tuft=V.Lerp(u,r,.48f);
                        var bed=QFrom(along);
                        g.Ball(tuft-normal*.55f-Y*.648f,P(1.43f,1.005f,1.041f),granite[dice.Next(8)],6,4,bed);
                        g.Ball(tuft-normal*.405f+Y*.201f,P(1.22f,.254f,.85f),moss[dice.Next(5)],7,4,bed);
                        for(int q=0;q<12;q++){
                            V root=tuft+along*Pick(-.76f,.76f)+normal*.175f;
                            V tip=root+normal*Pick(.049f,.387f)+along*Pick(-.332f,.371f)+Y*Pick(.215f,.78f);
                            g.Tri(root-.101f*along,tip,root+.098f*along,moss[dice.Next(5)]);
                            if(q%3==0){
                                V stem=root+normal*.171f;
                                V end=stem+normal*Pick(.16f,.294f)+along*.091f-Y*Pick(.53f,1.72f);
                                g.Rod(stem,end,.045f,.021f,"38432e",4);
                                for(int l=1;l<6;l++){
                                    V anchor=V.Lerp(stem,end,l/6f);
                                    g.Tri(anchor+.089f*Y,anchor+along*(l%2==0?.23f:-.23f)-.207f*Y+normal*.034f,anchor-.108f*Y,moss[dice.Next(5)]);
                                }
                            }
                        }
                    }
                }
                if(lip){
                    // Wrap the near jambs into the support structure.
                    for(int i=1;i<column.Length;i++){
                        V inner=a+Z*2.85f;
                        V low=inner+Y*column[i-1].y,high=inner+Y*column[i].y;
                        if(edge==0)face.Quad(low,high,column[i],column[i-1],granite[(i+2)%8]);
                        else face.Quad(column[i-1],column[i],high,low,granite[(i+3)%8]);
                    }
                }else if(j<steps){
                    V foot=column[1]-Y*.84f;
                    float d=Pick(.83f,1.81f);
                    if(edge==0||edge==4)d=Mathf.Min(1.235f,d);
                    if((j+edge)%2==0)d*=.456f;
                    face.Ball(foot+normal*.066f,P(d*1.22f,d*Pick(.75f,1.24f),d),granite[dice.Next(8)],7,4,Ry(j*67)*Rz(Pick(-28,17)));
                    for(int q=0;q<4;q++){
                        V b=foot+normal*(d+Pick(.11f,.88f))+along*Pick(-1.1f,1.1f);
                        float r=Pick(.073f,.32f);
                        g.Ball(b,P(r,r*.68f,r*1.25f),granite[dice.Next(8)],5,3,Ry(q*23));
                        if(q==0)g.Ball(b+Y*.065f,P(.52f,.146f,.479f),moss[dice.Next(5)],7,4);
                    }
                }
                last=column;
            }
        }
        // Angular shelves over the pit head hide the join with the gallery roof.
        for(int j=0;j<6;j++){
            V p=P(-4.75f+j*1.91f,6.826f,-8.075f);
            face.Ball(p+Y*3.49f,P(1.98f,3.654f,.951f),granite[dice.Next(8)],7,4,Ry(2));
            V baseRock=p+Y*4.05f+Z*2.45f;
            face.Rod(baseRock,baseRock+Y*Pick(3.88f,6.34f)+Z*.38f,3.36f,2.29f,granite[dice.Next(8)],7);
        }
        for(int j=0;j<15;j++){
            V bottom=P(-13.55f+j%5*8.46f,12.85f,1.5f+Mathf.Floor(j/5f)*9.02f);
            V crown=bottom+Y*Pick(3.56f,9.52f)+X*Pick(-1.23f,1.57f)+Z*Pick(-.63f,1);
            float cap=Pick(1.6f,3.67f);
            g.Rod(bottom,crown,6.19f,cap,granite[dice.Next(8)],7);
            g.Rod(crown-Y*.35f,crown+Y*.39f,cap+.32f,cap-.318f,moss[dice.Next(5)],7);
            if(j%3!=1){
                float h=Pick(5.41f,10.22f);
                V rise=Y*h+P(Pick(-.61f,.84f),0,Pick(-.58f,.8f));
                g.Rod(crown,crown+rise,.23f,.049f,"443235",6);
                for(int l=0;l<4;l++){
                    float w=(.215f-.034f*l)*h;
                    V hip=crown+rise*(.238f+.155f*l);
                    string fir=l==0?"243d36":l==1?"314738":"395341";
                    g.Rod(hip,hip+rise*.31f,w,0,fir,8);
                    for(int t=0;t<9;t++){
                        V dir=Ry(40*t+j*l*17)*X;
                        g.Tri(hip+Ry(-24)*dir*w,hip+Ry(24)*dir*w,hip+dir*(w+.113f)-Y*Pick(.12f,.64f),fir);
                    }
                }
            }
        }
        // Battered timbers, sockets and a cable run give the mine a readable entrance.
        for(int side=-1;side<=1;side+=2){
            float x=4.459f*side;
            V stake=P(x,0,-8.746f);
            s.Block(stake+Y*3.48f,P(.493f,7,.492f));
            for(int i=0;i<4;i++)g.Box(stake+Y*(.293f+i*1.864f),P(.55f,.29f,.553f),Metal);
            g.Bar(stake+Y*3.316f,stake+Y*6.459f-X*side*1.866f,.405f,.422f,Wood);
            g.Bar(stake+Y*6.431f,stake+Y*6.431f+Z*2.39f,.373f,.559f,Board);
        }
        B(g,0,6.418f,-8.771f,9.951f,.442f,.559f,Wood);
        B(g,0,6.68f,-8.856f,10.31f,.132f,.813f,Metal);
        Cable(g,P(-4.46f,6.19f,-9.116f),P(4.46f,6.19f,-9.116f),.247f,.055f);
        face.Collider(s.root,"Скальный массив");
        g.Stamp(face,V.zero,1,Quaternion.identity);
        static Quaternion QFrom(V axis)=>Quaternion.LookRotation(Vector3.Cross(axis,V.up),V.up);
    }
}
