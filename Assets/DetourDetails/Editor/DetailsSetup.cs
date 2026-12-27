#if UNITY_EDITOR
using System;
using System.IO;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.AI;
using UnityEditor;
using System.Collections.Generic;
namespace LastDetour.Details {
internal static class DetailsSetup {
    const string Home="Assets/DetourDetails", Data=Home+"/Editor/Data/", Gen=Home+"/Generated/", Title="DetourDetails_01";
    static readonly Dictionary<string,Mesh> models=new Dictionary<string,Mesh>();
    static readonly Dictionary<string,Material[]> surfaces=new Dictionary<string,Material[]>();
    static Shader shader;
    static void Tell(string s){EditorUtility.DisplayDialog("Detour",s,"Tamam");}
    static Transform Find(string n){
        Transform found=null;
        foreach(var root in SceneManager.GetActiveScene().GetRootGameObjects())
            foreach(var t in root.GetComponentsInChildren<Transform>(true))
                if(t.name==n){
                    if(found)throw new Exception(n+" birden çok kez bulundu.");
                    found=t;
                }
        return found;
    }
    static Transform Check(string n,float x,float y,float z){
        var t=Find(n);
        if(!t||Vector3.Distance(t.position,new Vector3(x,y,z))>.15f)
            throw new Exception(n+" konumu plana uymuyor.");
        return t;
    }
    static Material Surface(string key,string hex){
        string path=Gen+key+".mat";
        var m=AssetDatabase.LoadAssetAtPath<Material>(path);
        if(m)return m;
        m=new Material(shader);
        Color color;
        if(!ColorUtility.TryParseHtmlString("#"+hex,out color))throw new Exception(key);
        m.SetColor("_BaseColor",color);
        bool metal=key=="steel"||key=="iron";
        bool glass=key=="glass";
        m.SetFloat("_Metallic",metal? .42f:glass? .25f:.04f);
        m.SetFloat("_Smoothness",glass? .58f:key.StartsWith("body")? .45f:metal? .31f:.145f);
        if(key=="gold"||key=="shine"||key=="key"){
            m.SetFloat("_Metallic",.48f);m.SetFloat("_Smoothness",.46f);
        }
        if(key=="fur"||key=="paw"||key=="cream"||key=="wine")m.SetFloat("_Smoothness",.06f);
        bool label=hex=="FFFFFF";
        if(label){
            string file=key+(key=="road"||key=="concrete"?".jpg":".png");
            if(!File.Exists(Gen+file)&&!AssetDatabase.CopyAsset(Data+file,Gen+file))
                throw new Exception(file+" kopyalanamadı.");
            var tex=AssetDatabase.LoadAssetAtPath<Texture2D>(Gen+file);
            if(!tex)throw new Exception(file+" eksik.");
            m.SetTexture("_BaseMap",tex);
        }
        if(key=="gold"||key=="shine"||key=="key"||key=="fur"||key=="cream"||(label&&key!="road"&&key!="concrete")){
            m.EnableKeyword("_EMISSION");
            m.SetColor("_EmissionColor",color.linear*(label? .035f:key=="fur"||key=="cream"? .045f:.16f));
            if(label)m.SetTexture("_EmissionMap",m.GetTexture("_BaseMap"));
            m.globalIlluminationFlags=MaterialGlobalIlluminationFlags.None;
        }
        AssetDatabase.CreateAsset(m,path);return m;
    }
    static void Load(){
        shader=Shader.Find("Universal Render Pipeline/Lit");
        if(!shader)throw new Exception("URP Lit bulunamadı.");
        if(!AssetDatabase.IsValidFolder(Home+"/Generated"))AssetDatabase.CreateFolder(Home,"Generated");
        models.Clear();surfaces.Clear();
        using(var r=new BinaryReader(File.OpenRead(Data+"Details.bytes"))){
            int total=r.ReadInt32();
            if(total!=13)throw new Exception("Details.bytes sürümünü kontrol et.");
            for(int i=0;i<total;i++){
                string name=r.ReadString();int count=r.ReadInt32();
                var mats=new Material[count];var indices=new List<int[]>();
                var pos=new List<Vector3>();var norm=new List<Vector3>();var uv=new List<Vector2>();
                for(int j=0;j<count;j++){
                    mats[j]=Surface(r.ReadString(),r.ReadString());
                    int size=r.ReadInt32();
                    if(size<=0||size%3!=0||size>60000)throw new Exception("Model verisi bozuk.");
                    int[] tri=new int[size];
                    for(int t=0;t<size;t++){
                        tri[t]=pos.Count;
                        pos.Add(new Vector3(r.ReadSingle(),r.ReadSingle(),r.ReadSingle()));
                        norm.Add(new Vector3(r.ReadSingle(),r.ReadSingle(),r.ReadSingle()));
                        uv.Add(new Vector2(r.ReadSingle(),r.ReadSingle()));
                    }
                    indices.Add(tri);
                }
                string path=Gen+name+".asset";
                var mesh=AssetDatabase.LoadAssetAtPath<Mesh>(path);
                if(!mesh){
                    mesh=new Mesh();mesh.name=name;mesh.SetVertices(pos);mesh.SetNormals(norm);mesh.SetUVs(0,uv);
                    mesh.subMeshCount=count;
                    for(int j=0;j<count;j++)mesh.SetTriangles(indices[j],j,false);
                    mesh.RecalculateBounds();AssetDatabase.CreateAsset(mesh,path);
                }
                models.Add(name,mesh);surfaces.Add(name,mats);
            }
        }
        AssetDatabase.SaveAssets();
    }
    static Transform Group(string name,Transform parent,Vector3 p){
        var g=new GameObject(name);
        Undo.RegisterCreatedObjectUndo(g,"Otopark");
        Undo.SetTransformParent(g.transform,parent,"Otopark");
        Undo.RecordObject(g.transform,"Konum");
        g.transform.position=p;g.transform.rotation=Quaternion.identity;
        return g.transform;
    }
    static Transform Place(string key,Transform parent,Vector3 pos){
        var t=Group("DT_"+key,parent,pos);
        var f=Undo.AddComponent<MeshFilter>(t.gameObject);var r=Undo.AddComponent<MeshRenderer>(t.gameObject);
        Undo.RecordObject(f,"Model");Undo.RecordObject(r,"Malzeme");
        f.sharedMesh=models[key];r.sharedMaterials=surfaces[key];return t;
    }
    static void Block(Transform t,Vector3 c,Vector3 size){
        var b=Undo.AddComponent<BoxCollider>(t.gameObject);Undo.RecordObject(b,"Engel");b.center=c;b.size=size;
        var n=Undo.AddComponent<NavMeshObstacle>(t.gameObject);Undo.RecordObject(n,"Navigasyon");
        n.shape=NavMeshObstacleShape.Box;n.center=c;n.size=size;n.carving=true;
    }
    static bool Skin(string obj,string model,float x,float y,float z){
        var t=Find(obj);
        if(!t||Vector3.Distance(t.lossyScale,new Vector3(x,y,z))>.005f)
            throw new Exception(obj+" yok veya ölçüleri farklı.");
        var f=t.GetComponent<MeshFilter>();var r=t.GetComponent<MeshRenderer>();
        if(!f||!r||!t.GetComponent<BoxCollider>())throw new Exception(obj+" bileşenleri farklı.");
        if(f.sharedMesh==models[model])return false;
        if(!f.sharedMesh||f.sharedMesh.name!="Cube")
            throw new Exception(obj+" özel bir modele sahip. Üzerine yazılmadı.");
        Undo.RecordObject(f,"Model");Undo.RecordObject(r,"Malzemeler");
        f.sharedMesh=models[model];r.sharedMaterials=surfaces[model];
        PrefabUtility.RecordPrefabInstancePropertyModifications(f);
        PrefabUtility.RecordPrefabInstancePropertyModifications(r);
        return true;
    }
    static void Fleet(){
        var root=Group(Title,null,Vector3.zero);
        float[] x={13.6f,20,26.4f,3.85f,26.4f,4.5f,11.3f,18.1f};
        float[] z={-8.4f,-8.4f,-8.4f,-17,-17,-26.9f,-26.9f,-26.9f};
        float[] yaw={180,0,178,1,180,0,181,-2};
        for(int i=0;i<8;i++){
            var t=Place("Oto"+(i+1),root,new Vector3(x[i],0,z[i]));
            Undo.RecordObject(t,"Yön");t.rotation=Quaternion.Euler(0,yaw[i],0);
            bool compact=i%3==2;
            float h=i%3==1?1.68f:1.49f;
            Block(t,new Vector3(0,h/2,0),new Vector3(compact?2f:2.1f,h,compact?4.04f:4.62f));
        }
    }
    [MenuItem("Tools/Detour/Araclar ve Esyalar/Hepsini uygula")]
    static void Both(){Run(true,true);}
    [MenuItem("Tools/Detour/Araclar ve Esyalar/Sadece araclar")]
    static void Cars(){Run(true,false);}
    [MenuItem("Tools/Detour/Araclar ve Esyalar/Sadece esyalar")]
    static void Items(){Run(false,true);}
    static void Run(bool cars,bool items){
        int group=-1;
        try{
            if(EditorApplication.isPlayingOrWillChangePlaymode||SceneManager.GetActiveScene().name!="SampleScene"){
                Tell("Play modunu kapat ve SampleScene sahnesini aç.");return;
            }
            if(cars && Find(Title))cars=false;
            if(!cars&&!items){Tell("Araçlar zaten kurulu.");return;}
            if(cars){
                Check("FamilyCar",16,.775f,-17);
                Check("ParkingGate",8.8f,0,-5);
                float[] xs={4,12,20,26};
                for(int i=0;i<8;i++)Check("Pillar_0"+(i+1),xs[i%4],2.5f,i<4?-13:-21);
            }
            Load();
            Undo.IncrementCurrentGroup();group=Undo.GetCurrentGroup();
            int count=0;
            if(items){
                if(Skin("TeddyBear","Ayi",.4f,.5f,.3f))count++;
                if(Skin("CarKey","Anahtar",.25f,.15f,.15f))count++;
                if(Skin("WeddingRing","Alyans",.2f,.2f,.2f))count++;
                if(Skin("SafeBody","Kasa",.8f,1.2f,.7f))count++;
                if(Skin("FirstAidCabinet","Ecza",.6f,.75f,.3f))count++;
            }
            if(cars)Fleet();
            Undo.SetCurrentGroupName("Araçlar ve eşyalar");Undo.CollapseUndoOperations(group);group=-1;
            Tell("Yeni araç: "+(cars?8:0)+"   Yenilenen eşya: "+count+"\nÖnceden uygulananlar tekrar eklenmez. Ctrl+S ile kaydet.");
        }catch(Exception e){
            if(group>=0)Undo.RevertAllDownToGroup(group);
            Debug.LogException(e);Tell("Kurulum tamamlanmadı. "+e.Message);
        }
    }
}
}
#endif
