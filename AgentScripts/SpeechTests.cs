using System;
using System.IO;
using UnityEngine;

public static class SpeechTests
{
    static int checks;
    static void Check(bool ok,string s){
        checks++;if(!ok)throw new InvalidOperationException("Voice "+checks+": "+s);
    }
    static float Energy(float[] data){
        float total=0;foreach(float v in data)total+=v*v;return Mathf.Sqrt(total/data.Length);
    }
    public static string Run(){
        checks=0;
        Check(!CrewAddress.Parse("",true,out _),"empty");
        Check(!CrewAddress.Parse("127.0.0.1:0",false,out _),"port");
        Check(!CrewAddress.Parse("test.net#short",true,out _),"short invite");
        Check(CrewAddress.Parse("127.0.0.1",false,out var local)&&local.port==37117&&!local.viaRelay,"LAN");
        Check(CrewAddress.Parse("@test.example#abcdefghijklmnopqrstuv",true,out var proxy)&&proxy.port==37118&&proxy.viaRelay,"relay");
        Check(CrewAddress.Parse(proxy.ToString(),true,out var same)&&same.host==proxy.host&&same.code==proxy.code,"invite round trip");
        const string example="192.168.10.8:45678#abcdefghijklmnopqrstuv";
        Check(CrewAddress.ForAdapter(example,"192.0.2.10",out var vpn)&&vpn=="192.0.2.10:45678#abcdefghijklmnopqrstuv","adapter preserves room and port");
        Check(!CrewAddress.ForAdapter(proxy.ToString(),"192.0.2.10",out _),"relay cannot switch interfaces");
        Check(!CrewAddress.ForAdapter(example,"192.168.10.8",out _),"same interface");
        Check(!CrewAddress.ForAdapter(example,null,out _),"missing adapter");
        Check(!CrewAddress.ForAdapter(example,"bad#value",out _),"invalid IP");
        const string internet="BR17-abcdefghijklmnopqrstuv";
        Check(CrewAddress.Parse(internet,true,out var room)&&room.online&&!room.viaRelay&&room.ToString()==internet,"internet invitation");
        Check(!CrewAddress.Parse(internet,false,out _)&&!CrewAddress.Parse("BR17-short",true,out _),"reject broken cloud codes");
        Check(!CrewAddress.ForAdapter(internet,"192.0.2.10",out _),"online invite never discloses a private endpoint");
        Check(!CrewAddress.Parse(internet+"#abcdefghijklmnopqrstuv",true,out _),"no nested address in a code");
        using var encoder=new SpeechCodec();
        using var decoder=new SpeechCodec();
        var source=new float[SpeechCodec.Samples];
        var mono=new float[source.Length];
        var coded=new byte[SpeechCodec.Max];
        var ring=new SpeechQueue();
        float[] play=new float[1920];
        int bytes=0;
        for(int i=0;i<60;i++){
            for(int j=0;j<source.Length;j++){
                float t=i*.02f+(float)j/SpeechCodec.Rate;
                source[j]=(.25f+.14f*Mathf.Sin(30*t))*(Mathf.Sin(t*1172)+.32f*Mathf.Sin(t*3397));
            }
            int length=encoder.Encode(source,coded);bytes+=length;
            Check(length>1&&length<=SpeechCodec.Max,"Opus packet "+i);
            var packet=new byte[length+5];Buffer.BlockCopy(coded,0,packet,5,length);
            Check(decoder.Decode(i==10?null:packet,5,mono),"decode or conceal loss");
            if(i>=2&&i!=10)Check(Energy(mono)>.012f&&Energy(mono)<.7f,"level");
            ring.Write(mono);
            ring.Read(play,2,48000,false,false);
            Check(i<2?Energy(play)==0:Energy(play)>.005f,"prebuffer");
        }
        Check(bytes>0&&bytes<60*110,"bit rate");
        ring.Clear();ring.Read(play,2,44100,false,false);
        Check(Energy(play)==0,"erase PCM");
        for(int j=0;j<40;j++)ring.Write(mono);
        ring.Read(play,2,44100,true,false);
        Check(Energy(play)>.01f,"radio and overflow");
        ring.Read(play,2,44100,false,true);
        Check(Energy(play)>.005f,"mimic");
        Check(!decoder.Decode(Array.Empty<byte>(),0,mono)&&!decoder.Decode(new byte[156],2,mono),"bounds");
        return $"PASS {checks} voice checks, {(bytes*8/1.2/1000):0.0} kbps, 60 frames, mixer 44.1/48 kHz, PLC, mute, endpoint parsing";
    }
}
