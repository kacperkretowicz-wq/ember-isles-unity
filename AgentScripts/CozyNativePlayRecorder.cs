using System;
using System.IO;
using UnityEditor;
using UnityEngine;

// Records actual Game View frames; cadence is not a phone FPS benchmark.
public static class CozyNativePlayRecorder
{
    static string directory;static double until,next;static int frames,rate;static bool active;
    public static string Start(string folder,int seconds,int fps)
    {
        if(!EditorApplication.isPlaying||active||!Path.IsPathRooted(folder)||seconds<1||seconds>30||fps<1||fps>15)throw new InvalidOperationException("Use actual Play Mode, absolute output and bounded1..30 seconds /1..15 fps.");
        directory=folder;Directory.CreateDirectory(directory);frames=0;rate=fps;until=EditorApplication.timeSinceStartup+seconds;next=0;active=true;
        EditorApplication.update+=Tick;AssemblyReloadEvents.beforeAssemblyReload+=Stop;EditorApplication.quitting+=Stop;
        return "Recording actual Game View for "+seconds+" seconds at nominal "+fps+" fps.";
    }
    static void Tick(){double now=EditorApplication.timeSinceStartup;if(now>=until||!EditorApplication.isPlaying){Stop();return;}if(now<next)return;next=now+1.0/rate;ScreenCapture.CaptureScreenshot(Path.Combine(directory,"frame_"+(frames++).ToString("D4")+".png"));}
    public static void Stop(){if(!active)return;active=false;EditorApplication.update-=Tick;AssemblyReloadEvents.beforeAssemblyReload-=Stop;EditorApplication.quitting-=Stop;File.WriteAllText(Path.Combine(directory,"recording.json"),"{\"framesRequested\":"+frames+",\"nominalFps\":"+rate+",\"source\":\"actual Game View, Editor emulation\",\"status\":\"stopped\"}");}
}
