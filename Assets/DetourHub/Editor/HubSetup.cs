#if UNITY_EDITOR
using System;
using System.IO;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.AI;
using UnityEditor;
using System.Collections.Generic;
namespace LastDetour.Hub {
internal static class HubSetup {
    const string Home="Assets/DetourHub", Data=Home+"/Editor/Data/", Gen=Home+"/Generated/", Title="DetourHub_01";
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
        m.SetFloat("_Smoothness",glass? .58f:key=="paint"? .45f:metal? .31f:.145f);
        bool label=hex=="FFFFFF";
        if(label){
            string file=key+(key=="slab"||key=="concrete"?".jpg":".png");
            if(!File.Exists(Gen+file)&&!AssetDatabase.CopyAsset(Data+file,Gen+file))
                throw new Exception(file+" kopyalanamadı.");
            var tex=AssetDatabase.LoadAssetAtPath<Texture2D>(Gen+file);
            if(!tex)throw new Exception(file+" eksik.");
            m.SetTexture("_BaseMap",tex);
        }
        if(key=="warm"||key=="led"||key=="tail"||(label&&key!="slab"&&key!="concrete")){
            m.EnableKeyword("_EMISSION");
            m.SetColor("_EmissionColor",color.linear*(label? .12f:key=="tail"? .63f:1.13f));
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
        using(var r=new BinaryReader(File.OpenRead(Data+"Hub.bytes"))){
            int total=r.ReadInt32();
            if(total!=6)throw new Exception("Hub.bytes sürümünü kontrol et.");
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
        Undo.RegisterCreatedObjectUndo(g,"Merkez");
        Undo.SetTransformParent(g.transform,parent,"Merkez");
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
    static void LightAt(Transform root,Vector3 p,float power,float radius,bool warm=false){
        var t=Group(warm?"Kehribar":"Floresan",root,p);
        var l=Undo.AddComponent<Light>(t.gameObject);Undo.RecordObject(l,"Aydınlatma");
        l.type=LightType.Point;l.color=warm?new Color(1,.625f,.36f):new Color(.67f,.81f,.94f);
        l.range=radius;l.intensity=power;l.shadows=LightShadows.None;
    }
    [MenuItem("Tools/Detour/Merkez ve Guvenli Oda/Kur")]
    static void Install(){
        int group=-1;
        try{
            if(EditorApplication.isPlayingOrWillChangePlaymode||SceneManager.GetActiveScene().name!="SampleScene"){
                Tell("Play modunu kapat ve SampleScene sahnesini aç.");return;
            }
            if(Find(Title)){Tell("Merkez ve güvenli oda zaten kurulu.");return;}
            Check("PuzzleTable",-20.7f,0,-20);
            Check("FirstAidCabinet",-23.5f,1.4f,-15.31f);
            Check("CP_SafeRoom",-25,.05f,-20);
            Check("SafeRoom_North",-25f,2.5f,-15f);
            Check("Central_H01",-18.5f,2.5f,-15f);
            Check("Central_V04",13f,2.5f,-0.5f);
            Check("Central_Block_02",0f,2.5f,3f);
            Check("Central_V01",-17f,2.5f,-13f);
            Check("Central_Block_04",7f,2.5f,-0.75f);
            Check("Central_H02",-11f,2.5f,-11f);
            Check("SafeRoom_South",-25f,2.5f,-25f);
            Check("SafeRoom_East_01",-20f,2.5f,-15.75f);
            Check("Central_Block_03",0f,2.5f,-5.5f);
            Check("Central_V02",-5f,2.5f,-10.5f);
            Check("Central_V03",5f,2.5f,4.5f);
            Check("SafeRoom_East_02",-20f,2.5f,-19.75f);
            Check("Central_Block_01",-9.5f,2.5f,-15f);
            Check("Central_H04",9f,2.5f,4f);
            Check("Central_H03",0f,2.5f,10f);
            if(!EditorUtility.DisplayDialog("Detour","Merkez ve güvenli oda dekorları yeni bir gruba eklenecek. Mevcut masa ve ilk yardım dolabı korunacak. Kurulumdan hemen sonra Ctrl+Z ile geri alabilirsin.","Kur","Vazgeç"))return;
            Load();
            Undo.IncrementCurrentGroup();group=Undo.GetCurrentGroup();
            var root=Group(Title,null,Vector3.zero);
            var room=Place("Oda",root,Vector3.zero);
            Place("Merkez",root,Vector3.zero);
            var bed=Place("Yatak",room,new Vector3(-28.04f,0,-16.58f));
            Block(bed,new Vector3(0,.447f,0),new Vector3(1.09f,.894f,2.07f));
            var table=Place("Komodin",room,new Vector3(-26.84f,0,-15.94f));
            Block(table,new Vector3(0,.388f,0),new Vector3(.742f,.776f,.62f));
            var cabinet=Place("Dolap",room,new Vector3(-27.33f,0,-24.33f));
            Block(cabinet,new Vector3(0,1.043f,0),new Vector3(2.51f,2.086f,.804f));
            var bench=Place("Bank",room,new Vector3(-23.39f,0,-24.24f));
            Block(bench,new Vector3(0,.49f,0),new Vector3(2.05f,.98f,.55f));
            var lights=Group("Merkez_Isiklar",root,Vector3.zero);
            LightAt(lights,new Vector3(-27.7f,2.47f,-16.29f),3.25f,5.48f,true);
            LightAt(lights,new Vector3(-26.68f,2.53f,-23.65f),2.6f,5.37f,true);
            LightAt(lights,new Vector3(-23.55f,2.43f,-16.7f),1.62f,3.69f,true);
            LightAt(lights,new Vector3(-15,2.65f,-19.04f),2.49f,4.95f);
            LightAt(lights,new Vector3(-7,2.65f,-19.04f),2.2f,4.87f);
            LightAt(lights,new Vector3(-10,2.6f,-11.85f),2.38f,4.5f);
            LightAt(lights,new Vector3(0,2.53f,-8.91f),2.78f,5.71f);
            LightAt(lights,new Vector3(0,2.57f,9.16f),2.85f,5.4f);
            LightAt(lights,new Vector3(8,2.57f,3.17f),2.15f,4.5f);
            Undo.SetCurrentGroupName("Merkez ve güvenli oda");Undo.CollapseUndoOperations(group);group=-1;
            Selection.activeGameObject=root.gameObject;
            Tell("Merkez ve güvenli oda hazır. Ctrl+S ile kaydet. Masadaki resmi ve ilk yardım dolabını kontrol et.");
        }catch(Exception e){
            if(group>=0)Undo.RevertAllDownToGroup(group);
            Debug.LogException(e);Tell("Kurulum tamamlanmadı. "+e.Message);
        }
    }
}
}
#endif
