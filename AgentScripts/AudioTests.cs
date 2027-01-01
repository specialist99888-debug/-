// unity command script run --file AgentScripts/AudioTests.cs --entry AudioTests.Run
// Asset and routing checks only. This never starts a listener or plays audio on the desktop.
using System;
using System.Collections.Generic;
using UnityEngine;
using V = UnityEngine.Vector3;

public static class AudioTests
{
    static void Check(bool ok,string context)
    {
        if (!ok) throw new InvalidOperationException("FieldAudio: "+context);
    }

    public static string Run()
    {
        var clips=Resources.LoadAll<AudioClip>("FieldAudio");
        var ids=new Dictionary<string,int>();
        var names=new HashSet<string>();
        foreach (var clip in clips) {
            Check(names.Add(clip.name),"duplicate "+clip.name);
            int k=clip.name.LastIndexOf('_');
            Check(k>0 && int.TryParse(clip.name.Substring(k+1),out _),"unexpected name "+clip.name);
            string id=clip.name.Substring(0,k);
            Check(clip.samples>1000 && clip.frequency>=22050 && clip.length>.04f,clip.name+" length or sample rate");
            bool ambient=id=="day" || id=="night" || id=="rain";
            Check(clip.channels==(ambient ? 2 : 1),clip.name+" channels");
            if (ambient) Check(clip.length>15,"short ambience "+clip.name);
            ids.TryGetValue(id,out int n);
            ids[id]=n+1;
        }
        foreach(Contract.ForestCue name in Enum.GetValues(typeof(Contract.ForestCue)))
            Check(ids.ContainsKey("pine"+name),"new forest effect "+name);
        foreach (string id in ("day night rain engine blade rip generator dam stream radio "+
            "grass wood water metal mud cloth chop pick wrench tap sample swing arcWood arcPick "+
            "twig inhale chitter gasp charge surge wings decoy huff grudge rush "+
            "farBear stride growl roar splash screech rustle snap whisper lure hurt breath pant owl "+
            "shotgun rifle pump bolt shell wet brass dirt release lock latch ricochet flash click loot sale upgrade bell dawn loss win horn saw poweroff "+
            "trap repair crash fell thunder bellow sniff notice maul tread pulse lockon fuse dial pip spark launch "+
            "miraHello miraDown miraArrive mira150 mira90 mira60 mira30 mira10 miraRise miraBonus miraLost miraBox miraDone").Split(' '))
            Check(ids.ContainsKey(id),"missing "+id);
        foreach (string id in "huff grudge rush grass wood metal mud water stride roar growl maul bellow sniff notice tread chop pick arcWood arcPick wrench tap sample shotgun rifle shell wet brass dirt".Split(' '))
            Check(ids[id]>=3,"too few variations for "+id);
        Check(ids["pinePaw"]==3&&ids["pineScrape"]==3&&ids["pineDraw"]==1,"paw contact banks");
        var container=typeof(PineAudio).GetNestedType("Takes",System.Reflection.BindingFlags.NonPublic);
        var bag=Activator.CreateInstance(container,true);
        var takes=(List<AudioClip>)container.GetField("bank").GetValue(bag);
        var choose=container.GetMethod("Next");
        var random=new System.Random(348);
        AudioClip previous=null;
        foreach(var clip in clips)if(clip.name.StartsWith("mud_"))takes.Add(clip);
        Check(takes.Count>=5,"mud bank");
        for(int turn=0;turn<30;turn++){
            var seen=new HashSet<AudioClip>();
            for(int j=0;j<takes.Count;j++){
                var chosen=(AudioClip)choose.Invoke(bag,new object[]{random});
                Check(chosen!=previous&&seen.Add(chosen),"repeating step");
                previous=chosen;
            }
        }
        Check(PineAudio.ShotEnvelope(.1f)==1&&PineAudio.ShotEnvelope(.9f)<.37f&&
            PineAudio.ShotEnvelope(.35f)>PineAudio.ShotEnvelope(.7f),"shot decay");
        var tools=new HashSet<string>();
        foreach (int i in new[]{0,4,5,6,7}) {
            string key=PineAudio.ToolCue(i);
            Check(key!="click" && ids.ContainsKey(key) && tools.Add(key),"tool "+i);
        }
        Check(PineAudio.Ground(new V(35,0,20))=="grass","forest");
        Check(PineAudio.Ground(District.Sites[0])=="mud","mill dirt");
        Check(PineAudio.Ground(District.Sites[2]+new V(-1,0,3))=="mud","mine dirt");
        Check(PineAudio.Ground(District.Sites[3])=="mud","tower yard");
        Check(PineAudio.Ground(District.Sites[4]+new V(3,0,-12))=="mud","lab dirt near a plate");
        Check(PineAudio.Ground(District.Sites[5]+new V(-4,0,-14))=="mud","dam dirt");
        foreach (var lake in District.Lakes)
            Check(PineAudio.Ground(lake.origin-V.up*.47f)==(lake.bog?"mud":"water"),"basin "+lake.origin);
        return "PASS   "+clips.Length+" clips, "+ids.Count+" groups, 5 tool cues and 5 step surfaces";
    }
}
