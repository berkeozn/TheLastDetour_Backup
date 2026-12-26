#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;
using System.Collections.Generic;

namespace LastDetour.Tools
{
    public static class DetourWallDecor
    {
        const string Folder = "Assets/DetourDecor/Generated";
        const string Vent = "DetourVent", Panel = "DetourPanel";
        const string Menu = "Tools/Detour/";
        [MenuItem(Menu+"Havalandirma/Ekle")] static void AV(){ Apply(Vent,0); }
        [MenuItem(Menu+"Elektrik Panosu/Ekle")] static void AP(){ Apply(Panel,0); }
        [MenuItem(Menu+"Havalandirma/Diger Yuze Tasi")] static void FV(){ Apply(Vent,1); }
        [MenuItem(Menu+"Elektrik Panosu/Diger Yuze Tasi")] static void FP(){ Apply(Panel,1); }
        [MenuItem(Menu+"Havalandirma/Kaldir")] static void RV(){ Apply(Vent,2); }
        [MenuItem(Menu+"Elektrik Panosu/Kaldir")] static void RP(){ Apply(Panel,2); }

        static void Apply(string label,int mode)
        {
            bool vent=label==Vent;
            if (EditorApplication.isPlayingOrWillChangePlaymode) {
                EditorUtility.DisplayDialog("Detour", "Önce Play modundan çık.", "Tamam"); return;
            }
            int count=0;
            var seen=new HashSet<Transform>();
            Undo.IncrementCurrentGroup();
            int group=Undo.GetCurrentGroup();
            foreach(var selected in Selection.transforms) {
                Transform wall=(selected.name==Vent || selected.name==Panel) ? selected.parent : selected;
                if (!wall || !wall.gameObject.scene.IsValid() || !seen.Add(wall)) continue;
                Transform old=wall.Find(label);
                if(old){
                    var part=old.GetComponent<MeshFilter>();
                    if(!part || !part.sharedMesh || AssetDatabase.GetAssetPath(part.sharedMesh)!=Folder+"/"+label+".asset") continue;
                }
                if (mode==2) {
                    if(old && old.GetComponent<MeshFilter>()) { Undo.DestroyObjectImmediate(old.gameObject); count++; }
                    continue;
                }
                if ((mode==0 && old) || (mode==1 && !old)) continue;
                var mf=wall.GetComponent<MeshFilter>();
                if(!mf || !mf.sharedMesh) continue;
                Bounds b=mf.sharedMesh.bounds;
                Vector3 s=wall.lossyScale;
                if(s.x<=0 || s.y<=0 || s.z<=0) continue;
                Vector3 size=Vector3.Scale(b.size,s);
                bool alongX=size.x>=size.z;
                float length=Mathf.Max(size.x,size.z), thick=Mathf.Min(size.x,size.z);
                if(length<1.25f || thick>1.1f || size.y<2.6f || Vector3.Dot(wall.up,Vector3.up)<0.99f) continue;
                Vector3 axis=alongX?Vector3.forward:Vector3.right;
                float sign=1;
                if(mode==1) {
                    if(!old.GetComponent<MeshFilter>()) continue;
                    sign=Vector3.Dot(old.localPosition-b.center,axis)>0?-1:1;
                } else if(SceneView.lastActiveSceneView && SceneView.lastActiveSceneView.camera) {
                    Vector3 cam=wall.InverseTransformPoint(SceneView.lastActiveSceneView.camera.transform.position);
                    if(Vector3.Dot(cam-b.center,axis)<0) sign=-1;
                }
                Transform t=old;
                if(!t) {
                    Shader shader=Shader.Find("Universal Render Pipeline/Lit");
                    if(!shader) { Debug.LogError("URP/Lit bulunamadı."); return; }
                    if(!AssetDatabase.IsValidFolder("Assets/DetourDecor"))
                        AssetDatabase.CreateFolder("Assets","DetourDecor");
                    if(!AssetDatabase.IsValidFolder(Folder))
                        AssetDatabase.CreateFolder("Assets/DetourDecor","Generated");
                    Material[] mats=Materials(shader,vent);
                    Mesh mesh=Build(label,vent);
                    var obj=new GameObject(label,typeof(MeshFilter),typeof(MeshRenderer));
                    t=obj.transform;
                    t.SetParent(wall,false);
                    obj.GetComponent<MeshFilter>().sharedMesh=mesh;
                    obj.GetComponent<MeshRenderer>().sharedMaterials=mats;
                    Undo.RegisterCreatedObjectUndo(obj,"Dekor ekle");
                } else Undo.RecordObject(t,"Dekor yönü");
                float height=vent?Mathf.Min(2.25f,size.y-.36f):1.43f;
                Vector3 delta=axis*sign*(thick*.5f+.001f)+Vector3.up*(height-size.y*.5f);
                Vector3 target=b.center+new Vector3(delta.x/s.x,delta.y/s.y,delta.z/s.z);
                if(mode==1) target=t.localPosition+axis*Vector3.Dot(target-t.localPosition,axis);
                t.localPosition=target;
                t.localRotation=Quaternion.LookRotation(axis*sign,Vector3.up);
                t.localScale=alongX?new Vector3(1/s.x,1/s.y,1/s.z):new Vector3(1/s.z,1/s.y,1/s.x);
                count++;
            }
            Undo.CollapseUndoOperations(group);
            if(count>0) { if(mode==0) AssetDatabase.SaveAssets(); Debug.Log("Detour: "+count+" duvar güncellendi."); }
            else EditorUtility.DisplayDialog("Detour","İşlem yapılmadı. Maze_H01 gibi bir duvar seç. Dekor zaten varsa Diger Yuze Tasi kullan.","Tamam");
        }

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


        static Material[] Materials(Shader shader,bool vent){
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

        static Mesh Build(string label,bool vent){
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
}
#endif
