#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;
using System.Collections.Generic;
namespace LastDetour.Dining {
public static class DiningTool {
    const string Base="Assets/DetourDining/", Gen=Base+"Generated/", Title="DetourDining_01";
    static Transform root, part;
    static Shader lit;
    static Mesh cube, cylinder;
    static Material oak, iron, cloth, brass, china, glass, green, red, kid, paper, dark;
    static Dictionary<Material,List<CombineInstance>> bits = new Dictionary<Material,List<CombineInstance>>();
    static Material Mat(string name,string hex,float gloss=.2f,string tex=null,float u=1,float v=1){
        string path=Gen+name+".mat";
        var m=AssetDatabase.LoadAssetAtPath<Material>(path);
        if(m)return m;
        m=new Material(lit);
        Color c; ColorUtility.TryParseHtmlString("#"+hex,out c);
        m.SetColor("_BaseColor",c);m.SetFloat("_Smoothness",gloss);
        if(tex!=null){
            m.SetTexture("_BaseMap",AssetDatabase.LoadAssetAtPath<Texture2D>(Base+"Art/"+tex+".jpg"));
            m.SetTextureScale("_BaseMap",new Vector2(u,v));
        }
        AssetDatabase.CreateAsset(m,path);return m;
    }
    static Mesh Shape(PrimitiveType type){
        GameObject g=GameObject.CreatePrimitive(type);
        var mesh=g.GetComponent<MeshFilter>().sharedMesh;
        Object.DestroyImmediate(g);return mesh;
    }
    static void Begin(string name,float x,float z,float yaw=0){
        bits.Clear();
        part=new GameObject(name).transform;
        part.SetParent(root,false);part.localPosition=new Vector3(x,0,z);
        part.localRotation=Quaternion.Euler(0,yaw,0);
    }
    static void Add(Mesh mesh,Material m,Vector3 pos,Vector3 size,Quaternion rot){
        if(!bits.ContainsKey(m))bits[m]=new List<CombineInstance>();
        bits[m].Add(new CombineInstance{mesh=mesh,transform=Matrix4x4.TRS(pos,rot,size)});
    }
    static void B(Material m,float x,float y,float z,float w,float h,float d,float yaw=0,float roll=0){
        Add(cube,m,new Vector3(x,y,z),new Vector3(w,h,d),Quaternion.Euler(0,yaw,roll));
    }
    static void C(Material m,float x,float y,float z,float width,float h,float roll=0){
        Add(cylinder,m,new Vector3(x,y,z),new Vector3(width,h*.5f,width),Quaternion.Euler(0,0,roll));
    }
    static void Finish(){
        var tmp=new List<CombineInstance>();var mats=new List<Material>();
        foreach(var pair in bits){
            Mesh sub=new Mesh();sub.CombineMeshes(pair.Value.ToArray(),true,true);
            tmp.Add(new CombineInstance{mesh=sub,transform=Matrix4x4.identity});mats.Add(pair.Key);
        }
        var all=new Mesh();all.name=part.name;
        all.CombineMeshes(tmp.ToArray(),false,false);
        foreach(var ci in tmp) Object.DestroyImmediate(ci.mesh);
        string path=Gen+part.name+".asset";
        Mesh old=AssetDatabase.LoadAssetAtPath<Mesh>(path);
        if(old){Object.DestroyImmediate(all);all=old;}else AssetDatabase.CreateAsset(all,path);
        part.gameObject.AddComponent<MeshFilter>().sharedMesh=all;
        part.gameObject.AddComponent<MeshRenderer>().sharedMaterials=mats.ToArray();
        bits.Clear();
    }
    static void Block(float x,float y,float z,float w,float h,float d){
        var o=new GameObject("Engel");o.transform.SetParent(part,false);
        o.transform.localPosition=new Vector3(x,y,z);
        var col=o.AddComponent<BoxCollider>();col.size=new Vector3(w,h,d);
        var agent=o.AddComponent<NavMeshObstacle>();agent.shape=NavMeshObstacleShape.Box;
        agent.center=Vector3.zero;agent.size=col.size;agent.carving=true;
    }
    static void Chair(float x,float z,float yaw,bool fallen=false){
        Quaternion r=Quaternion.Euler(0,yaw,0)*(fallen?Quaternion.Euler(0,0,90):Quaternion.identity);
        Vector3 pivot=new Vector3(x,fallen?.24f:0,z);
        void Slat(Material m,float a,float b,float c,float w,float h,float d){
            Add(cube,m,pivot+r*new Vector3(a,b,c),new Vector3(w,h,d),r);
        }
        foreach(int i in new[]{-1,1}){
            Slat(oak,i*.195f,.22f,.18f,.048f,.44f,.048f);
            Slat(oak,i*.195f,.455f,-.19f,.048f,.91f,.048f);
        }
        Slat(oak,0,.422f,0,.47f,.055f,.44f);
        Slat(cloth,0,.466f,0,.448f,.042f,.425f);
        Slat(oak,0,.86f,-.19f,.44f,.105f,.045f);
        for(int i=-1;i<=1;i++)Slat(oak,i*.095f,.65f,-.19f,.029f,.35f,.03f);
        Block(fallen?x-.46f:x,fallen?.24f:.43f,z,fallen?.91f:.43f,fallen?.46f:.85f,.43f);
    }
    static void Place(float x,float z,float yaw,bool child){
        Quaternion q=Quaternion.Euler(0,yaw,0);
        Vector3 pos=new Vector3(x,.8f,z);
        C(china,x,.809f,z,.262f,.018f);C(paper,x,.82f,z,.216f,.006f);
        C(china,x,.824f,z,.19f,.005f);
        Vector3 cup=pos+q*new Vector3(.207f,0,.088f);
        Material m=child?kid:glass;
        C(m,cup.x,.857f,cup.z,.078f,.114f);
        C(dark,cup.x,.9145f,cup.z,.064f,.002f);
        if(child)C(kid,cup.x,.922f,cup.z,.087f,.015f);
        if(child)C(red,cup.x,.967f,cup.z,.009f,.084f,8);
        foreach(int i in new[]{-1,1}){
            Vector3 p=pos+q*new Vector3(.164f*i,.005f,0);
            Add(cube,brass,p,new Vector3(.013f,.008f,.182f),q);
        }
    }
    static void Table(string id,float x,float z,bool family,bool fallen){
        Begin("Masa_"+id,x,z);
        B(oak,0,.758f,0,1.72f,.084f,1.04f);
        B(dark,0,.668f,0,1.53f,.097f,.88f);
        foreach(int i in new[]{-1,1})foreach(int j in new[]{-1,1}){
            B(oak,.722f*i,.36f,.398f*j,.083f,.72f,.083f);
            B(brass,.722f*i,.056f,.398f*j,.09f,.09f,.09f);
        }
        Block(0,.4f,0,1.7f,.8f,1.03f);
        Chair(0,-.79f,0);Chair(0,.79f,180);
        if(family){
            Chair(-1.13f,0,90);
            Place(0,-.322f,0,false);Place(0,.322f,180,false);Place(-.632f,0,90,true);
            C(green,-.237f,.848f,.008f,.094f,.226f,90);
            C(paper,-.24f,.848f,.008f,.096f,.105f,90);
            C(green,-.392f,.848f,.008f,.038f,.095f,90);
            C(green,-.44f,.848f,.008f,.047f,.016f,90);
            B(brass,.675f,.813f,.405f,.22f,.024f,.095f);
            B(Mat("Numara","FFFFFF",.12f,"Seven"),.675f,.906f,.405f,.232f,.162f,.014f);
            var l=new GameObject("Masa lambasi").AddComponent<Light>();
            l.transform.SetParent(part,false);l.transform.localPosition=new Vector3(0,2.65f,0);
            l.type=LightType.Point;l.range=4.6f;l.intensity=3.3f;l.color=new Color(1,.76f,.5f);l.shadows=LightShadows.None;
        }else{
            if(fallen)Chair(1.83f,.12f,0,true);else Chair(1.1f,0,-90);
            if(id=="02" || id=="11")Place(.18f,.295f,180,false);
            B(cloth,-.43f,.804f,0,.318f,.008f,1.03f);
            C(iron,-.43f,.89f,0,.09f,.17f);C(china,-.43f,.99f,0,.068f,.04f);
        }
        Finish();
    }
    static void Picture(float z,int id){
        Begin("Tablo_"+id,5.19f,z,90);
        B(dark,0,1.76f,0,1.56f,1.09f,.066f);
        B(brass,0,1.76f,.036f,1.49f,1.02f,.012f);
        B(Mat("Manzara"+id,"FFFFFF",.06f,"Print"+id),0,1.76f,.045f,1.43f,.953f,.01f);
        Finish();
    }
    static GameObject Find(Scene s,string name){
        foreach(var g in s.GetRootGameObjects())foreach(Transform t in g.GetComponentsInChildren<Transform>(true))
            if(t.name==name)return t.gameObject;
        return null;
    }
    static void Lift(GameObject g,Vector3 point){
        Undo.RecordObject(g.transform,"Restoran ipuçları");
        var r=g.GetComponentInChildren<Renderer>(true);
        Vector3 delta=r?new Vector3(r.bounds.center.x,r.bounds.min.y,r.bounds.center.z)-g.transform.position:Vector3.down*.024f;
        g.transform.position=point-delta;
        PrefabUtility.RecordPrefabInstancePropertyModifications(g.transform);
    }
    [MenuItem("Tools/Detour/Restoran/Salonu Kur")]
    static void Run(){
        var s=SceneManager.GetActiveScene();
        if(EditorApplication.isPlayingOrWillChangePlaymode || s.name!="SampleScene"){
            EditorUtility.DisplayDialog("Detour","Play modundan çık ve SampleScene sahnesini aç.","Tamam");return;
        }
        if(Find(s,Title)){EditorUtility.DisplayDialog("Detour","Salon zaten kurulu.","Tamam");return;}
        var receipt=Find(s,"RestaurantReceipt");var book=Find(s,"ReservationBook");
        var a=Find(s,"Restaurant_H08");var b=Find(s,"Restaurant_V08");
        lit=Shader.Find("Universal Render Pipeline/Lit");
        if(!lit || !a || !b || !receipt || !book ||
           Vector3.Distance(a.transform.position,new Vector3(13,2.5f,11))>.25f ||
           Vector3.Distance(b.transform.position,new Vector3(20,2.5f,17))>.25f ||
           Vector3.Distance(receipt.transform.position,new Vector3(8,.1f,15.75f))>.6f ||
           Vector3.Distance(book.transform.position,new Vector3(7.65f,.1f,9.1f))>.6f){
            EditorUtility.DisplayDialog("Detour","Sahne veya ipuçları plana uymuyor. Değişiklik yapılmadı.","Tamam");return;
        }
        foreach(string n in new[]{"Oak","Tile","Seven","Print0","Print1"})
            if(!AssetDatabase.LoadAssetAtPath<Texture2D>(Base+"Art/"+n+".jpg")){
                EditorUtility.DisplayDialog("Detour","Assets/DetourDining/Art klasörünü kontrol et.","Tamam");return;
            }
        if(!EditorUtility.DisplayDialog("Detour","6 masa, sandalyeler, fayans, banko ve tablolar eklenecek. RestaurantReceipt ve ReservationBook masa üstüne taşınacak. Ctrl+Z ile sahne değişikliklerini geri alabilirsin.","Kur","Vazgeç"))return;
        if(!AssetDatabase.IsValidFolder(Gen.TrimEnd('/')))AssetDatabase.CreateFolder(Base.TrimEnd('/'),"Generated");
        cube=Shape(PrimitiveType.Cube); cylinder=Shape(PrimitiveType.Cylinder);
        oak=Mat("Ceviz","FFFFFF",.24f,"Oak");cloth=Mat("Kadife","713534");brass=Mat("Eskitme","B79255",.32f);
        iron=Mat("Demir","393837");china=Mat("Porselen","E9E0C8",.33f);glass=Mat("Bardak","859A93",.4f);
        green=Mat("Sise","293D26",.35f);red=Mat("Pipet","A93C28");kid=Mat("Cocuk","CB9731");
        paper=Mat("Krem","CDBF9D");dark=Mat("Koyu","39231B");
        Undo.IncrementCurrentGroup();int group=Undo.GetCurrentGroup();
        root=new GameObject(Title).transform;
        try{
            Begin("Fayans",17.5f,17.5f);
            B(Mat("Karo","FFFFFF",.18f,"Tile",10,10),0,-.007f,0,24.95f,.025f,24.95f);
            Finish();
            part.GetComponent<MeshRenderer>().shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            Begin("Resepsiyon",7.65f,9.47f);
            B(oak,0,.432f,0,1.88f,.855f,.61f); B(dark,0,.894f,0,2,.068f,.76f);
            B(brass,0,.75f,-.312f,1.88f,.025f,.022f);Block(0,.465f,0,1.98f,.93f,.74f);Finish();
            Table("07",8,15.75f,true,false);Table("02",8,20.25f,false,false);
            Table("04",12.3f,20.25f,false,true);Table("06",16.54f,20.25f,false,false);
            Table("09",12.3f,14.44f,false,false);Table("11",16.54f,14.44f,false,true);
            Picture(15.75f,0);Picture(20.25f,1);
            Undo.RegisterCreatedObjectUndo(root.gameObject,"Restoran kurulumu");
        }catch{Object.DestroyImmediate(root.gameObject);throw;}
        Lift(receipt,new Vector3(8.5f,.808f,15.65f));Lift(book,new Vector3(7.65f,.936f,9.43f));
        Undo.SetCurrentGroupName("Restoran kurulumu");Undo.CollapseUndoOperations(group);
        AssetDatabase.SaveAssets();Selection.activeGameObject=root.gameObject;
        EditorUtility.DisplayDialog("Detour","Salon kuruldu. Fiş ve defter etkileşimini kontrol et.","Tamam");
    }
}
}
#endif
