using System;
using System.IO;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;

internal static class DetourSoundSetup
{
    const string view="Assets/DetourMenu/DetourMenuView.cs";
    const string main="Assets/Scripts/UI/MainMenuManager.cs",pause="Assets/Scripts/UI/PauseMenu.cs";
    static Dictionary<string,string> edits;
    static Dictionary<string,byte[]> originals;
    static bool undo;
    static string Read(string path){
        if(!edits.ContainsKey(path)){
            originals[path]=File.ReadAllBytes(path);
            edits[path]=File.ReadAllText(path);
        }
        return edits[path];
    }
    static void Insert(string path,string anchor,string line,bool before=false){
        string src=Read(path);
        string nl=src.Contains("\r\n")?"\r\n":"\n";
        int i=src.IndexOf(anchor,StringComparison.Ordinal);
        if(i<0||i!=src.LastIndexOf(anchor,StringComparison.Ordinal))throw new Exception(path+" satırı farklı.");
        int start=src.LastIndexOf('\n',i)+1;
        string pad=src.Substring(start,i-start);
        if(pad.Trim().Length!=0)throw new Exception(path+" girintisi farklı.");
        string block=before?line+nl+pad+anchor:anchor+nl+pad+line;
        if(src.Contains(block)){
            if(undo)edits[path]=src.Replace(block,anchor);
        }else if(src.Contains(line))throw new Exception(path+" ses bağlantısı daha önce düzenlenmiş.");
        else if(!undo)edits[path]=src.Replace(anchor,block);
    }
    [MenuItem("Tools/Detour/Sesler/Kur")]
    static void Install()=>Apply(false);
    [MenuItem("Tools/Detour/Sesler/Geri al")]
    static void Remove()=>Apply(true);
    static void Apply(bool remove){
        try{
            if(EditorApplication.isPlayingOrWillChangePlaymode||EditorApplication.isCompiling)
                throw new Exception("Play modundan çık ve derlemenin bitmesini bekle.");
            undo=remove;edits=new Dictionary<string,string>();originals=new Dictionary<string,byte[]>();
            if(!undo)foreach(var n in new[]{"door","switch","flash","alert","memory","swing","click","night","end"})
                if(!File.Exists("Assets/DetourSound/Resources/DetourSFX/"+n+".wav"))
                    throw new Exception("Eksik ses: "+n);
            Insert("Assets/Scripts/Interaction/ChildRoomDoor.cs","yield return new WaitForSeconds(openDelay);","DetourSoundBus.Play(\"door\",.51f);");
            Insert("Assets/Scripts/Interaction/ParkingGate.cs","isOpening = true;","DetourSoundBus.Play(\"door\",.53f,.72f);");
            Insert("Assets/Scripts/Interaction/CollectibleItem.cs","inventory.AddItem(itemType);","DetourSoundBus.Play(\"memory\",.32f);");
            Insert("Assets/Scripts/Interaction/SwitchInteraction.cs","yield return RotateSwitch(downAngle);","DetourSoundBus.Play(\"switch\",.44f);",true);
            Insert("Assets/Scripts/Player/PlayerFlashlight.cs","flashlight.enabled = !flashlight.enabled;","DetourSoundBus.Play(\"flash\",.32f,flashlight.enabled?1f:.83f);");
            Insert("Assets/Scripts/AI/Witness/WitnessAI.cs","nextAlertTime = Time.time + alertCooldown;","DetourSoundBus.Play(\"alert\",.23f);");
            Insert("Assets/Scripts/AI/Hunter/HunterAI.cs","attackTimer = attackDelay;","DetourSoundBus.Play(\"swing\",.38f);");
            Insert("Assets/Scripts/Managers/EndingManager.cs","currentState = EndingState.Preparing;","DetourSoundBus.Play(\"end\",.41f);");
            Insert("Assets/Scripts/UI/MainMenuManager.cs","hasSave = SaveManager.LoadGame() != null;","DetourSoundBus.Menu(gameObject);");
            bool modern=false;
            foreach(string path in new[]{main,pause}){
                string src=Read(path);
                if(src.Contains("DetourMenuView.Button(")){modern=true;continue;}
                string a="GUI.Button(",b="DetourSoundBus.Button(";
                if(!src.Contains(a)&&!src.Contains(b))throw new Exception(path+" menü sürümü farklı.");
                edits[path]=undo?src.Replace(b,a):src.Replace(a,b);
            }
            if(modern)Insert(view,"return clicked;","if(clicked) DetourSoundBus.Click();",true);
            var changed=new List<string>();
            foreach(var p in edits.Keys)if(edits[p]!=File.ReadAllText(p))changed.Add(p);
            if(changed.Count==0){EditorUtility.DisplayDialog("Detour","İstenen durum zaten etkin.","Tamam");return;}
            if(!EditorUtility.DisplayDialog("Detour",changed.Count+" kod dosyası DetourBackups içine yedeklenecek. "+(undo?"Ses bağlantıları kaldırılacak.":"Sesler bağlanacak.")+" Önce açık dosyalarını kaydet.","Uygula","Vazgeç"))return;
            string dir="DetourBackups/Sesler_"+DateTime.Now.ToString("yyyyMMdd_HHmmss_fff");
            Directory.CreateDirectory(dir);
            foreach(var p in changed)File.WriteAllBytes(dir+"/"+Path.GetFileName(p)+".bak",originals[p]);
            try{
                foreach(var p in changed){
                    var b=originals[p];
                    File.WriteAllText(p,edits[p],new System.Text.UTF8Encoding(b.Length>2&&b[0]==239&&b[1]==187&&b[2]==191));
                }
            }catch{foreach(var p in changed)File.WriteAllBytes(p,originals[p]);throw;}
            Debug.Log("Detour ses yedeği: "+dir);
            AssetDatabase.Refresh();
        }catch(Exception e){EditorUtility.DisplayDialog("Detour",e.Message,"Tamam");}
    }
}
