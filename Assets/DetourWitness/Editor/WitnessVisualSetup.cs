#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;
using System.IO;
using System;
namespace LastDetour.Witnesses
{
    internal static class WitnessVisualSetup
    {
        const string Home="Assets/DetourWitness", Folder=Home+"/Generated", Root="DT_WitnessVisual";
        static Vector3 Vec(BinaryReader r)=>new Vector3(r.ReadSingle(),r.ReadSingle(),r.ReadSingle());
        static Transform Create(string name,Transform parent)
        {
            var t=new GameObject(name).transform;
            t.SetParent(parent,false);
            return t;
        }
        static Material Surface(string key,string hex)
        {
            string path=Folder+"/"+key+".mat";
            var m=AssetDatabase.LoadAssetAtPath<Material>(path);
            if(m)return m;
            var lit=Shader.Find("Universal Render Pipeline/Lit");
            if(!lit)throw new Exception("URP Lit shader bulunamadı.");
            m=new Material(lit);
            if(!ColorUtility.TryParseHtmlString("#"+hex,out var c))throw new InvalidDataException(key);
            m.SetColor("_BaseColor",c);
            m.SetFloat("_Metallic",key.EndsWith("Nickel")? .56f:.025f);
            m.SetFloat("_Smoothness",key=="Void"? .08f:key.EndsWith("Hide")? .31f:.21f);
            m.SetFloat("_Cull",0);
            AssetDatabase.CreateAsset(m,path);return m;
        }
        static void Build(Transform root,string role,NavMeshAgent agent,Renderer[] hidden)
        {
            if(!AssetDatabase.IsValidFolder(Folder))AssetDatabase.CreateFolder(Home,"Generated");
            using(var r=new BinaryReader(File.OpenRead(Home+"/Editor/"+role+".bytes")))
            {
                int count=r.ReadInt32();
                if(count!=17)throw new InvalidDataException("Tanık verisi sürümü farklı.");
                Transform[] bones=new Transform[count];Matrix4x4[] bind=new Matrix4x4[count];
                for(int i=0;i<count;i++)
                {
                    var n=r.ReadString();int parent=r.ReadInt32();
                    bones[i]=Create(n,parent<0?root:bones[parent]);bones[i].localPosition=Vec(r);
                    bind[i]=bones[i].worldToLocalMatrix*root.localToWorldMatrix;
                }
                int v=r.ReadInt32();
                var pos=new Vector3[v];var normals=new Vector3[v];var weights=new BoneWeight[v];var uv=new Vector2[v];
                for(int i=0;i<v;i++)pos[i]=Vec(r);
                for(int i=0;i<v;i++)normals[i]=Vec(r);
                for(int i=0;i<v;i++)uv[i]=new Vector2(r.ReadSingle(),r.ReadSingle());
                for(int i=0;i<v;i++)
                    weights[i]=new BoneWeight{boneIndex0=r.ReadInt32(),boneIndex1=r.ReadInt32(),
                        weight0=r.ReadSingle(),weight1=r.ReadSingle()};
                int nmat=r.ReadInt32();
                Material[] materials=new Material[nmat];
                string path=Folder+"/"+role+".asset";
                Mesh mesh=AssetDatabase.LoadAssetAtPath<Mesh>(path);
                bool make=!mesh;
                if(make){
                    mesh=new Mesh{name="WitnessVisual",vertices=pos,uv=uv,normals=normals,bindposes=bind,boneWeights=weights};
                    mesh.subMeshCount=nmat;
                }
                for(int i=0;i<nmat;i++){
                    materials[i]=Surface(role+"_"+r.ReadString(),r.ReadString());
                    int size=r.ReadInt32();int[] idx=new int[size];
                    for(int j=0;j<size;j++)idx[j]=r.ReadInt32();
                    if(make)mesh.SetTriangles(idx,i,false);
                }
                if(make){mesh.RecalculateBounds();mesh.RecalculateTangents();AssetDatabase.CreateAsset(mesh,path);}
                var skin=root.gameObject.AddComponent<SkinnedMeshRenderer>();
                skin.bones=bones;skin.rootBone=bones[0];skin.sharedMesh=mesh;
                skin.sharedMaterials=materials;skin.quality=SkinQuality.Bone2;
                skin.localBounds=new Bounds(new Vector3(0,0,.23f),new Vector3(3,3.5f,3.4f));
                int num=r.ReadInt32();
                if(num!=4)throw new InvalidDataException("Eksik hareket.");
                var clips=new WitnessVisualMotion.Motion[num];
                for(int i=0;i<num;i++){
                    var m=clips[i]=new WitnessVisualMotion.Motion();
                    m.title=r.ReadString();int frames=r.ReadInt32();m.length=r.ReadSingle();
                    m.hips=new Vector3[frames];m.rotations=new Quaternion[count*frames];
                    for(int j=0;j<frames;j++)m.hips[j]=Vec(r);
                    for(int j=0;j<m.rotations.Length;j++)
                        m.rotations[j]=new Quaternion(r.ReadSingle(),r.ReadSingle(),r.ReadSingle(),r.ReadSingle());
                }
                if(r.BaseStream.Position!=r.BaseStream.Length)throw new InvalidDataException("Veri uyuşmuyor.");
                var driver=root.gameObject.AddComponent<WitnessVisualMotion>();
                driver.bones=bones;driver.clips=clips;driver.agent=agent;driver.hidden=hidden;
                bones[0].localPosition=clips[0].hips[0];
                for(int j=0;j<count;j++)bones[j].localRotation=clips[0].rotations[j*clips[0].hips.Length];
            }
            AssetDatabase.SaveAssets();
        }
        static void Toggle(Renderer r,bool state){
            if(!r)return;
            Undo.RecordObject(r,"Tanık görünümü");r.enabled=state;
            PrefabUtility.RecordPrefabInstancePropertyModifications(r);
        }
        static void Add(NavMeshAgent a,string role){
            if(a.transform.Find(Root))return;
            var list=new System.Collections.Generic.List<Renderer>();
            foreach(var r in a.GetComponentsInChildren<Renderer>(true)){
                if(!r.enabled||(!(r is MeshRenderer)&&!(r is SkinnedMeshRenderer)))continue;
                if(r.GetComponentInParent<Canvas>()||r.GetComponent<TextMesh>()||r.GetComponentInParent<NavMeshAgent>(true)!=a)continue;
                var n=r.name.ToLowerInvariant();
                if(n.Contains("eye")||n.Contains("icon")||n.Contains("alert")||n.Contains("text")||n.Contains("indicator"))continue;
                if(r.transform==a.transform||n.Contains("model")||n.Contains("body")||n.Contains("capsule")||n.Contains("head")||r is SkinnedMeshRenderer||r.bounds.size.y>.65f)list.Add(r);
            }
            var root=Create(Root,a.transform);
            try{
                var scale=a.transform.lossyScale;
                if(scale.x<=0||scale.y<=0||scale.z<=0)throw new Exception("Tanık ölçeğini kontrol et.");
                float h=role=="Guard"? .93f:.9f;
                root.localScale=new Vector3(h/scale.x,h/scale.y,h/scale.z);
                var cap=a.GetComponent<CapsuleCollider>();
                if(cap&&cap.direction==1&&!cap.isTrigger&&Mathf.Abs(cap.center.y-cap.height*.5f)<.15f)
                    root.localPosition=Vector3.up*(cap.center.y-cap.height*.5f);
                Build(root,role,a,list.ToArray());
            }catch{UnityEngine.Object.DestroyImmediate(root.gameObject);throw;}
            Undo.RegisterCreatedObjectUndo(root.gameObject,"Tanık ekle");
            foreach(var r in list)Toggle(r,false);
        }
        static void Msg(string s)=>EditorUtility.DisplayDialog("Detour",s,"Tamam");
        [MenuItem("Tools/Detour/Witness/Kur")]
        static void Install()=>Run(false);
        [MenuItem("Tools/Detour/Witness/Eski modele don")]
        static void Remove()=>Run(true);
        static void Run(bool remove){
            var scene=SceneManager.GetActiveScene();
            if(EditorApplication.isPlayingOrWillChangePlaymode||scene.name!="SampleScene"){Msg("Play modundan çık ve SampleScene aç.");return;}
            Undo.IncrementCurrentGroup();int group=Undo.GetCurrentGroup();
            try{
                NavMeshAgent guard=null,civil=null;
                int count=0;
                foreach(var obj in scene.GetRootGameObjects()){
                    if(remove){
                        foreach(var v in obj.GetComponentsInChildren<WitnessVisualMotion>(true)){
                            if(v.name!=Root)continue;
                            if(v.hidden!=null)foreach(var r in v.hidden)Toggle(r,true);
                            Undo.DestroyObjectImmediate(v.gameObject);count++;
                        }
                        continue;
                    }
                    foreach(var a in obj.GetComponentsInChildren<NavMeshAgent>(true)){
                        string n=a.name.ToLowerInvariant();
                        bool witness=n.Contains("witness")||n.Contains("tanik");
                        foreach(var b in a.GetComponents<MonoBehaviour>())
                            if(b&&b.GetType().Name=="WitnessAI")witness=true;
                        if(!witness)continue;
                        if(n.Contains("park")||n.Contains("otopark")||n.Contains("guard")){
                            if(guard)throw new Exception("Birden fazla otopark tanığı bulundu.");
                            guard=a;
                        }else if(n.Contains("rest")||n.Contains("dining")){
                            if(civil)throw new Exception("Birden fazla restoran tanığı bulundu.");
                            civil=a;
                        }
                    }
                }
                if(!remove){
                    if(!guard||!civil)throw new Exception("NavMeshAgent bulunan Witness_Restaurant ve Witness_Parking aranıyor. Tanık isimlerini kontrol et.");
                    Add(civil,"Civil");Add(guard,"Guard");
                }
                Undo.CollapseUndoOperations(group);
                Msg(remove?count+" görünüm kaldırıldı. Ctrl+S ile kaydet.":"İki tanık hazır. Ctrl+S ile kaydet.");
            }catch(Exception e){Undo.RevertAllDownToGroup(group);Msg(e.Message);}
        }
    }
}
#endif
