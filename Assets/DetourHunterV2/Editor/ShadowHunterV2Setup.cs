#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;
using System.IO;
using System;
namespace LastDetour.HunterV2
{
    internal static class ShadowHunterV2Setup
    {
        const string Home="Assets/DetourHunterV2", Folder=Home+"/Generated", Root="DT_ShadowHunterV2";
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
            m.SetFloat("_Metallic",key=="Nickel"? .56f:.025f);
            m.SetFloat("_Smoothness",key=="Void"? .08f:key=="Hide"? .31f:.21f);
            if(key=="Void"){
                m.SetFloat("_SpecularHighlights",0);
                m.EnableKeyword("_SPECULARHIGHLIGHTS_OFF");
            }
            if(key=="Eye"){
                m.SetColor("_EmissionColor",c.linear*2.65f);
                m.EnableKeyword("_EMISSION");
                m.globalIlluminationFlags=MaterialGlobalIlluminationFlags.None;
            }
            m.SetFloat("_Cull",0f);
            if(key=="Hide"||key=="Twill"||key=="Scar"){
                string file=Home+"/"+key;
                var normal=(TextureImporter)AssetImporter.GetAtPath(file+"N.png");
                if(normal.textureType!=TextureImporterType.NormalMap){
                    normal.textureType=TextureImporterType.NormalMap;
                    normal.SaveAndReimport();
                }
                m.SetTexture("_BaseMap",AssetDatabase.LoadAssetAtPath<Texture2D>(file+"C.png"));
                m.SetTexture("_BumpMap",AssetDatabase.LoadAssetAtPath<Texture2D>(file+"N.png"));
                m.SetFloat("_BumpScale",.59f);
                m.EnableKeyword("_NORMALMAP");
                m.SetFloat("_SmoothnessTextureChannel",1f);
                m.SetFloat("_Smoothness",1f);
                m.EnableKeyword("_SMOOTHNESS_TEXTURE_ALBEDO_CHANNEL_A");
            }
            AssetDatabase.CreateAsset(m,path);return m;
        }
        static void Build(Transform root,MonoBehaviour ai,NavMeshAgent agent)
        {
            if(!AssetDatabase.IsValidFolder(Folder))AssetDatabase.CreateFolder(Home,"Generated");
            using(var r=new BinaryReader(File.OpenRead(Home+"/Editor/Hunter.bytes")))
            {
                int count=r.ReadInt32();
                if(count!=17)throw new InvalidDataException("Hunter.bytes sürümü farklı.");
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
                string path=Folder+"/ShadowHunterV2.asset";
                Mesh mesh=AssetDatabase.LoadAssetAtPath<Mesh>(path);
                bool make=!mesh;
                if(make){
                    mesh=new Mesh{name="ShadowHunterV2",vertices=pos,uv=uv,normals=normals,bindposes=bind,boneWeights=weights};
                    mesh.subMeshCount=nmat;
                }
                for(int i=0;i<nmat;i++){
                    materials[i]=Surface(r.ReadString(),r.ReadString());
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
                var clips=new ShadowHunterV2Motion.Motion[num];
                for(int i=0;i<num;i++){
                    var m=clips[i]=new ShadowHunterV2Motion.Motion();
                    m.title=r.ReadString();int frames=r.ReadInt32();m.length=r.ReadSingle();
                    m.hips=new Vector3[frames];m.rotations=new Quaternion[count*frames];
                    for(int j=0;j<frames;j++)m.hips[j]=Vec(r);
                    for(int j=0;j<m.rotations.Length;j++)
                        m.rotations[j]=new Quaternion(r.ReadSingle(),r.ReadSingle(),r.ReadSingle(),r.ReadSingle());
                }
                if(r.BaseStream.Position!=r.BaseStream.Length)throw new InvalidDataException("Veri uyuşmuyor.");
                var driver=root.gameObject.AddComponent<ShadowHunterV2Motion>();
                driver.bones=bones;driver.clips=clips;driver.agent=agent;driver.brain=ai;
                bones[0].localPosition=clips[0].hips[0];
                for(int j=0;j<count;j++)bones[j].localRotation=clips[0].rotations[j*clips[0].hips.Length];
            }
            AssetDatabase.SaveAssets();
        }
        static Transform Hunter()
        {
            var s=SceneManager.GetActiveScene();
            if(EditorApplication.isPlayingOrWillChangePlaymode||s.name!="SampleScene")
                throw new Exception("Play modundan çık ve SampleScene sahnesini aç.");
            Transform found=null;
            foreach(GameObject g in s.GetRootGameObjects())
                foreach(Transform t in g.GetComponentsInChildren<Transform>(true))
                    if(t.name=="Hunter" && t.GetComponent<NavMeshAgent>()){
                        if(found)throw new Exception("Birden fazla Hunter var.");found=t;
                    }
            if(!found||!found.Find("HunterModel")||!found.Find("HunterModel").GetComponent<MeshRenderer>())
                throw new Exception("Hunter/HunterModel bulunamadı.");
            return found;
        }
        static void Toggle(MeshRenderer m,bool value){
            Undo.RecordObject(m,"Hunter görünümü");m.enabled=value;
            PrefabUtility.RecordPrefabInstancePropertyModifications(m);
        }
        static void Msg(string t)=>EditorUtility.DisplayDialog("Detour",t,"Tamam");
        [MenuItem("Tools/Detour/Hunter V2/Kur")]
        static void Install()
        {
            Transform model=null;
            try{
                var hunter=Hunter();
                if(hunter.Find(Root)){Msg("Hunter V2 zaten kurulu.");return;}
                var old=hunter.Find("HunterModel").GetComponent<MeshRenderer>();
                var previous=hunter.Find("DT_ShadowHunter");
                if(!old.enabled && (!previous || !previous.gameObject.activeSelf))throw new Exception("Eski model zaten kapalı. Mevcut Hunter modelini kontrol et.");
                MonoBehaviour ai=null;
                foreach(var item in hunter.GetComponents<MonoBehaviour>())
                    if(item && item.GetType().Name=="HunterAI")ai=item;
                if(!ai)throw new Exception("HunterAI bulunamadı.");
                model=Create(Root,hunter);
                Build(model,ai,hunter.GetComponent<NavMeshAgent>());
                Undo.IncrementCurrentGroup();
                int group=Undo.GetCurrentGroup();
                Undo.RegisterCreatedObjectUndo(model.gameObject,"Hunter V2");
                if(old.enabled)Toggle(old,false);
                else {
                    model.GetComponent<ShadowHunterV2Motion>().previousModel=previous.gameObject;
                    Undo.RecordObject(previous.gameObject,"Hunter V1");
                    previous.gameObject.SetActive(false);
                    PrefabUtility.RecordPrefabInstancePropertyModifications(previous.gameObject);
                }
                Undo.CollapseUndoOperations(group);
                Selection.activeGameObject=model.gameObject;
                Msg("Hunter V2 hazır. Ctrl+S ile kaydet. Play modunda hareket ve saldırıyı kontrol et.");
            }catch(Exception ex){
                if(model)UnityEngine.Object.DestroyImmediate(model.gameObject);
                Debug.LogException(ex);Msg(ex.Message);
            }
        }
        [MenuItem("Tools/Detour/Hunter V2/Eski modele don")]
        static void Remove()
        {
            try{
                var hunter=Hunter();var model=hunter.Find(Root);
                if(!model||!model.GetComponent<ShadowHunterV2Motion>()){Msg("Kurulu Hunter V2 bulunamadı.");return;}
                Undo.IncrementCurrentGroup();int group=Undo.GetCurrentGroup();
                var previous=model.GetComponent<ShadowHunterV2Motion>().previousModel;
                if(previous){
                    Undo.RecordObject(previous,"Hunter V1");
                    previous.SetActive(true);
                    PrefabUtility.RecordPrefabInstancePropertyModifications(previous);
                }else Toggle(hunter.Find("HunterModel").GetComponent<MeshRenderer>(),true);
                Undo.DestroyObjectImmediate(model.gameObject);Undo.CollapseUndoOperations(group);
                Msg("Eski Hunter modeli geri getirildi.");
            }catch(Exception e){Msg(e.Message);}
        }
    }
}
#endif
