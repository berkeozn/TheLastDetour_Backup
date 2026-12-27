using System.Collections;
using UnityEngine;
using UnityEngine.Video;

public sealed class DetourFinalMovie : MonoBehaviour
{
    VideoPlayer screen;
    AudioSource track;
    bool ended, visible;
    public bool Visible => visible;
    string error;
    AudioSource[] muted;
    bool[] previous;
    public static IEnumerator Play(EndingManager owner, bool acceptance)
    {
        var clip=Resources.Load<VideoClip>(acceptance?"DetourFinal/Iyi-Son":"DetourFinal/Kotu-Son");
        var unit=owner.gameObject.AddComponent<DetourFinalMovie>();
        unit.Silence();
        if (!clip){
            Debug.LogWarning("Final videosu bulunamadı. Yazılara geçiliyor.");
            yield break;
        }
        unit.visible=true;
        try{
            unit.Begin(clip);
        }catch(System.Exception ex){unit.error=ex.Message;}
        float wait=0;
        while(unit.error==null && !unit.screen.isPrepared && wait<12f){
            wait+=Time.unscaledDeltaTime;
            yield return null;
        }
        if(unit.error==null && unit.screen.isPrepared){
            try{unit.screen.Play();}catch(System.Exception ex){unit.error=ex.Message;}
            long last=-1;
            float stuck=0,total=0;
            while(!unit.ended && unit.error==null){
                yield return null;
                if(!Application.isFocused)continue;
                total+=Time.unscaledDeltaTime;
                long frame=unit.screen.frame;
                if(frame!=last){last=frame;stuck=0;}
                else stuck+=Time.unscaledDeltaTime;
                if(stuck>8 || total>clip.length+18){
                    unit.error="Video ilerlemedi.";break;
                }
            }
        }else if(unit.error==null) unit.error="Hazırlık zaman aşımı.";
        if(unit.error!=null)Debug.LogWarning("Final videosu: "+unit.error+" Final yazılarına geçiliyor.");
        unit.Close();
    }
    void Silence(){
        muted=Object.FindObjectsByType<AudioSource>(FindObjectsInactive.Include,FindObjectsSortMode.None);
        previous=new bool[muted.Length];
        for(int i=0;i<muted.Length;i++){
            previous[i]=muted[i].mute;muted[i].mute=true;
        }
    }
    void Begin(VideoClip clip){
        track=gameObject.AddComponent<AudioSource>();
        track.playOnAwake=false;track.spatialBlend=0;track.loop=false;
        screen=gameObject.AddComponent<VideoPlayer>();
        screen.playOnAwake=false;screen.isLooping=false;screen.waitForFirstFrame=true;
        screen.source=VideoSource.VideoClip;screen.clip=clip;
        screen.renderMode=VideoRenderMode.APIOnly;
        screen.audioOutputMode=VideoAudioOutputMode.AudioSource;
        screen.controlledAudioTrackCount=1;screen.EnableAudioTrack(0,true);
        screen.SetTargetAudioSource(0,track);
        screen.errorReceived+=OnError;screen.loopPointReached+=OnEnd;
        screen.Prepare();
    }
    void OnError(VideoPlayer source,string message){error=message;}
    void OnEnd(VideoPlayer source){ended=true;}
    void OnGUI(){
        if(!visible||Event.current.type!=EventType.Repaint)return;
        int old=GUI.depth;Color color=GUI.color;
        GUI.depth=-5000;
        Rect area=new Rect(0,0,Screen.width,Screen.height);
        GUI.color=Color.black;GUI.DrawTexture(area,Texture2D.whiteTexture);
        GUI.color=Color.white;
        if(screen&&screen.texture)GUI.DrawTexture(area,screen.texture,ScaleMode.ScaleToFit,false);
        GUI.color=color;GUI.depth=old;
    }
    void Close(){
        visible=false;
        if(screen){
            screen.errorReceived-=OnError;screen.loopPointReached-=OnEnd;
            screen.Stop();Destroy(screen);screen=null;
        }
        if(track){Destroy(track);track=null;}
    }
    void OnDisable(){
        Close();
        if(muted!=null)for(int i=0;i<muted.Length;i++)if(muted[i])muted[i].mute=previous[i];
    }
}
