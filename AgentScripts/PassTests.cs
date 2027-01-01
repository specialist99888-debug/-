using UnityEngine;
using V=UnityEngine.Vector3;

public static class PassTests {
    public static string Run(){
        var t=new SiteTrial("Ворота",1);
        int routes=0,ticks=0,stuck=0,slow=0;
        var colliders=new Collider[32];
        var lost=new System.Text.StringBuilder();
        var space=typeof(Contract).GetMethod("BearSpace",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic);
        try{
            for(int gate=0;gate<4;gate++)
            foreach(float offset in new[]{-3.52f,0f,2.73f})
            foreach(bool wall in new[]{false,true}){
                t.Begin(1);t.Move(0,V.zero);
                var c=t.c;
                c.day=2;c.time=Contract.Dusk-.01f;
                c.Step(.04f);c.time=Contract.Dusk+2.25f;
                c.broken=false;c.rest=c.stalk=0;
                V axis=Contract.Gate(gate).normalized;
                c.bear=axis*28+V.Cross(V.up,axis)*offset;c.face=-axis;
                if(wall)c.gates[gate]=3;
                t.Draw();
                // Use a legal spawn on the approach, never inside a pine.
                for(int j=0;j<20&&!(bool)space.Invoke(c,new object[]{c.bear,.12f});j++)
                    c.bear=axis*28+V.Cross(V.up,axis)*Mathf.MoveTowards(offset,0,(j+1)*.25f);
                t.Check((bool)space.Invoke(c,new object[]{c.bear,0f}),"obstructed test origin "+c.bear);
                int idle=0,frame=0;
                for(;frame<610&&!c.broken&&c.crew[0].hp==100;frame++){
                    V from=c.bear;
                    c.Step(.04f);ticks++;
                    bool acting=c.ward>0||c.withdraw>0||c.stun>0||c.windup>0||
                       c.breach>0||c.threat!=Contract.Threat.None||c.woods.move!=Contract.Instinct.None||
                       c.snarl>0||c.rest>0||c.huntingMode==Contract.HuntingMode.Listening||c.rushing;
                    if(!acting&&V.Distance(c.bear,from)<.0001f)idle++;else idle=0;
                    stuck=Mathf.Max(stuck,idle);
                    int n=Physics.OverlapCapsuleNonAlloc(c.bear+V.up*1.89f,c.bear+V.up*5.7f,1.055f,colliders);
                    for(int i=0;i<n;i++){
                        if(colliders[i] is CharacterController||c.map.IsTerrain(colliders[i]))continue;
                        t.Check(false,"collider "+colliders[i].name+" at "+c.bear);
                    }
                    t.Check((c.bear-from).sqrMagnitude<.78f*.78f,"unreachable step");
                }
                if(frame==610)lost.Append($" {gate}/{offset}/{wall} {c.bear} {c.huntingMode} {c.assault} {c.threat}");
                slow=Mathf.Max(slow,frame);routes++;
            }
            t.Check(lost.Length==0,"raid timed out"+lost.ToString());
            t.Check(stuck<75,"trapped on geometry for "+stuck);
            return $"PASS {routes} approaches {ticks} steps, closed and open, longest {slow*.04f:F2}s, blocked still {stuck} ticks.";
        }finally{t.Begin(1);}
    }
}
