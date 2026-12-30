using UnityEngine;

// A silent carrier keeps a single DSP stream open while somebody speaks.
// Unity spatialises and attenuates this stream at the player's head or the creature.
[RequireComponent(typeof(AudioSource))]
public sealed class VoiceOutput : MonoBehaviour
{
    public readonly SpeechQueue audioQueue=new();
    public volatile bool radio,echo;
    volatile int rate;
#if RESIN_TEST_DRIVER && !UNITY_EDITOR
    internal static bool renderTest;
    internal static int calls,spatialBlocks,radioBlocks,mimicBlocks;
    static readonly float[] scratch=new float[1920];
    internal static void MixInMemory(SpeechQueue queue,bool radio,bool echo){
        queue.Read(scratch,2,48000,radio,echo);
        calls++;
        foreach(float sample in scratch){
            if(System.Math.Abs(sample)<.001f)continue;
            if(echo)mimicBlocks++;else if(radio)radioBlocks++;else spatialBlocks++;
            break;
        }
        System.Array.Clear(scratch,0,scratch.Length);
    }
#endif
    void OnEnable(){Refresh();AudioSettings.OnAudioConfigurationChanged+=Changed;}
    void Changed(bool devicesChanged){Refresh();}
    void Refresh(){rate=AudioSettings.outputSampleRate;}
    void OnDisable(){AudioSettings.OnAudioConfigurationChanged-=Changed;audioQueue.Clear();}
    void OnAudioFilterRead(float[] data,int channels){
        audioQueue.Read(data,channels,rate,radio,echo);
    }
}
