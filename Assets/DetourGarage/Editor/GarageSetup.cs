#if UNITY_EDITOR
using System;
using System.IO;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.AI;
using UnityEditor;
using System.Collections.Generic;
namespace LastDetour.Garage {
internal static class GarageSetup {
    const string Home="Assets/DetourGarage", Data=Home+"/Editor/Data/", Gen=Home+"/Generated/", Title="DetourGarage_01";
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
            string file=key+(key=="road"||key=="concrete"?".jpg":".png");
            if(!File.Exists(Gen+file)&&!AssetDatabase.CopyAsset(Data+file,Gen+file))
                throw new Exception(file+" kopyalanamadı.");
            var tex=AssetDatabase.LoadAssetAtPath<Texture2D>(Gen+file);
            if(!tex)throw new Exception(file+" eksik.");
            m.SetTexture("_BaseMap",tex);
        }
        if(key=="warm"||key=="led"||key=="tail"||(label&&key!="road"&&key!="concrete")){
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
        using(var r=new BinaryReader(File.OpenRead(Data+"Garage.bytes"))){
            int total=r.ReadInt32();
            if(total!=6)throw new Exception("Garage.bytes sürümünü kontrol et.");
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
    static void ReplaceCar(Transform car,string key){
        var r=car.GetComponent<MeshRenderer>();Vector3 s=car.lossyScale;
        if(!r||!r.enabled||!car.GetComponent<BoxCollider>()||Vector3.Distance(s,new Vector3(2.2f,1.55f,4.7f))>.08f)
            throw new Exception(car.name+" araç ölçüsü veya görünümü farklı.");
        var t=Place(key,car,car.position-Vector3.up*.775f);
        Undo.RecordObject(t,"Araç dönüşü");t.localRotation=Quaternion.identity;t.localScale=new Vector3(1/s.x,1/s.y,1/s.z);
        Undo.RecordObject(r,"Eski gövde");r.enabled=false;
        PrefabUtility.RecordPrefabInstancePropertyModifications(r);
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
    [MenuItem("Tools/Detour/Otopark ve Tunel/Kur")]
    static void Install(){
        int group=-1;
        try{
            if(EditorApplication.isPlayingOrWillChangePlaymode||SceneManager.GetActiveScene().name!="SampleScene"){
                Tell("Play modundan çık ve SampleScene sahnesini aç.");return;
            }
            if(Find(Title)||Find("DT_Aile")||Find("DT_Kaza")){Tell("Kurulum zaten var. Tekrar eklenmedi.");return;}
            var family=Check("FamilyCar",16,.775f,-17);var wreck=Check("WreckedCar",-16,.775f,-25);
            Check("CarKey",-14.5f,.1f,-25.4f);Check("ParkingGate",8.8f,0,-5);Check("Tunnel_Barrier",-9,.65f,-26);
            Check("Tunnel_West",-20,2.5f,-25);Check("Security_Wall_03",3,2.5f,-10.6f);
            float[] xs={4,12,20,26};
            for(int i=0;i<8;i++)Check("Pillar_0"+(i+1),xs[i%4],2.5f,i<4?-13:-21);
            if(!EditorUtility.DisplayDialog("Detour","Otopark, güvenlik, araçlar ve tünel eklenecek. İki eski araç gövdesi gizlenecek. Sahne değişiklikleri kurulumdan hemen sonra Ctrl+Z ile geri alınabilir.","Kur","Vazgeç"))return;
            var npc=Find("Witness_Parking");
            bool move=npc&&Vector3.Distance(npc.position,new Vector3(16,0,-17))<.5f&&EditorUtility.DisplayDialog("Tanık",
                "Tanık aile aracının içinde başlıyor. Başlangıç konumu yan koridora taşınsın mı? AI kodu değişmez.","Taşı","Yerinde bırak");
            Load();
            Undo.IncrementCurrentGroup();group=Undo.GetCurrentGroup();
            var root=Group(Title,null,Vector3.zero);
            ReplaceCar(family,"Aile");ReplaceCar(wreck,"Kaza");
            Place("Otopark",root,Vector3.zero);Place("Tunel",root,Vector3.zero);
            var office=Place("Guvenlik",root,Vector3.zero);
            Block(office,new Vector3(1.24f,.477f,-7.91f),new Vector3(1.13f,.95f,3.49f));
            var locker=Group("Dolap",office,new Vector3(3.59f,1,-5.65f));
            Block(locker,Vector3.zero,new Vector3(2.34f,2,.776f));
            var extra=Place("Parkli",root,new Vector3(23.2f,0,-26.82f));
            Block(extra,new Vector3(0,.756f,0),new Vector3(2.1f,1.51f,4.63f));
            var lights=Group("Otopark_Isiklar",root,Vector3.zero);
            foreach(float x in new[]{8f,16f,23f})foreach(float z in new[]{-12.15f,-20.15f})
                LightAt(lights,new Vector3(x,3.11f,z),x==16?3.3f:2.5f,6.2f);
            LightAt(lights,new Vector3(3.2f,2.48f,-8),2.6f,4.6f,true);
            LightAt(lights,new Vector3(-3.2f,2.98f,-21.1f),3.4f,6,true);
            LightAt(lights,new Vector3(-11,3.08f,-28.61f),3.2f,6,true);
            LightAt(lights,new Vector3(-15.46f,2.77f,-22.28f),3.7f,6.2f);
            LightAt(lights,new Vector3(25,3.08f,-27.5f),1.8f,5.7f);
            if(move){
                Undo.RecordObject(npc,"Tanık");npc.position=new Vector3(13.65f,npc.position.y,-17);
                PrefabUtility.RecordPrefabInstancePropertyModifications(npc);
            }
            Undo.SetCurrentGroupName("Otopark ve tünel");Undo.CollapseUndoOperations(group);group=-1;
            Selection.activeGameObject=root.gameObject;
            Tell("Otopark ve tünel kuruldu. Ctrl+S ile kaydet. Anahtarı, alarmı ve araca dönüşü kontrol et.");
        }catch(Exception e){
            if(group>=0)Undo.RevertAllDownToGroup(group);
            Debug.LogException(e);Tell("Kurulum tamamlanmadı. "+e.Message);
        }
    }
}
}
#endif
