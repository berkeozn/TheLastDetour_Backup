#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;
using System.Collections.Generic;
namespace LastDetour.Rooms {
public static class RoomsTool {
    const string Base="Assets/DetourRooms/", Gen=Base+"Generated/", Title="DetourRooms_01";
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
        var pairs=new List<KeyValuePair<Material,List<CombineInstance>>>(bits);
        pairs.Sort((l,r)=>string.CompareOrdinal(l.Key.name,r.Key.name));
        foreach(var pair in pairs){
            Mesh sub=new Mesh();sub.indexFormat=UnityEngine.Rendering.IndexFormat.UInt32;sub.CombineMeshes(pair.Value.ToArray(),true,true);
            tmp.Add(new CombineInstance{mesh=sub,transform=Matrix4x4.identity});mats.Add(pair.Key);
        }
        var all=new Mesh();all.indexFormat=UnityEngine.Rendering.IndexFormat.UInt32;all.name=part.name;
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
        Vector3 pivot=new Vector3(x,fallen? .24f:0,z);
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
        Block(fallen?x-.46f:x,fallen? .24f:.43f,z,fallen? .91f:.43f,fallen? .46f:.85f,.43f);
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
    static Material steel, enamel, teal, tile, plaster, carton;
    static void Lamp(string label,float x,float z,float strength,bool warm){
        Begin(label,x,z);
        var l=new GameObject("Isik").AddComponent<Light>();
        l.transform.SetParent(part,false);l.transform.localPosition=new Vector3(0,2.55f,0);
        l.type=LightType.Point;l.range=5.7f;l.intensity=strength;l.color=warm?new Color(1,.74f,.48f):new Color(.67f,.81f,.94f);
        l.shadows=LightShadows.None;
        bits.Clear();
    }
    static void Sign(int id,float x,float z,float yaw,float h=2.05f){
        Begin("Levha_"+id,x,z,yaw);
        B(brass,0,h,0,1.12f,.31f,.033f);
        B(Mat("Levha"+id,"FFFFFF",.08f,"Levha"+id),0,h,0,1.08f,.28f,.04f);
        Finish();
    }
    static void Walls(Scene scene){
        Begin("Duvarlar",0,0);
        for(int k=0;k<4;k++){
            int count=k==0?9:k==1?11:k==2?2:1;
            for(int i=1;i<=count;i++){
                string key=k==0?"H0"+i:k==1?"V0"+i:k==2?"West_0"+i:"South";
                var go=Find(scene,"Restaurant_"+key);
                if(!go)continue;
                var r=go.GetComponent<MeshRenderer>();if(!r) continue;
                Bounds b=r.bounds;
                bool horiz=b.size.x>b.size.z;
                float len=horiz?b.size.x:b.size.z, thickness=horiz?b.size.z:b.size.x;
                if(thickness>.6f || b.size.y<3f) continue;
                for(int sign=-1;sign<=1;sign+=2){
                    if(k>=2 && sign<0)continue;
                    float off=sign*(thickness*.5f+.008f);
                    Line(b.center.x+(horiz?0:off),b.center.z+(horiz?off:0),len,horiz?0:90);
                }
            }
        }
        foreach(string name in new[]{"Wall_East","Wall_North"}){
            var wall=Find(scene,name);if(!wall)continue;
            var mr=wall.GetComponent<MeshRenderer>();if(!mr)continue;
            bool east=name=="Wall_East";
            float side=(east?mr.bounds.min.x:mr.bounds.min.z)-.009f;
            if(side>29 && side<=30)Line(east?side:17.5f,east?17.5f:side,24.98f,east?90:0);
        }
        Finish();
    }
    static void Line(float x,float z,float len,int yaw){
        B(plaster,x,3.08f,z,len-.018f,3.835f,.014f,yaw);
        B(teal,x,.59f,z,len-.018f,1.17f,.015f,yaw);
        B(oak,x,1.155f,z,len-.01f,.085f,.051f,yaw);
        B(brass,x,1.193f,z,len-.01f,.015f,.054f,yaw);
        B(dark,x,.065f,z,len-.01f,.13f,.047f,yaw);
    }
    static void Worktop(string name,float x,float z,float w,float yaw,bool wood){
        Begin(name,x,z,yaw);
        B(wood?oak:steel,0,.47f,0,w,.85f,.75f);
        B(wood?dark:enamel,0,.912f,0,w+.045f,.068f,.84f);
        B(iron,0,.067f,0,w-.1f,.11f,.69f);
        int n=Mathf.CeilToInt(w/.72f);
        for(int j=0;j<n;j++){
            float t=-w*.5f+(j+.5f)*w/n;
            B(wood?oak:steel,t,.47f,-.389f,w/n-.014f,.755f,.032f);
            B(wood?brass:iron,t,.75f,-.42f,.18f,.027f,.04f);
        }
        Block(0,.47f,0,w,.94f,.82f);
    }
    static void Sink(float x){
        B(iron,x,.951f,0,.59f,.012f,.423f);
        B(steel,x,.962f,0,.52f,.012f,.36f);
        C(dark,x,.971f,0,.063f,.008f);
        C(steel,x,1.08f,.27f,.037f,.272f);
        B(steel,x,1.21f,.16f,.036f,.039f,.245f);
        C(steel,x,1.18f,.047f,.037f,.091f);
    }
    static void Kitchen(){
        Worktop("Mutfak_Ocak",10.25f,29.23f,8.75f,0,false);
        B(tile,0,1.61f,.56f,8.85f,1.46f,.04f);
        Sink(-3.4f);Sink(-2.55f);
        for(int i=0;i<4;i++){
            float t=-.9f+i*.53f;
            C(iron,t,.966f,0,.41f,.038f);C(steel,t,1.104f,0,.335f,.25f);
            C(iron,t,1.24f,0,.35f,.028f);C(dark,t,1.277f,0,.082f,.053f);
            B(iron,t,1.16f,0,.47f,.045f,.07f);
        }
        B(steel,-.09f,2.31f,.05f,2.65f,.26f,1.05f);
        B(iron,-.09f,2.18f,.05f,2.44f,.02f,.9f);
        B(steel,-.09f,2.89f,.29f,1.62f,.94f,.43f);
        for(int i=0;i<7;i++) C(china,2.57f,.96f+i*.022f,-.06f,.33f,.023f);
        Finish();
        Worktop("Mutfak_Hazirlik",10.5f,25.2f,2.24f,0,false);
        B(oak,-.65f,.97f,0,.67f,.043f,.5f);B(iron,-.72f,1,-.04f,.35f,.018f,.07f,18);
        C(enamel,.74f,1.05f,.08f,.23f,.21f);Finish();
        Begin("Sogutucu",5.86f,26.86f,90);
        B(steel,0,1.12f,0,1.86f,2.22f,.92f);
        foreach(int k in new[]{-1,1}){
            B(enamel,k*.46f,1.22f,.48f,.895f,1.9f,.055f);
            B(iron,k*.106f,1.14f,.543f,.039f,.61f,.064f);
        }
        for(int k=0;k<4;k++)B(iron,0,.064f+k*.053f,.47f,1.69f,.026f,.025f);
        Block(0,1.1f,0,1.86f,2.2f,1);Finish();
    }
    static void Rack(string label,float x,float z,float yaw,bool files){
        Begin(label,x,z,yaw);
        foreach(int i in new[]{-1,1})foreach(int j in new[]{-1,1})
            B(iron,i*1.03f,1,j*.27f,.044f,2,.044f);
        for(int i=0;i<4;i++){
            float y=.14f+.525f*i;
            B(steel,0,y,0,2.13f,.046f,.6f);
            if(files){
                for(int j=0;j<13;j++){
                    if((j+i)%7==0)continue;
                    float a=-.91f+.15f*j;
                    B(j%3==0?cloth:teal,a,y+.221f,0,.125f,.396f,.39f);
                    B(paper,a,y+.28f,-.2f,.097f,.13f,.016f);
                }
            }else for(int j=-1;j<2;j++){
                float t=j*.64f;
                if((i+j)%3==0){
                    for(int p=-1;p<2;p++){
                        C(green,t+p*.144f,y+.16f,0,.11f,.27f);
                        C(paper,t+p*.144f,y+.15f,0,.114f,.1f);
                        C(green,t+p*.144f,y+.34f,0,.045f,.11f);
                    }
                }else{
                    B(carton,t,y+.207f,0,.55f,.367f,.441f);
                    B(paper,t,y+.208f,0,.074f,.371f,.448f);
                    B(dark,t+.137f,y+.23f,-.226f,.14f,.062f,.01f);
                }
            }
        }
        Block(0,1,0,2.14f,2,.61f);Finish();
    }
    static void Lockers(string name,float x,float z,int count,float yaw){
        Begin(name,x,z,yaw);
        B(iron,0,.98f,0,count*.54f,1.95f,.55f);
        for(int i=0;i<count;i++){
            float p=.54f*(i-(count-1)*.5f);
            B(i%3==0?steel:teal,p,1,-.293f,.52f,1.867f,.042f);
            for(int j=0;j<4;j++)B(iron,p,1.64f+.052f*j,-.318f,.314f,.021f,.014f);
            B(brass,p-.18f,.94f,-.34f,.039f,.18f,.052f);
            B(paper,p,1.368f,-.318f,.152f,.073f,.014f);
        }
        Block(0,.98f,0,count*.54f,1.96f,.65f);Finish();
    }
    static void Bench(string name,float x,float z,float yaw,bool padded){
        Begin(name,x,z,yaw);
        B(oak,0,.36f,0,2.59f,.165f,.63f);
        foreach(int i in new[]{-1,1})B(iron,i*1.09f,.16f,0,.089f,.32f,.525f);
        if(padded){
            for(int i=-1;i<=1;i++){
                B(cloth,i*.85f,.492f,0,.831f,.132f,.611f);
                B(cloth,i*.85f,.805f,.288f,.831f,.65f,.147f);
            }
            foreach(int i in new[]{-1,1})B(dark,i*1.275f,.58f,0,.081f,.41f,.62f);
        }
        Block(0,padded? .53f:.22f,0,2.6f,padded?1.06f:.44f,.68f);Finish();
    }
    static void OtherRooms(){
        Rack("Depo_01",18,29.4f,0,false);Rack("Depo_02",21,29.4f,0,false);
        Rack("Depo_03",16.62f,26.31f,-90,false);
        Begin("Depo_Koliler",21.45f,24.28f);
        for(int i=0;i<3;i++){
            B(carton,i==1? .35f:-.35f,i==2? .82f:.28f,0,.68f,.54f,.59f);
            B(paper,i==1? .35f:-.35f,i==2? .82f:.28f,0,.08f,.544f,.598f);
        }
        Block(0,.54f,0,1.4f,1.08f,.61f);Finish();
        Lockers("Personel_Dolaplar",26.7f,29.4f,8,0);
        Bench("Personel_Bank",26.7f,27.73f,0,false);
        Worktop("Personel_Masa",28,25,2,0,true);
        C(china,.67f,1.01f,.09f,.13f,.13f);C(dark,.67f,1.076f,.09f,.107f,.005f);
        Chair(-.71f,.96f,180);Finish();
        Worktop("Mudur_Masa",25.68f,19.16f,1.99f,0,true);
        B(teal,-.52f,.958f,.01f,.42f,.02f,.34f,11);B(paper,-.49f,.973f,.01f,.31f,.01f,.29f,7);
        B(dark,.57f,.988f,.04f,.36f,.08f,.245f);B(iron,.57f,1.067f,.065f,.413f,.085f,.091f);
        C(brass,0,.966f,.18f,.23f,.04f);C(brass,0,1.15f,.18f,.032f,.38f);
        C(green,0,1.36f,.18f,.34f,.17f);
        Chair(0,.94f,180);Finish();
        Rack("Mudur_Arsiv",27.9f,22.39f,0,true);
        Begin("Pano",25.25f,22.78f);
        B(oak,0,1.67f,0,1.94f,1.15f,.061f);
        B(carton,0,1.67f,-.04f,1.82f,1.045f,.03f);
        for(int i=0;i<7;i++){
            float px=-.65f+i%4*.411f,py=i<4?1.89f:1.45f;
            B(i%2==0?paper:china,px,py,-.065f,.31f,.357f,.009f,0,i*3-10);
            B(red,px,py+.14f,-.078f,.028f,.028f,.02f);
        }
        Finish();
        Worktop("Lavabo",25.36f,16.28f,2.89f,0,false);
        Sink(-.68f);Sink(.68f);
        foreach(int i in new[]{-1,1}){
            B(iron,i*.68f,1.78f,.508f,1.08f,1.01f,.052f);
            B(glass,i*.68f,1.78f,.47f,.99f,.92f,.025f);
        }
        Finish();
        Begin("WC_Kabinler",28.68f,14);
        B(tile,1.054f,1.36f,0,.05f,2.7f,5.57f);
        for(int i=-1;i<=1;i++){
            float t=i*1.71f;
            B(enamel,.73f,.661f,t,.302f,.63f,.54f);
            C(china,.21f,.231f,t,.417f,.456f);C(enamel,.21f,.482f,t,.56f,.082f);
            C(steel,.21f,.524f,t,.39f,.008f);
            B(teal,-.89f,1.06f,t,.062f,1.84f,1.575f);
            B(brass,-.94f,1.07f,t+.55f,.085f,.167f,.042f);
        }
        for(int j=0;j<4;j++)B(steel,0,1.03f,(j-1.5f)*1.71f,1.99f,2.041f,.072f);
        Block(0,1,0,2,2,5.23f);Finish();
        Bench("Bekleme_01",18.59f,5.67f,180,true);
        Bench("Bekleme_02",22.15f,5.67f,180,true);
        Bench("Resepsiyon_Bank",11.83f,5.67f,180,true);
        Lockers("Vestiyer",27.1f,5.65f,8,180);
        Begin("Askilik",29.32f,8.51f);
        B(dark,.26f,1.8f,0,.1f,.17f,3.1f);
        for(int i=-2;i<=2;i++){
            B(brass,.143f,1.83f,i*.6f,.22f,.045f,.05f);
            if(i==1||i==-2)continue;
            B(i==0?cloth:teal,.06f,1.21f,i*.6f,.208f,1.187f,.43f);
            B(oak,.06f,1.67f,i*.6f,.22f,.176f,.535f);
        }
        Block(.059f,.9f,0,.27f,1.8f,3);Finish();
        Begin("Servis_Koridoru",22.74f,17);
        for(int i=-1;i<=1;i++){
            B(iron,0,1.47f+i*.098f,0,.068f,.067f,3.69f);
            foreach(int k in new[]{-1,1})B(brass,0,1.47f+i*.098f,k*1.51f,.119f,.108f,.058f);
        }
        Finish();
        Sign(0,10.96f,22.79f,0);Sign(1,16.14f,22.79f,0);
        Sign(2,22.79f,24,90);Sign(3,22.79f,18.28f,90);Sign(4,22.79f,12,90);
        Sign(5,27.1f,5.45f,180,2.42f);Sign(6,19.77f,15,90);Sign(7,25.36f,16.76f,0,2.58f);
        Lamp("Mutfak_I",10.5f,25.2f,4,false);Lamp("Depo_I",19.6f,26,2.1f,false);
        Lamp("Personel_I",27.7f,25,3.6f,true);Lamp("Ofis_I",26.89f,19.7f,3.2f,true);
        Lamp("WC_I",25.68f,14.5f,2.61f,false);Lamp("Bekleme_I",20.59f,7.64f,2.65f,true);
        Lamp("Vestiyer_I",27.4f,8,2.1f,true);Lamp("Banko_I",7.68f,9,3.4f,true);
        Lamp("Servis_I",21.41f,16.68f,1.6f,false);
    }
    [MenuItem("Tools/Detour/Restoran/1 - Diger odalari kur")]
    static void Run(){
        var s=SceneManager.GetActiveScene();
        if(EditorApplication.isPlayingOrWillChangePlaymode||s.name!="SampleScene"||!Find(s,"DetourDining_01")){
            Msg("Play kapalıyken mevcut salonun olduğu SampleScene sahnesini aç.");return;
        }
        if(Find(s,Title)){Msg("Odalar zaten kurulu.");return;}
        lit=Shader.Find("Universal Render Pipeline/Lit");
        var photo=Find(s,"FamilyPhoto");var news=Find(s,"AccidentNewspaper");
        if(!lit||!photo||!news||Vector3.Distance(photo.transform.position,new Vector3(10.5f,.1f,25.2f))>.45f||
           Vector3.Distance(news.transform.position,new Vector3(28,.1f,25))>.45f){
            Msg("Fotoğraf veya gazete beklenen konumda değil ya da URP eksik. Kurulum durdu.");return;
        }
        foreach(string n in new[]{"Siva","Seramik","Oak","Levha0","Levha1","Levha2","Levha3","Levha4","Levha5","Levha6","Levha7"})
            if(!AssetDatabase.LoadAssetAtPath<Texture2D>(Base+"Art/"+n+".jpg")){Msg("Assets/DetourRooms/Art klasörünü kontrol et.");return;}
        if(!At(s,"Restaurant_West_02",5f,6f) ||
           !At(s,"Restaurant_H03",19.75f,23f) ||
           !At(s,"Restaurant_V06",23f,12f) ||
           !At(s,"Restaurant_V011",15f,6f) ||
           !At(s,"Restaurant_V04",23f,22f) ||
           !At(s,"Restaurant_V05",23f,17f) ||
           !At(s,"Restaurant_H02",13.5f,23f) ||
           !At(s,"Restaurant_V08",20f,17f) ||
           !At(s,"Restaurant_V010",15f,10f) ||
           !At(s,"Restaurant_V07",20f,22.5f) ||
           !At(s,"Restaurant_South",17.5f,5f) ||
           !At(s,"Restaurant_H05",26.5f,17f) ||
           !At(s,"Restaurant_West_01",5f,19.5f) ||
           !At(s,"Restaurant_H01",6.5f,23f) ||
           !At(s,"Restaurant_V02",23f,28.5f) ||
           !At(s,"Restaurant_H09",19.25f,11f) ||
           !At(s,"Restaurant_V01",16f,26.5f) ||
           !At(s,"Restaurant_V03",23f,24f) ||
           !At(s,"Restaurant_V09",20f,11.5f) ||
           !At(s,"Restaurant_H07",6.5f,11f) ||
           !At(s,"Restaurant_H08",13f,11f) ||
           !At(s,"Restaurant_H06",26.25f,11f) ||
           !At(s,"Restaurant_H04",26.25f,23f)){Msg("Duvar konumları plana uymuyor. Kurulum durdu.");return;}
        if(!EditorUtility.DisplayDialog("Restoran","Odalar kurulacak. Fotoğraf mutfak tezgâhına, gazete personel masasına taşınacak. Salon korunacak.","Kur","Vazgeç"))return;
        if(!AssetDatabase.IsValidFolder(Gen.TrimEnd('/'))) AssetDatabase.CreateFolder(Base.TrimEnd('/'),"Generated");
        cube=Shape(PrimitiveType.Cube);cylinder=Shape(PrimitiveType.Cylinder);
        oak=Mat("Ceviz","FFFFFF",.2f,"Oak");iron=Mat("Demir","2E3532");cloth=Mat("Kadife","76352E");
        brass=Mat("Pirinç","B28C56");china=Mat("Porselen","DED8C0");paper=Mat("Kagit","D3BF96");
        dark=Mat("Koyu","38231A");green=Mat("Yesil","294629");red=Mat("Kirmizi","A6371B");
        glass=Mat("Ayna","798D90",.54f);carton=Mat("Koli","976B45");teal=Mat("Lambri","35504A");
        steel=Mat("Celik","747D7A",.31f);enamel=Mat("Emaye","A3ABA2");
        tile=Mat("Seramik","FFFFFF",.2f,"Seramik",3,1);plaster=Mat("Siva","FFFFFF",.12f,"Siva",2,1);
        Undo.IncrementCurrentGroup();int group=Undo.GetCurrentGroup();
        root=new GameObject(Title).transform;
        try{Walls(s);Kitchen();OtherRooms();}
        catch{Object.DestroyImmediate(root.gameObject);throw;}
        Undo.RegisterCreatedObjectUndo(root.gameObject,"Odalar");
        Lift(photo,new Vector3(10.5f,.953f,25.2f));Lift(news,new Vector3(28,.953f,25));
        Undo.SetCurrentGroupName("Restoran odaları");Undo.CollapseUndoOperations(group);
        AssetDatabase.SaveAssets();Selection.activeGameObject=root.gameObject;
        Msg("Odalar hazır. Ctrl+S ile kaydet. Belge düzeni için aynı menüdeki 2. komutu kullan.");
    }
    static void Msg(string text){EditorUtility.DisplayDialog("Detour",text,"Tamam");}
    static bool At(Scene s,string key,float x,float z){
        var g=Find(s,key);return g&&Vector3.Distance(g.transform.position,new Vector3(x,2.5f,z))<.25f;
    }
    [MenuItem("Tools/Detour/Restoran/2 - Fis ve belgeleri duzelt")]
    static void ApplyNote(){Patch(false);}
    [MenuItem("Tools/Detour/Restoran/Belge gorunumunu geri al")]
    static void RestoreNote(){Patch(true);}
    static void Patch(bool restore){
        if(EditorApplication.isPlayingOrWillChangePlaymode){Msg("Play modundan çık.");return;}
        string path="Assets/Scripts/Interaction/ReadableNote.cs";
        if(!System.IO.File.Exists(path)){
            path=null;
            foreach(var id in AssetDatabase.FindAssets("ReadableNote t:MonoScript",new[]{"Assets"})){
                var test=AssetDatabase.GUIDToAssetPath(id);
                if(!test.EndsWith("/ReadableNote.cs"))continue;
                if(path!=null){Msg("Birden fazla ReadableNote.cs var. Değişiklik yapılmadı.");return;}
                path=test;
            }
        }
        if(path==null){Msg("ReadableNote.cs bulunamadı.");return;}
        string Read(string file){return System.IO.File.ReadAllText(file).Replace("\r\n","\n");}
        string original=Read(Base+"Editor/Before.txt"), revised=Read(Base+"Editor/After.txt");
        string from=restore?revised:original,to=restore?original:revised;
        string raw=System.IO.File.ReadAllText(path);
        string code=raw.Replace("\r\n","\n");
        if(code.Contains(to)){Msg("Bu görünüm zaten etkin.");return;}
        if(!code.Contains(from)||!code.Contains("class ReadableNote")||!code.Contains("int openedFrame")||
            code.IndexOf(from,System.StringComparison.Ordinal)!=code.LastIndexOf(from,System.StringComparison.Ordinal)){
            Msg("ReadableNote.cs sürümü farklı. Kod değiştirilmedi. Game penceresini sığacak ölçeğe getir.");return;
        }
        if(!EditorUtility.DisplayDialog("Detour",path+" dosyasının yalnızca belge çizim bölümü değişecek. Dosyanın yedeği proje kökünde DetourBackups içine alınacak. Önce kod editöründe açık değişiklikleri kaydet.",restore?"Geri al":"Uygula","Vazgeç"))return;
        string copy="DetourBackups/ReadableNote_"+System.DateTime.Now.ToString("yyyyMMdd_HHmmss_fff")+".cs.bak";
        System.IO.Directory.CreateDirectory("DetourBackups");
        System.IO.File.Copy(path,copy,false);
        byte[] bytes=System.IO.File.ReadAllBytes(path);
        bool bom=bytes.Length>=3&&bytes[0]==239&&bytes[1]==187&&bytes[2]==191;
        string newline=raw.Contains("\r\n")?"\r\n":"\n";
        string updated=raw.Replace(from.Replace("\n",newline),to.Replace("\n",newline));
        if(updated==raw){Msg("Satır sonları farklı. Değişiklik yapılmadı.");return;}
        try{ System.IO.File.WriteAllText(path,updated,new System.Text.UTF8Encoding(bom)); }
        catch{System.IO.File.Copy(copy,path,true);throw;}
        Debug.Log("Detour: "+path+" güncellendi. Yedek: "+copy);
        AssetDatabase.ImportAsset(path);
    }
}
}
#endif
