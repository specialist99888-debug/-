using System;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Video;
using Object=UnityEngine.Object;

// Editor QA only. No changes to the desktop mixer or the retail player.
public static class SilentSession
{
    static bool Has<T>() where T:Component =>
        Object.FindAnyObjectByType<T>(FindObjectsInactive.Include)!=null;

    static bool AudioPresent(){
        if(Has<AudioListener>()||Has<AudioSource>()||Has<VoiceOutput>())return true;
        if(Has<VideoPlayer>())
            foreach(var film in Object.FindObjectsByType<VideoPlayer>(FindObjectsInactive.Include,FindObjectsSortMode.None))
                if(film.audioOutputMode!=VideoAudioOutputMode.None)return true;
        return Application.isPlaying&&(!AudioListener.pause||AudioListener.volume!=0);
    }

    public static string Run(){
        string[] args=Environment.GetCommandLineArgs();
        if(!Application.isBatchMode||SystemInfo.graphicsDeviceType!=GraphicsDeviceType.Null||
            Array.IndexOf(args,"-nographics")<0||Array.IndexOf(args,"-noaudio")<0)
            throw new InvalidOperationException("Requires the hidden editor with -batchmode -nographics -noaudio");
        if(AudioPresent())throw new InvalidOperationException("Sound isolation check failed");
        return "PASS silent "+(Application.isPlaying?"Play":"Edit")+" / 0 listeners, sources, voice or video outputs";
    }

    public static string Arm(){
        string result=Run();
        if(!Application.isPlaying||!Has<Shift>())throw new InvalidOperationException("Requires District17 in Play Mode");
        EditorApplication.update+=Watch;
        return result;
    }

    static void Watch(){
        if(!EditorApplication.isPlayingOrWillChangePlaymode||!Application.isPlaying){
            EditorApplication.update-=Watch;
            return;
        }
        if(!AudioPresent())return;
        EditorApplication.update-=Watch;
        AudioListener.pause=true;
        AudioListener.volume=0;
        EditorApplication.ExitPlaymode();
        throw new InvalidOperationException("Silent test aborted");
    }
}
