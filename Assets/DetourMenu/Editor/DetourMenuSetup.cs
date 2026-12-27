using UnityEditor;
using UnityEngine;
using System;
using System.IO;

internal static class DetourMenuSetup
{
    const string Folder="Assets/DetourMenu/Editor/";
    [MenuItem("Tools/Detour/Menu/Kur")]
    static void Install()=>Patch(false);
    [MenuItem("Tools/Detour/Menu/Eski gorunume don")]
    static void Remove()=>Patch(true);
    static string Norm(string s)=>s.Replace("\r","").TrimEnd();
    static void Patch(bool undo){
        if(EditorApplication.isPlayingOrWillChangePlaymode||EditorApplication.isCompiling)return;
        string[] names={"MainMenuManager","PauseMenu"};
        var originals=new byte[2][];
        var targets=new string[2];
        var next=new string[2];
        string backup="DetourBackups/Menu_"+DateTime.Now.ToString("yyyyMMdd_HHmmss_fff");
        try{
            for(int i=0;i<2;i++){
                string n=names[i],path=targets[i]="Assets/Scripts/UI/"+n+".cs";
                originals[i]=File.ReadAllBytes(path);
                string source=File.ReadAllText(path);
                string before=File.ReadAllText(Folder+n+(undo?"":"Original")+".txt");
                string after=File.ReadAllText(Folder+n+(undo?"Original":"")+".txt");
                int ix=source.LastIndexOf("private void OnGUI()",StringComparison.Ordinal);
                if(ix<0)throw new Exception(n+" OnGUI bulunamadı.");
                string tail=Norm(source.Substring(ix));
                if(tail==Norm(after))continue;
                if(tail!=Norm(before))throw new Exception(n+" sürümü farklı. Dosyalar değiştirilmedi.");
                next[i]=source.Substring(0,ix)+after.Replace("\r","").Replace("\n",source.Contains("\r\n")?"\r\n":"\n");
            }
            if(next[0]==null&&next[1]==null){EditorUtility.DisplayDialog("Detour","Bu görünüm zaten etkin.","Tamam");return;}
            if(!EditorUtility.DisplayDialog("Detour","MainMenuManager.cs ve PauseMenu.cs yedeklenip menü çizimi değiştirilecek. Önce açık kod dosyalarını kaydet.","Uygula","Vazgeç"))return;
            Directory.CreateDirectory(backup);
            for(int i=0;i<2;i++)File.WriteAllBytes(backup+"/"+names[i]+".cs.bak",originals[i]);
            int started=-1;
            try{
                for(int i=0;i<2;i++)if(next[i]!=null){started=i;File.WriteAllText(targets[i],next[i]);}
            }catch{
                for(int j=0;j<=started;j++)if(next[j]!=null)File.WriteAllBytes(targets[j],originals[j]);
                throw;
            }
            Debug.Log("Detour menü yedeği: "+backup);
            AssetDatabase.Refresh();
        }catch(Exception e){EditorUtility.DisplayDialog("Detour",e.Message,"Tamam");}
    }
}
