#if UNITY_EDITOR
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;
using UnityEditor;
using System;
namespace LastDetour.Shelter {
internal static class ShelterSetup {
    const string Home="Assets/DetourShelter/",Door="DT_SafeDoor",Roof="DT_Ceiling";
    static Transform Find(string n){
        Transform found=null;
        foreach(var g in SceneManager.GetActiveScene().GetRootGameObjects())
            foreach(var t in g.GetComponentsInChildren<Transform>(true))
                if(t.name==n){
                    if(found)throw new Exception("Aynı isimde birden fazla nesne var: "+n);
                    found=t;
                }
        return found;
    }
    static Transform Wall(string name,float z){
        var t=Find(name);
        if(!t||Vector3.Distance(t.position,new Vector3(-20,2.5f,z))>.08f)
            throw new Exception(name+" konumu değişmiş. Kurulum iptal edildi.");
        return t;
    }
    static Material Mat(string n,string hex,float glow=0,string file=null){
        string p=Home+n+".mat";
        var m=AssetDatabase.LoadAssetAtPath<Material>(p);
        if(m)return m;
        var shader=Shader.Find("Universal Render Pipeline/Lit");
        if(!shader)throw new Exception("URP Lit bulunamadı.");
        m=new Material(shader);
        ColorUtility.TryParseHtmlString("#"+hex,out Color c);
        m.SetColor("_BaseColor",c);
        m.SetFloat("_Smoothness",.19f);
        m.SetFloat("_Metallic",n=="Track"? .36f:.04f);
        if(file!=null){
            var tex=AssetDatabase.LoadAssetAtPath<Texture2D>(Home+file);
            if(!tex)throw new Exception("Eksik dosya: "+file);
            m.SetTexture("_BaseMap",tex);
            if(n=="ConcreteRoof")m.SetTextureScale("_BaseMap",new Vector2(16,16));
            if(glow>0)m.SetTexture("_EmissionMap",tex);
        }
        if(glow>0){m.EnableKeyword("_EMISSION");m.SetColor("_EmissionColor",c.linear*glow);}
        AssetDatabase.CreateAsset(m,p);
        return m;
    }
    static Transform Group(string name,Transform parent=null){
        var t=new GameObject(name).transform;
        t.SetParent(parent,false);
        if(!parent)SceneManager.MoveGameObjectToScene(t.gameObject,SceneManager.GetActiveScene());
        return t;
    }
    static Transform Part(Transform p,string n,Material m,float x,float y,float z,float w,float h,float d,bool solid=false,PrimitiveType type=PrimitiveType.Cube){
        var g=GameObject.CreatePrimitive(type);
        g.name=n;
        g.layer=p.gameObject.layer;
        var t=g.transform;t.SetParent(p,false);
        t.localPosition=new Vector3(x,y,z);t.localScale=new Vector3(w,h,d);
        var r=g.GetComponent<Renderer>();r.sharedMaterial=m;
        if(!solid){
            UnityEngine.Object.DestroyImmediate(g.GetComponent<Collider>());
            r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
        }
        return t;
    }
    static void BuildRoof(Transform roof){
        var t=Part(roof,"Beton tavan",Mat("ConcreteRoof","909598",0,"concrete.jpg"),0,4.98f,0,6.16f,1,6.16f,false,PrimitiveType.Plane);
        t.localRotation=Quaternion.Euler(180,0,0);
        t.GetComponent<Renderer>().receiveShadows=true;
    }
    static void BuildDoor(Transform root,Transform player,int layer){
        root.position=new Vector3(-20,0,-17.75f);
        root.gameObject.layer=layer;
        var frame=Mat("Track","353F45");
        var green=Mat("Enamel","385952");
        var light=Mat("Signal","79E2A8",.65f);
        var steel=Mat("Steel","768481");
        var dark=Mat("Seal","181F21");
        var brass=Mat("Warning","CC9543");
        var board=Mat("ShelterSign","FFFFFF",.42f,"room.png");
        var panel=Group("Rolling panel",root);
        panel.gameObject.layer=layer;
        Part(panel,"Door",green,0,1.194f,0,.108f,2.388f,2.28f,true);
        Part(panel,"Seal",dark,0,.046f,0,.13f,.09f,2.28f);
        Part(root,"Housing",frame,0,3.675f,0,.32f,2.65f,2.5f,true);
        Part(root,"Header",steel,0,2.417f,0,.4f,.12f,2.5f);
        for(int side=-1;side<=1;side+=2){
            Part(root,"Rail",frame,0,1.18f,side*1.19f,.39f,2.36f,.12f,true);
            Part(root,"Rail trim",steel,0,1.18f,side*1.133f,.4f,2.36f,.017f);
            for(int j=1;j<=7;j++)Part(panel,"Seam",dark,side*.056f,j*.295f,0,.006f,.012f,2.25f);
            Part(panel,"Safety stripe",brass,side*.057f,.27f,0,.008f,.061f,2.25f);
            Part(panel,"Inset",frame,side*.057f,1.53f,0,.01f,.30f,.81f);
            Part(panel,"Handle",steel,side*.089f,1.53f,0,.059f,.046f,.59f);
            Part(root,"Sign frame",dark,side*.173f,2.82f,0,.043f,.565f,2.03f);
            var label=Part(root,"Güvenli Oda",board,side*.198f,2.82f,0,1.94f,.505f,1,false,PrimitiveType.Quad);
            label.localRotation=Quaternion.Euler(0,-side*90,0);
            Part(root,"Lamp",light,side*.187f,2.51f,0,.04f,.022f,1.86f);
            for(int edge=-1;edge<=1;edge+=2){
                Part(root,"Control",dark,side*.222f,1.32f,edge*1.15f,.076f,.32f,.185f,true);
                Part(root,"Switch",light,side*.266f,1.32f,edge*1.15f,.018f,.152f,.093f);
            }
        }
        var blocker=Group("NavMesh barrier",root);
        blocker.localPosition=new Vector3(.65f,1.35f,0);
        var obstacle=blocker.gameObject.AddComponent<NavMeshObstacle>();
        obstacle.shape=NavMeshObstacleShape.Box;
        obstacle.size=new Vector3(2.06f,2.7f,2.94f);
        obstacle.carving=true;obstacle.carveOnlyStationary=false;
        var audio=root.gameObject.AddComponent<AudioSource>();
        audio.playOnAwake=false;audio.clip=AssetDatabase.LoadAssetAtPath<AudioClip>(Home+"Door.wav");
        if(!audio.clip)throw new Exception("Door.wav bulunamadı.");
        audio.spatialBlend=.75f;audio.minDistance=2;audio.maxDistance=12;audio.volume=.52f;
        var door=root.gameObject.AddComponent<ShelterDoor>();
        door.shutter=panel;door.player=player;door.motor=audio;
    }
    static void Tell(string t)=>EditorUtility.DisplayDialog("Detour",t,"Tamam");
    [MenuItem("Tools/Detour/Guvenli Oda/Kapi ve tavani kur")]
    static void Install(){
        if(!Ready())return;
        Transform door=null,roof=null;
        try{
            var a=Wall("SafeRoom_East_01",-15.75f);
            var b=Wall("SafeRoom_East_02",-19.75f);
            var player=Find("Player");
            if(!player||!player.GetComponent<PlayerInteraction>())throw new Exception("PlayerInteraction bulunamadı.");
            var ra=a.GetComponent<Renderer>();var rb=b.GetComponent<Renderer>();
            if(!ra||!rb||Mathf.Abs(ra.bounds.min.z+16.5f)>.08f||Mathf.Abs(rb.bounds.max.z+19)>.08f)
                throw new Exception("Kapı açıklığı plana uymuyor.");
            bool addDoor=!Find(Door),addRoof=!Find(Roof);
            if(!addDoor&&!addRoof){Tell("Kapı ve tavan zaten kurulu.");return;}
            if(addDoor){door=Group(Door);BuildDoor(door,player,a.gameObject.layer);}
            if(addRoof){roof=Group(Roof);BuildRoof(roof);}
            AssetDatabase.SaveAssets();
        }catch(Exception e){
            if(door)UnityEngine.Object.DestroyImmediate(door.gameObject);
            if(roof)UnityEngine.Object.DestroyImmediate(roof.gameObject);
            Tell(e.Message);return;
        }
        Undo.IncrementCurrentGroup();int id=Undo.GetCurrentGroup();
        if(door)Undo.RegisterCreatedObjectUndo(door.gameObject,"Güvenli oda kapısı");
        if(roof)Undo.RegisterCreatedObjectUndo(roof.gameObject,"Tavan");
        Undo.CollapseUndoOperations(id);
        UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
        Tell("Hazır. Ctrl+S ile kaydet. Kapıya veya yeşil düğmeye bakıp F tuşuna bas.");
    }
    static bool Ready(){
        if(EditorApplication.isPlayingOrWillChangePlaymode||SceneManager.GetActiveScene().name!="SampleScene"){
            Tell("Play modundan çık ve SampleScene aç.");return false;
        }
        return true;
    }
    [MenuItem("Tools/Detour/Guvenli Oda/Sadece tavani kaldir")]
    static void RemoveRoof()=>Remove(false);
    [MenuItem("Tools/Detour/Guvenli Oda/Kapi ve tavani kaldir")]
    static void RemoveBoth()=>Remove(true);
    static void Remove(bool both){
        if(!Ready())return;
        var roof=Find(Roof);var door=both?Find(Door):null;
        Undo.IncrementCurrentGroup();int id=Undo.GetCurrentGroup();
        if(roof&&roof.Find("Beton tavan"))Undo.DestroyObjectImmediate(roof.gameObject);
        if(door&&door.GetComponent<ShelterDoor>())Undo.DestroyObjectImmediate(door.gameObject);
        Undo.CollapseUndoOperations(id);
    }
}
}
#endif
