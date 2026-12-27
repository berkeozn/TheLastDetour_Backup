using UnityEngine;
using UnityEditor;
using System;
using System.IO;

internal static class DetourMemoriesSetup
{
    const string FileName="Assets/Scripts/UI/InventoryUI.cs";
    const string Dir="Assets/DetourMemories/Editor/";
    [MenuItem("Tools/Detour/Hatiralar/Kur")]
    static void Install()=>Patch(false);
    [MenuItem("Tools/Detour/Hatiralar/Eski gorunume don")]
    static void Restore()=>Patch(true);
    static string Norm(string s)=>s.Replace("\r","").TrimEnd();
    static void Patch(bool undo)
    {
        try{
            if(EditorApplication.isPlayingOrWillChangePlaymode||EditorApplication.isCompiling)
                throw new Exception("Play modundan çıkıp derlemenin bitmesini bekle.");
            if(!undo)foreach(string k in new[]{"Bear","Ring","Key"})
                if(!File.Exists("Assets/DetourMemories/Resources/DTMemory"+k+".png"))
                    throw new Exception("Eksik görsel: "+k);
            var raw=File.ReadAllBytes(FileName);
            string src=File.ReadAllText(FileName);
            string old=Norm(File.ReadAllText(Dir+(undo?"Cards":"Original")+".txt"));
            string next=Norm(File.ReadAllText(Dir+(undo?"Original":"Cards")+".txt"));
            int index=src.LastIndexOf("private void OnGUI()",StringComparison.Ordinal);
            if(index<0)throw new Exception("OnGUI bulunamadı.");
            string tail=Norm(src.Substring(index));
            if(tail==next){EditorUtility.DisplayDialog("Detour","Bu görünüm zaten etkin.","Tamam");return;}
            if(tail!=old)throw new Exception("InventoryUI sürümü farklı. Değişiklik yapılmadı.");
            if(!EditorUtility.DisplayDialog("Detour","Önce açık kod dosyalarını kaydet. InventoryUI.cs yedeklenecek ve hatıraların çizimi değişecek.","Uygula","Vazgeç"))return;
            Directory.CreateDirectory("DetourBackups");
            string backup="DetourBackups/InventoryUI_"+DateTime.Now.ToString("yyyyMMdd_HHmmss_fff")+".cs.bak";
            File.WriteAllBytes(backup,raw);
            string nl=src.Contains("\r\n")?"\r\n":"\n";
            string data=src.Substring(0,index)+next.Replace("\n",nl)+(src.EndsWith("\n")?nl:"");
            try{File.WriteAllText(FileName,data,new System.Text.UTF8Encoding(raw.Length>=3&&raw[0]==239&&raw[1]==187&&raw[2]==191));}
            catch{File.WriteAllBytes(FileName,raw);throw;}
            Debug.Log("Hatıralar yedeği: "+backup);
            AssetDatabase.Refresh();
        }catch(Exception e){EditorUtility.DisplayDialog("Detour",e.Message,"Tamam");}
    }
}
