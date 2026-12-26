#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;
using System.Collections.Generic;
using System.Globalization;

namespace LastDetour.Tools
{
    public static class DetourRustPipes
    {
        const string Folder = "Assets/DetourPipes/Generated";
        const string Label = "RustPipes";
        const string Menu = "Tools/Detour/Pasli Borular/";
        [MenuItem(Menu + "Ekle")]
        static void Add() { Apply(0); }
        [MenuItem(Menu + "Diger Yuze Tasi")]
        static void Flip() { Apply(1); }
        [MenuItem(Menu + "Kaldir")]
        static void Remove() { Apply(2); }

        static void Apply(int mode)
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) {
                EditorUtility.DisplayDialog("Detour", "Önce Play modundan çık.", "Tamam"); return;
            }
            int count=0;
            var seen=new HashSet<Transform>();
            Undo.IncrementCurrentGroup();
            int group=Undo.GetCurrentGroup();
            foreach(var selected in Selection.transforms) {
                Transform wall=selected.name==Label ? selected.parent : selected;
                if (!wall || !wall.gameObject.scene.IsValid() || !seen.Add(wall)) continue;
                Transform old=wall.Find(Label);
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
                if(length<1.8f || thick>1.1f || size.y<3.1f || Vector3.Dot(wall.up,Vector3.up)<0.99f) continue;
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
                    if(!AssetDatabase.IsValidFolder("Assets/DetourPipes"))
                        AssetDatabase.CreateFolder("Assets","DetourPipes");
                    if(!AssetDatabase.IsValidFolder(Folder))
                        AssetDatabase.CreateFolder("Assets/DetourPipes","Generated");
                    Material[] mats={
                        Mat(shader,"Oxide",Color.white,.36f,.31f,true),
                        Mat(shader,"Clamps",new Color(.28f,.29f,.28f),.58f,.4f,false),
                        Mat(shader,"Valve",new Color(.57f,.105f,.056f),.32f,.37f,false)
                    };
                    Mesh mesh=Build(Mathf.Floor(length*100)*.01f);
                    var obj=new GameObject(Label,typeof(MeshFilter),typeof(MeshRenderer));
                    t=obj.transform;
                    t.SetParent(wall,false);
                    obj.GetComponent<MeshFilter>().sharedMesh=mesh;
                    obj.GetComponent<MeshRenderer>().sharedMaterials=mats;
                    Undo.RegisterCreatedObjectUndo(obj,"Boru ekle");
                } else Undo.RecordObject(t,"Boru yönü");
                float height=Mathf.Min(2.9f,size.y-.51f);
                Vector3 delta=axis*sign*(thick*.5f+.012f)+Vector3.up*(height-size.y*.5f);
                t.localPosition=b.center+new Vector3(delta.x/s.x,delta.y/s.y,delta.z/s.z);
                t.localRotation=Quaternion.LookRotation(axis*sign,Vector3.up);
                t.localScale=alongX?new Vector3(1/s.x,1/s.y,1/s.z):new Vector3(1/s.z,1/s.y,1/s.x);
                count++;
            }
            Undo.CollapseUndoOperations(group);
            if(count>0) { AssetDatabase.SaveAssets(); Debug.Log("Detour: "+count+" duvar güncellendi."); }
            else EditorUtility.DisplayDialog("Detour","İşlem yapılmadı. Maze_H01 gibi tek bir duvar seç. Boru zaten varsa Diger Yuze Tasi kullan.","Tamam");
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

        static Mesh Build(float length)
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
}
#endif
