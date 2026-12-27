#if UNITY_EDITOR
using UnityEngine;
using UnityEngine.Video;
using UnityEngine.SceneManagement;
using UnityEditor;
using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;

internal static class DetourFinalSetup
{
    const string FileName="Assets/Scripts/Managers/EndingManager.cs";
    const string Home="Assets/DetourFinal/Resources/DetourFinal/";
    const string Prefix="yield return DetourFinalMovie.Play(this, ";
    const string Guard="if (GetComponent<DetourFinalMovie>() is DetourFinalMovie movie && movie.Visible) return;";
    static void Say(string s)=>EditorUtility.DisplayDialog("Detour Final",s,"Tamam");
    static void Clip(string n,double length){
        var v=AssetDatabase.LoadAssetAtPath<VideoClip>(Home+n+".mp4");
        if(!v||v.width==0||v.audioTrackCount==0||Math.Abs(v.length-length)>1)
            throw new Exception(n+" içe aktarılamadı. Video ve ses izini kontrol et.");
    }
    static string Patch(string s,string method,string anchor,string line,bool undo){
        int i=s.IndexOf(method,StringComparison.Ordinal);
        if(i<0)throw new Exception("Metot bulunamadı: "+method);
        int end=s.IndexOf("\n    }",i,StringComparison.Ordinal);
        int j=s.IndexOf(anchor,i,StringComparison.Ordinal);
        if(end<0||j<0||j>end)throw new Exception("Farklı kod sürümü: "+method);
        int a=j+anchor.Length;
        string block=(s.Contains("\r\n")?"\r\n":"\n")+"        "+line;
        if(s.Substring(a).StartsWith(block,StringComparison.Ordinal))return undo?s.Remove(a,block.Length):s;
        if(s.Contains(line))throw new Exception("Beklenmeyen bağlantı: "+method);
        return undo?s:s.Insert(a,block);
    }
    static string TransformCode(string s,bool undo){
        s=Patch(s,"IEnumerator AcceptanceEnding()","yield return FadeScreen(fadeAlpha, 1f);",Prefix+"true);",undo);
        s=Patch(s,"IEnumerator LoopEnding()","yield return FadeScreen(fadeAlpha, 1f);",Prefix+"false);",undo);
        return Patch(s,"void OnGUI()","{",Guard,undo);
    }
    [MenuItem("Tools/Detour/Final/Kur")]
    static void Install()=>Apply(false);
    [MenuItem("Tools/Detour/Final/Geri al")]
    static void Remove()=>Apply(true);
    static void Apply(bool remove){
        try{
            if(EditorApplication.isPlayingOrWillChangePlaymode||EditorApplication.isCompiling)
                throw new Exception("Play modundan çık ve derlemeyi bekle.");
            if(!remove){Clip("Iyi-Son",32);Clip("Kotu-Son",60);}
            var src=File.ReadAllText(FileName);
            var output=TransformCode(src,remove);
            if(output==src){Say("İstenen durum zaten etkin.");return;}
            if(!EditorUtility.DisplayDialog("Detour Final","Açık dosyalarını kaydet. EndingManager.cs yedeklenecek. "+(remove?"Video bağlantıları kaldırılacak.":"İki seçimden sonra videolar oynatılacak."),"Uygula","Vazgeç"))return;
            if(File.ReadAllText(FileName)!=src)throw new Exception("Dosya değişti. Komutu yeniden çalıştır.");
            Directory.CreateDirectory("DetourBackups");
            string path="DetourBackups/EndingManager_"+DateTime.Now.ToString("yyyyMMdd_HHmmss_fff")+".cs.bak";
            File.Copy(FileName,path);
            var bytes=File.ReadAllBytes(path);
            try{ File.WriteAllText(FileName,output,new System.Text.UTF8Encoding(bytes.Length>2&&bytes[0]==239&&bytes[1]==187&&bytes[2]==191)); }
            catch{ File.Copy(path,FileName,true);throw; }
            Debug.Log("Detour final yedeği: "+path);
            AssetDatabase.Refresh();
        }catch(Exception e){Say(e.Message);}
    }

    [MenuItem("Tools/Detour/Final/Sunum kontrolu")]
    static void Check(){
        var issues=new List<string>();
        var scenes=EditorBuildSettings.scenes.Where(s=>s.enabled).Select(s=>s.path).ToArray();
        if(scenes.Length<2||scenes[0]!="Assets/MainMenu.unity"||!scenes.Contains("Assets/Scenes/SampleScene.unity"))
            issues.Add("Build sırası: MainMenu ilk olmalı, SampleScene listede olmalı.");
        if(EditorUserBuildSettings.activeBuildTarget!=BuildTarget.StandaloneWindows64)issues.Add("Etkin platform Windows x64 değil.");
        try{
            Clip("Iyi-Son",32);Clip("Kotu-Son",60);
            var s=File.ReadAllText(FileName);
            if(TransformCode(s,false)!=s)issues.Add("Final bağlantısı eksik. Kur komutunu çalıştır.");
        }catch(Exception e){issues.Add(e.Message);}
        var scene=SceneManager.GetActiveScene();
        if(scene.name!="SampleScene"||EditorApplication.isPlayingOrWillChangePlaymode)issues.Add("Sahne kontrolleri için Play dışında SampleScene aç.");
        else{
            if(scene.isDirty)issues.Add("Sahne kaydedilmemiş.");
            var objects=scene.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<Transform>(true)).Select(t=>t.gameObject).ToArray();
            var behaviours=objects.SelectMany(o=>o.GetComponents<MonoBehaviour>()).Where(m=>m!=null).ToArray();
            foreach(var g in objects)if(GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(g)>0)issues.Add("Eksik script: "+g.name);
            foreach(var n in new[]{"DT_Ceiling","DT_SafeDoor"})if(!objects.Any(g=>g.name==n&&g.activeInHierarchy))issues.Add(n+" aktif değil veya yok.");
            if(objects.Count(g=>g.GetComponent<AudioListener>()&&g.GetComponent<AudioListener>().isActiveAndEnabled)!=1)issues.Add("Tek etkin Audio Listener olmalı.");
            string[] specs={"EndingManager parkingEscape player hunter witnessRestaurant witnessParking","GameSaveController playerHealth inventory mazePuzzle childRoomDoor restaurantSafe parkingGate parkingEscape","CheckpointManager player startingCheckpoint saveController","ParkingEscapeController inventory hunter carKey alarmLightsParent","PauseMenu playerHealth deathManager"};
            foreach(string spec in specs){
                var keys=spec.Split(' ');
                var list=behaviours.Where(m=>m.GetType().Name==keys[0]).ToArray();
                if(list.Length!=1||!list[0].isActiveAndEnabled){issues.Add(keys[0]+" tek ve etkin olmalı.");continue;}
                var so=new SerializedObject(list[0]);
                foreach(string key in keys.Skip(1)){
                    var p=so.FindProperty(key);
                    if(p==null||!p.objectReferenceValue)issues.Add(keys[0]+" eksik: "+key);
                }
            }
            var cp=behaviours.Where(b=>b.GetType().Name=="CheckpointTrigger").Select(b=>b.name).ToArray();
            if(cp.Length<4||cp.Distinct().Count()!=cp.Length)issues.Add("Checkpoint isimleri veya sayısı beklenenden farklı.");
        }
        string msg=issues.Count==0?"Kontrol edilen ayarlarda sorun bulunmadı. İki sonu ve kayıt yüklemeyi Windows build içinde de dene.":string.Join("\n",issues);
        Debug.Log(msg);Say(msg);
    }
}
#endif
