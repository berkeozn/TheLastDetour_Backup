#if UNITY_EDITOR
using UnityEngine;
using UnityEditor;
using UnityEngine.Rendering;
using System.Collections.Generic;
using System.Globalization;

namespace LastDetour.Plan {
 public static class MazeDecorPlan {
    const string root="Assets/DetourPlan";
    const string folder=root+"/Generated";
    const string prefix="Plan_";
    static readonly string[] groups={
        "H02- H016- H015- H018+ V016- V030+ V035+",
        "H028- V010+ V033- H05+",
        "H022+ H03+ H09- H07+ V013+ V05+",
        "V03+ H026- H017- V09- H019+ H012- V024+ V032+",
        "V028+ H08+",
        "V022- H021- V034+ V01+",
        "V036+",
        "V023+",
        "V04-"
    };
    static readonly string[] previous={"RustPipes","DetourPanel","DetourVent","DT_Kan","DT_Kagit","DT_Nem","DT_Yazi"};
    static bool Occupied(Transform wall){
        foreach(Transform c in wall){
            if(c.name.StartsWith(prefix) || System.Array.IndexOf(previous,c.name)>=0) return true;
        }
        return false;
    }
    [MenuItem("Tools/Detour/Labirent Plani/Uygula")]
    static void Run(){
        var maze=Selection.activeTransform;
        if(EditorApplication.isPlayingOrWillChangePlaymode || !maze || !maze.gameObject.scene.IsValid() ||
           maze.name!="Maze" || !maze.parent || maze.parent.name!="Environment"){
            EditorUtility.DisplayDialog("Detour","Play modundan çık ve Hierarchy'de Environment altındaki Maze objesini seç.","Tamam");return;
        }
        Shader shader=Shader.Find("Universal Render Pipeline/Lit");
        if(!shader || !AssetDatabase.IsValidFolder(root+"/Art")){
            EditorUtility.DisplayDialog("Detour","Assets/DetourPlan/Art klasörü ve URP/Lit gerekli.","Tamam");return;
        }
        if(!AssetDatabase.IsValidFolder(folder)) AssetDatabase.CreateFolder(root,"Generated");
        int added=0, skipped=0;
        var report=new List<string>();
        Undo.IncrementCurrentGroup();
        int group=Undo.GetCurrentGroup();
        try{
            for(int k=0;k<groups.Length;k++) foreach(string key in groups[k].Split(' ')){
                string id="Maze_"+key.Substring(0,key.Length-1);
                Transform wall=maze.Find(id);
                if(!wall || Occupied(wall) || !Put(wall,k,key.EndsWith("+")?1:-1,shader,added)){
                    skipped++;report.Add(id);continue;
                }
                added++;
            }
        }
        finally{
            Undo.SetCurrentGroupName("Labirent dekor planı");
            Undo.CollapseUndoOperations(group);
            AssetDatabase.SaveAssets();
        }
        string message="Eklenen: "+added+"   Atlanan: "+skipped;
        if(skipped>0) message+="\nMevcut dekor, eksik veya uyumsuz duvar: "+string.Join(", ",report);
        Debug.Log(message);
        EditorUtility.DisplayDialog("Detour",message,"Tamam");
    }
    static bool Put(Transform wall,int k,int sign,Shader shader,int seed){
        var f=wall.GetComponent<MeshFilter>();
        if(!f || !f.sharedMesh || Vector3.Dot(wall.up,Vector3.up)<.99f)return false;
        var bounds=f.sharedMesh.bounds;
        Vector3 s=wall.lossyScale;
        if(s.x<=0||s.y<=0||s.z<=0)return false;
        var size=Vector3.Scale(bounds.size,s);
        bool horizontal=size.x>size.z;
        float len=Mathf.Max(size.x,size.z), depth=Mathf.Min(size.x,size.z);
        if(len<2.4f || depth>0.8f || size.y<3.6f || horizontal!=wall.name.StartsWith("Maze_H"))return false;
        string[] labels={"Boru","Pano","Izgara","Nem","Kan","Kagit","Neden","Sana","Baba"};
        float[] heights={2.90f,1.43f,2.25f,1.27f,1.04f,.009f,1.56f,1.61f,1.49f};
        Mesh mesh;Material[] mats;
        float w=1,h=1;
        if(k==0){
            mesh=PipeParts.Build(Mathf.Floor((len-.65f)*100)*.01f);
            mats=PipeParts.Mats(shader);
        }else if(k<=2){
            mesh=SteelParts.Build(k==2?"Vent":"Panel",k==2);
            mats=SteelParts.Materials(shader,k==2);
        }else{
            bool paper=k==5;
            mesh=StoryParts.MakeMesh(paper);
            mats=new Material[paper?3:1];
            for(int m=0;m<mats.Length;m++){
                string art=k==3?"Damp"+(seed%2):k==4?"Stain"+(seed%2):paper?"Page"+m:"Line"+(k-6);
                mats[m]=StoryParts.MakeMat(shader,art,!paper,k-3);
                if(!mats[m])return false;
            }
            w=k==3?1.88f:k==4? .94f:paper?1f:2.05f;
            h=k==3?2.52f:k==4?1.02f:paper?1f:w*.25f;
        }
        Vector3 normal=sign*(horizontal?Vector3.forward:Vector3.right);
        Vector3 side=horizontal?Vector3.right:Vector3.forward;
        float offset=k==3||k==4||k==5?Mathf.Min((len-w)*.35f,.2f)*(seed%2==0?1:-1):0;
        Vector3 shift=normal*(depth*.5f+(k==0? .012f:k<=2? .001f:.006f))+Vector3.up*(heights[k]-size.y*.5f)+side*offset;
        var obj=new GameObject(prefix+labels[k],typeof(MeshFilter),typeof(MeshRenderer));
        var t=obj.transform;
        t.SetParent(wall,false);
        t.localPosition=bounds.center+new Vector3(shift.x/s.x,shift.y/s.y,shift.z/s.z);
        t.localRotation=Quaternion.LookRotation(normal,Vector3.up);
        t.localScale=new Vector3(w/(horizontal?s.x:s.z),h/s.y,1f/(horizontal?s.z:s.x));
        obj.GetComponent<MeshFilter>().sharedMesh=mesh;
        var rend=obj.GetComponent<MeshRenderer>();
        rend.sharedMaterials=mats;
        if(k>=3)rend.shadowCastingMode=ShadowCastingMode.Off;
        Undo.RegisterCreatedObjectUndo(obj,"Labirent dekor planı");
        return true;
    }

    [MenuItem("Tools/Detour/Labirent Plani/Secileni diger yuze tasi")]
    static void Flip(){
        if(EditorApplication.isPlayingOrWillChangePlaymode)return;
        foreach(Transform selected in Selection.transforms){
            Transform t=selected;
            if(!t.name.StartsWith(prefix)){
                t=null;
                foreach(Transform c in selected)if(c.name.StartsWith(prefix)){t=c;break;}
            }
            if(!t || !t.parent || !t.gameObject.scene.IsValid())continue;
            var part=t.GetComponent<MeshFilter>();var wall=t.parent.GetComponent<MeshFilter>();
            if(!part||!part.sharedMesh||!AssetDatabase.GetAssetPath(part.sharedMesh).StartsWith(folder+"/")||!wall||!wall.sharedMesh)continue;
            var b=wall.sharedMesh.bounds;
            Vector3 p=t.localPosition;
            if(Mathf.Abs((t.localRotation*Vector3.forward).x)>.5f)p.x=2*b.center.x-p.x;
            else p.z=2*b.center.z-p.z;
            Undo.RecordObject(t,"Dekoru çevir");
            t.localPosition=p;
            t.localRotation=Quaternion.AngleAxis(180,Vector3.up)*t.localRotation;
        }
    }
 }

 internal static class PipeParts {
 const string Folder="Assets/DetourPlan/Generated";
public static Material[] Mats(Shader shader){return new Material[]{
                        Mat(shader,"Oxide",Color.white,.36f,.31f,true),
                        Mat(shader,"Clamps",new Color(.28f,.29f,.28f),.58f,.4f,false),
                        Mat(shader,"Valve",new Color(.57f,.105f,.056f),.32f,.37f,false)
                    };}
static Material Mat(Shader shader,string name,Color c,float metallic,float smooth,bool rust)
        {
            string path=Folder+"/"+name+".mat";
            Material m=AssetDatabase.LoadAssetAtPath<Material>(path);
            if(m) return m;
            m=new Material(shader);
            m.SetColor("_BaseColor",c);
            m.SetFloat("_Metallic",metallic);
            m.SetFloat("_Smoothness",smooth);
            if(rust) m.SetTexture("_BaseMap",Rust());
            AssetDatabase.CreateAsset(m,path);
            return m;
        }

        static Texture2D Rust()
        {
            string path=Folder+"/Rust.asset";
            var map=AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            if(map) return map;
            const int n=512;
            map=new Texture2D(n,n,TextureFormat.RGBA32,true);
            map.wrapMode=TextureWrapMode.Repeat;
            var pixels=new Color32[n*n];
            var rand=new System.Random(821);
            for(int j=0;j<n;j++) for(int i=0;i<n;i++) {
                float u=i/(float)n,v=j/(float)n;
                float a=0;
                for(int k=0;k<5;k++){
                    float f=5*(1<<k),x=u*f,y=v*f;
                    float low=Mathf.Lerp(Mathf.PerlinNoise(x,y),Mathf.PerlinNoise(x-f,y),u);
                    float high=Mathf.Lerp(Mathf.PerlinNoise(x,y-f),Mathf.PerlinNoise(x-f,y-f),u);
                    a+=(Mathf.Lerp(low,high,v)-.5f)*Mathf.Pow(.65f,k);
                }
                float grit=(float)rand.NextDouble()-.5f;
                a+=grit*.115f;
                Color iron=Color.Lerp(new Color(.19f,.20f,.19f),new Color(.46f,.47f,.42f),.68f+a);
                Color oxide=Color.Lerp(new Color(.24f,.105f,.058f),new Color(.67f,.34f,.15f),a*2);
                Color col=Color.Lerp(iron,oxide,Mathf.SmoothStep(0,1,(a-.015f)*14))*(1+grit*.34f);
                col.a=1; pixels[i+j*n]=col;
            }
            map.SetPixels32(pixels); map.Apply();
            AssetDatabase.CreateAsset(map,path); return map;
        }

        public static Mesh Build(float length)
        {
            string path=Folder+"/Pipe_"+length.ToString("F2",CultureInfo.InvariantCulture)+".asset";
            Mesh m=AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if(m) return m;
            var g=new Geometry();
            float edge=length*.5f-.28f;
            Vector3 X=Vector3.right,Y=Vector3.up,Z=Vector3.forward;
            for(int row=0;row<2;row++) {
                float h=row*.31f,r=row==0?.085f:.045f;
                Vector3 center=Y*h+Z*.19f;
                g.Tube(center-X*edge,center+X*edge,r,0,20);
                foreach(int side in new[]{-1,1}) {
                    Vector3 start=center+X*(edge*side);
                    g.Elbow(start,side,r);
                    Vector3 mount=start+X*(side*.19f)-Z*.19f;
                    g.Tube(mount-Z*.015f,mount+Z*.032f,r+.032f,1,20);
                }
                int spans=Mathf.Max(1,Mathf.CeilToInt(2*edge/2.3f));
                for(int i=0;i<=spans;i++){
                    Vector3 c=center+X*Mathf.Lerp(-edge+.12f,edge-.12f,i/(float)spans);
                    g.Tube(c-X*.029f,c+X*.029f,r+.012f,1,20);
                    g.Tube(c-Z*.20f,c-Z*r,.024f,1,8);
                }
                if(row==1) continue;
                Vector3 v=center+X*(edge*.33f);
                foreach(int side in new[]{-1,1}) {
                    Vector3 f=v+X*(.16f*side);
                    g.Tube(f-X*.025f,f+X*.025f,.132f,1,24);
                    for(int i=0;i<8;i++) {
                        float a=i*Mathf.PI/4;
                        Vector3 bolt=f+.109f*(Y*Mathf.Cos(a)+Z*Mathf.Sin(a));
                        g.Tube(bolt-X*.039f,bolt+X*.039f,.014f,1,6);
                    }
                }
                g.Tube(v-X*.105f,v+X*.105f,.108f,0,20);
                g.Tube(v,v+Z*.221f,.036f,1,12);
                v+=Z*.215f;
                for(int i=0;i<24;i++){
                    float a=i*Mathf.PI/12,b=(i+1)*Mathf.PI/12;
                    Vector3 p=v+.145f*(X*Mathf.Cos(a)+Y*Mathf.Sin(a));
                    Vector3 q=v+.145f*(X*Mathf.Cos(b)+Y*Mathf.Sin(b));
                    g.Tube(p,q,.014f,2,8,false);
                    if(i%6==0) g.Tube(v,p,.012f,2,8,false);
                }
            }
            m=new Mesh(); m.name="Detour Pipes";
            m.indexFormat=UnityEngine.Rendering.IndexFormat.UInt32;
            m.SetVertices(g.pos); m.SetNormals(g.norm); m.SetUVs(0,g.uv);
            m.subMeshCount=3;
            for(int i=0;i<3;i++) m.SetTriangles(g.tri[i],i);
            m.RecalculateBounds();
            AssetDatabase.CreateAsset(m,path);
            return m;
        }

        class Geometry {
            public List<Vector3> pos=new List<Vector3>(), norm=new List<Vector3>();
            public List<Vector2> uv=new List<Vector2>();
            public List<int>[] tri={new List<int>(),new List<int>(),new List<int>()};
            void V(Vector3 p,Vector3 n,float u,float v){pos.Add(p);norm.Add(n);uv.Add(new Vector2(u,v));}
            void Ring(Vector3 c,Vector3 d,Vector3 a,float r,int count,int mat,float u,bool join){
                Vector3 b=Vector3.Cross(d,a);
                for(int i=0;i<=count;i++){
                    float t=i/(float)count, angle=2*Mathf.PI*t;
                    Vector3 n=a*Mathf.Cos(angle)+b*Mathf.Sin(angle);
                    int k=pos.Count,j=k-count-1;
                    V(c+r*n,n,u,t);
                    if(join && i>0) tri[mat].AddRange(new[]{j-1,j,k,k,k-1,j-1});
                }
            }
            public void Tube(Vector3 p,Vector3 q,float r,int mat,int count,bool caps=true) {
                Vector3 d=(q-p).normalized;
                Vector3 a=Vector3.Cross(Mathf.Abs(d.y)<.98f?Vector3.up:Vector3.right,d).normalized;
                Ring(p,d,a,r,count,mat,0,false);
                Ring(q,d,a,r,count,mat,(q-p).magnitude/(6.283185f*r),true);
                if(!caps) return;
                foreach(int side in new[]{-1,1}){
                    Vector3 c=side<0?p:q, n=d*side;
                    int start=pos.Count;
                    V(c,n,.5f,.5f);
                    for(int i=0;i<=count;i++){
                        float t=2*Mathf.PI*i/count;
                        float x=Mathf.Cos(t),y=Mathf.Sin(t);
                        V(c+r*(a*x+Vector3.Cross(n,a)*y),n,.5f+.5f*x,.5f+.5f*y);
                        if(i>0) tri[mat].AddRange(new[]{start,start+i,start+i+1});
                    }
                }
            }
            public void Elbow(Vector3 start,int side,float r){
                for(int i=0;i<=10;i++){
                    float a=Mathf.PI*.05f*i;
                    Vector3 c=start+new Vector3(side*Mathf.Sin(a),0,Mathf.Cos(a)-1)*.19f;
                    Ring(c,new Vector3(side*Mathf.Cos(a),0,-Mathf.Sin(a)),Vector3.up,r,20,0,.19f*a/(6.283185f*r),i>0);
                }
            }
        }
    }

 internal static class SteelParts {
 const string Folder="Assets/DetourPlan/Generated";
static Material Mat(Shader shader,string name,Color c,float metallic,float smooth,bool rust)
        {
            string path=Folder+"/"+name+".mat";
            Material m=AssetDatabase.LoadAssetAtPath<Material>(path);
            if(m) return m;
            m=new Material(shader);
            m.SetColor("_BaseColor",c);
            m.SetFloat("_Metallic",metallic);
            m.SetFloat("_Smoothness",smooth);
            if(name=="Red" || name=="Green"){
                m.EnableKeyword("_EMISSION");
                m.SetColor("_EmissionColor",c.linear*2.4f);
                m.globalIlluminationFlags=MaterialGlobalIlluminationFlags.None;
            }
            if(rust) m.SetTexture("_BaseMap",Rust());
            AssetDatabase.CreateAsset(m,path);
            return m;
        }

        static Texture2D Rust()
        {
            string path=Folder+"/Rust.asset";
            var map=AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            if(map) return map;
            const int n=512;
            map=new Texture2D(n,n,TextureFormat.RGBA32,true);
            map.wrapMode=TextureWrapMode.Repeat;
            var pixels=new Color32[n*n];
            var rand=new System.Random(821);
            for(int j=0;j<n;j++) for(int i=0;i<n;i++) {
                float u=i/(float)n,v=j/(float)n;
                float a=0;
                for(int k=0;k<5;k++){
                    float f=5*(1<<k),x=u*f,y=v*f;
                    float low=Mathf.Lerp(Mathf.PerlinNoise(x,y),Mathf.PerlinNoise(x-f,y),u);
                    float high=Mathf.Lerp(Mathf.PerlinNoise(x,y-f),Mathf.PerlinNoise(x-f,y-f),u);
                    a+=(Mathf.Lerp(low,high,v)-.5f)*Mathf.Pow(.65f,k);
                }
                float grit=(float)rand.NextDouble()-.5f;
                a+=grit*.115f;
                Color iron=Color.Lerp(new Color(.19f,.20f,.19f),new Color(.46f,.47f,.42f),.68f+a);
                Color oxide=Color.Lerp(new Color(.24f,.105f,.058f),new Color(.67f,.34f,.15f),a*2);
                Color col=Color.Lerp(iron,oxide,Mathf.SmoothStep(0,1,(a-.015f)*14))*(1+grit*.34f);
                col.a=1; pixels[i+j*n]=col;
            }
            map.SetPixels32(pixels); map.Apply();
            AssetDatabase.CreateAsset(map,path); return map;
        }


        public static Material[] Materials(Shader shader,bool vent){
            var a=new List<Material>{
                Mat(shader, "WornSteel",Color.white,.33f,.26f,true),
                Mat(shader, "Shadow",new Color(.063f,.069f,.07f),.1f,.15f,false),
                Mat(shader, "Nickel",new Color(.46f,.445f,.395f),.62f,.46f,false)
            };
            if(!vent){
                a.Add(Mat(shader,"Ochre",new Color(.93f,.62f,.11f),.05f,.28f,false));
                a.Add(Mat(shader,"Red",new Color(.96f,.075f,.02f),.12f,.55f,false));
                a.Add(Mat(shader,"Green",new Color(.02f,.86f,.31f),.12f,.55f,false));
            }
            return a.ToArray();
        }

        public static Mesh Build(string label,bool vent){
            string path=Folder+"/"+label+".asset";
            Mesh mesh=AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if(mesh) return mesh;
            var g=new Geometry();
            if(vent) g.Grille(); else g.Cabinet();
            mesh=new Mesh();
            mesh.name=label;
            mesh.SetVertices(g.pos); mesh.SetNormals(g.norm); mesh.SetUVs(0,g.uv);
            mesh.subMeshCount=vent?3:6;
            for(int i=0;i<mesh.subMeshCount;i++) mesh.SetTriangles(g.tri[i],i);
            mesh.RecalculateBounds();
            AssetDatabase.CreateAsset(mesh,path);
            return mesh;
        }
        class Geometry {
            public List<Vector3> pos=new List<Vector3>(), norm=new List<Vector3>();
            public List<Vector2> uv=new List<Vector2>();
            public List<int>[] tri={new List<int>(),new List<int>(),new List<int>(),new List<int>(),new List<int>(),new List<int>()};
            void V(Vector3 p,Vector3 n,float u,float v){pos.Add(p);norm.Add(n);uv.Add(new Vector2(u,v));}
            void Ring(Vector3 c,Vector3 d,Vector3 a,float r,int count,int mat,float u,bool join){
                Vector3 b=Vector3.Cross(d,a);
                for(int i=0;i<=count;i++){
                    float t=i/(float)count, angle=2*Mathf.PI*t;
                    Vector3 n=a*Mathf.Cos(angle)+b*Mathf.Sin(angle);
                    int k=pos.Count,j=k-count-1;
                    V(c+r*n,n,u,t);
                    if(join && i>0) tri[mat].AddRange(new[]{j-1,j,k,k,k-1,j-1});
                }
            }
            public void Tube(Vector3 p,Vector3 q,float r,int mat,int count,bool caps=true) {
                Vector3 d=(q-p).normalized;
                Vector3 a=Vector3.Cross(Mathf.Abs(d.y)<.98f?Vector3.up:Vector3.right,d).normalized;
                Ring(p,d,a,r,count,mat,0,false);
                Ring(q,d,a,r,count,mat,(q-p).magnitude/(6.283185f*r),true);
                if(!caps) return;
                foreach(int side in new[]{-1,1}){
                    Vector3 c=side<0?p:q, n=d*side;
                    int start=pos.Count;
                    V(c,n,.5f,.5f);
                    for(int i=0;i<=count;i++){
                        float t=2*Mathf.PI*i/count;
                        float x=Mathf.Cos(t),y=Mathf.Sin(t);
                        V(c+r*(a*x+Vector3.Cross(n,a)*y),n,.5f+.5f*x,.5f+.5f*y);
                        if(i>0) tri[mat].AddRange(new[]{start,start+i,start+i+1});
                    }
                }
            }

            void Quad(Vector3 c, Vector3 a, Vector3 b,int mat){
                int i=pos.Count;
                Vector3 n=Vector3.Cross(a,b).normalized;
                float u=i*.013f%1f, v=i*.017f%1f, w=a.magnitude*2.4f,h=b.magnitude*2.4f;
                V(c-a-b,n,u,v); V(c+a-b,n,u+w,v);
                V(c+a+b,n,u+w,v+h); V(c-a+b,n,u,v+h);
                tri[mat].AddRange(new[]{i,i+1,i+2,i,i+2,i+3});
            }
            void Box(float x,float y,float z,float w,float h,float d,int m,float tilt=0,float spin=0){
                Quaternion r=Quaternion.Euler(tilt,0,spin);
                Vector3 c=new Vector3(x,y,z), a=r*Vector3.right*(w*.5f),
                    b=r*Vector3.up*(h*.5f), f=r*Vector3.forward*(d*.5f);
                Quad(c+f,a,b,m); Quad(c-f,-a,b,m);
                Quad(c+a,b,f,m); Quad(c-a,-b,f,m);
                Quad(c+b,f,a,m); Quad(c-b,-f,a,m);
            }
            void Disc(float x,float y,float z,float r,float depth,int m,int sides=16){
                Tube(new Vector3(x,y,z),new Vector3(x,y,z+depth),r,m,sides);
            }
            public void Grille(){
                Box(0,0,.014f,1.04f,.54f,.029f,1);
                for(int i=0;i<9;i++)
                    Box(0,.192f-.048f*i,.055f,.963f,.055f,.008f,0, -37);
                foreach(int k in new[]{-1,1}){
                    Box(0,k*.25f,.046f,1.06f,.057f,.079f,0);
                    Box(k*.505f,0,.046f,.052f,.444f,.079f,0);
                    Box(k*.18f,0,.074f,.013f,.45f,.015f,0);
                    foreach(int j in new[]{-1,0,1}){
                        Disc(j*.502f,k*.25f,.085f,.012f,.007f,2,8);
                        Box(j*.502f,k*.25f,.0925f,.016f,.0028f,.0015f,1,0,35);
                    }
                }
            }
            public void Cabinet(){
                Box(0,0,.086f,.61f,.82f,.174f,0);
                Box(0,0,.178f,.603f,.812f,.014f,1);
                Box(0,0,.196f,.586f,.792f,.025f,0);
                Box(0,.417f,.113f,.648f,.025f,.23f,0);
                foreach(int k in new[]{-1,1}){
                    Tube(new Vector3(-.298f,k*.25f-.055f,.18f),new Vector3(-.298f,k*.25f+.055f,.18f),.018f,2,12);
                    Box(.215f,k*.059f,.234f,.022f,.02f,.064f,2);
                    Disc(.259f,k*.36f,.208f,.009f,.005f,2,6);
                    float x=k*.158f;
                    Tube(new Vector3(x,-.408f,.093f),new Vector3(x,-.463f,.093f),.036f,2,12);
                    Tube(new Vector3(x,-.462f,.093f),new Vector3(x,-.617f,.093f),.023f,1,12);
                    Tube(new Vector3(x,-.61f,.093f),new Vector3(x,-.665f,-.002f),.023f,1,12);
                }
                Box(.215f,0,.263f,.025f,.145f,.024f,1);
                Box(0,.265f,.213f,.408f,.116f,.012f,1);
                for(int j=0;j<2;j++){
                    float x=.109f-j*.218f;
                    Disc(x,.266f,.218f,.036f,.011f,2);
                    Disc(x,.266f,.229f,.026f,.012f,4+j);
                    Disc(x,.266f,.241f,.019f,.004f,4+j);
                }
                // Electrical warning plaque and lightning symbol
                Box(-.022f,.011f,.211f,.17f,.17f,.007f,1,0,45);
                Box(-.022f,.011f,.216f,.15f,.15f,.005f,3,0,45);
                Box(-.025f,.039f,.220f,.018f,.077f,.004f,1,0,-29);
                Box(-.022f,.011f,.220f,.055f,.015f,.004f,1,0,8);
                Box(-.018f,-.017f,.220f,.015f,.076f,.004f,1,0,-29);
                for(int j=0;j<5;j++){
                    float y=-.197f-j*.031f;
                    Box(0,y,.210f,.338f,.015f,.004f,1);
                    Box(0,y+.008f,.218f,.35f,.015f,.024f,0,22);
                }
            }
        }
    }

 internal static class StoryParts {
 const string Folder="Assets/DetourPlan/Generated";
const string Root="Assets/DetourPlan/", Gen=Folder+"/";
public static Material MakeMat(Shader shader,string id,bool transparent,int k){
        string path=Gen+id+".mat";
        var m=AssetDatabase.LoadAssetAtPath<Material>(path);
        if(m)return m;
        var tex=AssetDatabase.LoadAssetAtPath<Texture2D>(Root+"Art/"+id+".png");
        if(!tex){Debug.LogError(id+" dokusu eksik.");return null;}
        m=new Material(shader);
        m.SetTexture("_BaseMap",tex);m.SetColor("_BaseColor",Color.white);
        m.SetFloat("_Smoothness",k==1? .26f:.07f);
        m.SetFloat("_Metallic",0);
        if(transparent){
            m.SetFloat("_Surface",1);m.SetFloat("_Blend",0);
            m.SetFloat("_SrcBlend",(float)BlendMode.SrcAlpha);
            m.SetFloat("_DstBlend",(float)BlendMode.OneMinusSrcAlpha);
            m.SetFloat("_SrcBlendAlpha",(float)BlendMode.One);
            m.SetFloat("_DstBlendAlpha",(float)BlendMode.OneMinusSrcAlpha);
            m.SetFloat("_ZWrite",0);
            if(m.HasProperty("_BlendModePreserveSpecular"))m.SetFloat("_BlendModePreserveSpecular",0);
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");m.DisableKeyword("_ALPHAPREMULTIPLY_ON");
            m.SetOverrideTag("RenderType","Transparent");
            m.SetShaderPassEnabled("ShadowCaster",false);
            m.renderQueue=(int)RenderQueue.Transparent+k;
        }
        AssetDatabase.CreateAsset(m,path);return m;
    }

    public static Mesh MakeMesh(bool paper){
        string path=Gen+(paper?"Papers":"WallMark")+".asset";
        Mesh mesh=AssetDatabase.LoadAssetAtPath<Mesh>(path);
        if(mesh)return mesh;
        var pos=new List<Vector3>(); var uv=new List<Vector2>();
        int num=paper?3:1;
        float[] xs={-.29f,.02f,.28f},zs={.3f,.58f,.26f},angles={-22,31,12};
        var faces=new List<int>[num];
        int div=paper?6:1;
        for(int i=0;i<num;i++){
            faces[i]=new List<int>();
            for(int y=0;y<=div;y++) for(int x=0;x<=div;x++){
                float u=x/(float)div,v=y/(float)div;
                Vector3 p=new Vector3(.5f-u,v-.5f,0);
                if(paper){
                    float curl=.017f*Mathf.Pow(u,5)*Mathf.Pow(v,3)+.003f*Mathf.Sin(u*6.28f);
                    p=new Vector3(xs[i],curl+i*.002f,zs[i])+Quaternion.Euler(0,angles[i],0)*new Vector3((u-.5f)*.213f,0,(v-.5f)*.304f);
                }
                int a=pos.Count;pos.Add(p);uv.Add(new Vector2(u,v));
                if(x>0 && y>0){
                    int j=a-div-2;
                    faces[i].AddRange(new[]{j,a-1,a,j,a,j+1});
                }
            }
        }
        mesh=new Mesh();mesh.name=paper?"Old Papers":"Story Mark";
        mesh.SetVertices(pos);mesh.SetUVs(0,uv);mesh.subMeshCount=num;
        for(int i=0;i<num;i++)mesh.SetTriangles(faces[i],i);
        mesh.RecalculateNormals();mesh.RecalculateTangents();mesh.RecalculateBounds();
        AssetDatabase.CreateAsset(mesh,path);return mesh;
    }
 }
}
#endif
