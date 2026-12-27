using UnityEngine;
using System.Collections.Generic;

public static class DetourSoundBus
{
    static readonly Dictionary<string,AudioClip> clips=new Dictionary<string,AudioClip>();
    static AudioSource game,ui;
    static AudioClip Clip(string name){
        if(!clips.TryGetValue(name,out var clip)||!clip){
            clip=Resources.Load<AudioClip>("DetourSFX/"+name);
            if(!clip){ Debug.LogWarning("Detour ses dosyası eksik: "+name);return null; }
            clips[name]=clip;
        }
        return clip;
    }
    static AudioSource Make(GameObject obj){
        var s=obj.AddComponent<AudioSource>();
        s.playOnAwake=false;s.spatialBlend=0;s.dopplerLevel=0;s.loop=false;
        return s;
    }
    public static void Play(string name,float level,float pitch=1){
        var clip=Clip(name);
        if(!clip)return;
        if(!game)game=Make(new GameObject("DT_OyunSesleri"));
        AudioSource src=game;
        if(pitch!=1){
            src=Make(new GameObject("DT_"+name));
            src.pitch=pitch;
            Object.Destroy(src.gameObject,clip.length/pitch+.3f);
        }
        src.PlayOneShot(clip,level);
    }
    public static void Menu(GameObject owner){
        var music=Make(owner);
        music.clip=Clip("night");music.loop=true;music.volume=.27f;
        if(music.clip)music.Play();
    }
    public static void Click(){
        if(!ui){
            var holder=new GameObject("DT_MenuTik");
            Object.DontDestroyOnLoad(holder);
            ui=Make(holder);ui.ignoreListenerPause=true;
        }
        var c=Clip("click");
        if(c)ui.PlayOneShot(c,.22f);
    }
    public static bool Button(Rect rect,string label,GUIStyle style){
        bool pressed=GUI.Button(rect,label,style);
        if(pressed)Click();
        return pressed;
    }
}
