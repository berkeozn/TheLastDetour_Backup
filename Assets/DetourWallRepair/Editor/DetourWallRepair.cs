using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
using System.Collections.Generic;
using System.Linq;

namespace LastDetour.WallRepair {
internal static class DetourWallRepair {
    const string Title = "Detour | Duvar dokusu";
    const string Concrete = "56fa4270df628444ea8d43dbb382f0d1";
    const string Block = "c22777d6e868e4f2fb421913386b154e";
    const string Plain = "31321ba15b8f8eb4c954353edc038b1d";
    const string Folder = "Assets/DetourWallRepair/Generated";
    static readonly HashSet<string> Targets = new HashSet<string> {
        "Environment/CentralArea/Central_Block_01",
        "Environment/CentralArea/Central_Block_02",
        "Environment/CentralArea/Central_Block_03",
        "Environment/CentralArea/Central_Block_04",
        "Environment/CentralArea/Central_H01",
        "Environment/CentralArea/Central_H02",
        "Environment/CentralArea/Central_H03",
        "Environment/CentralArea/Central_H04",
        "Environment/CentralArea/Central_V01",
        "Environment/CentralArea/Central_V02",
        "Environment/CentralArea/Central_V04",
        "Environment/Maze/ChildWall_01",
        "Environment/Maze/ChildWall_02",
        "Environment/Maze/ChildWall_03",
        "Environment/Park/Parking_North_01",
        "Environment/Park/Parking_North_02",
        "Environment/Park/Parking_West_01",
        "Environment/Park/Parking_West_02",
        "Environment/Park/Security_Wall_01",
        "Environment/Park/Security_Wall_02",
        "Environment/Park/Security_Wall_03",
        "Environment/Restaurant/Restaurant_H01",
        "Environment/Restaurant/Restaurant_H02",
        "Environment/Restaurant/Restaurant_H03",
        "Environment/Restaurant/Restaurant_H04",
        "Environment/Restaurant/Restaurant_H05",
        "Environment/Restaurant/Restaurant_H06",
        "Environment/Restaurant/Restaurant_H07",
        "Environment/Restaurant/Restaurant_H08",
        "Environment/Restaurant/Restaurant_H09",
        "Environment/Restaurant/Restaurant_South",
        "Environment/Restaurant/Restaurant_V01",
        "Environment/Restaurant/Restaurant_V010",
        "Environment/Restaurant/Restaurant_V011",
        "Environment/Restaurant/Restaurant_V02",
        "Environment/Restaurant/Restaurant_V03",
        "Environment/Restaurant/Restaurant_V04",
        "Environment/Restaurant/Restaurant_V05",
        "Environment/Restaurant/Restaurant_V06",
        "Environment/Restaurant/Restaurant_V07",
        "Environment/Restaurant/Restaurant_V08",
        "Environment/Restaurant/Restaurant_V09",
        "Environment/Restaurant/Restaurant_West_01",
        "Environment/SafeRoom/SafeRoom_East_01",
        "Environment/SafeRoom/SafeRoom_North",
        "Environment/SafeRoom/SafeRoom_South",
        "Environment/Tunel/Tunnel_North",
        "Environment/Walls/Wall_East",
        "Environment/Walls/Wall_North",
        "Environment/Walls/Wall_South",
        "Environment/Walls/Wall_Westh",
        "_Puzzles/MazePuzzle/ChildRoomDoor/DoorUpperWall",
        "_Puzzles/ParkingPuzzle/ParkingGate/GateUpperWall",
    };

    static string Hierarchy(Transform t) {
        string path = t.name;
        while (t.parent != null) { t = t.parent; path = t.name + "/" + path; }
        return path;
    }

    static Material ForWall(MeshRenderer r, Material source) {
        if (r.transform.parent.name != "Walls" && !r.name.EndsWith("UpperWall")) return source;
        // Built-in cubes have UVs from 0 to 1, even on the 60-unit walls.
        Vector3 size = r.bounds.size;
        Vector2 scale = Vector2.Scale(source.GetTextureScale("_BaseMap"),
            new Vector2(Mathf.Max(size.x,size.z), size.y));
        if (!AssetDatabase.IsValidFolder(Folder))
            AssetDatabase.CreateFolder("Assets/DetourWallRepair", "Generated");
        string path = Folder + "/Concrete_" + Mathf.RoundToInt(scale.x*1000) +
            "_" + Mathf.RoundToInt(scale.y*1000) + ".mat";
        Material result = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (result) {
            if (result.HasProperty("_BaseMap") && result.GetTexture("_BaseMap")==source.GetTexture("_BaseMap"))
                return result;
            throw new System.InvalidOperationException("Başka materyal bulundu: " + path);
        }
        result = new Material(source);
        result.SetTextureScale("_BaseMap", scale);
        path=AssetDatabase.GenerateUniqueAssetPath(path);
        AssetDatabase.CreateAsset(result,path);
        if (!AssetDatabase.Contains(result)) throw new System.InvalidOperationException(path);
        return result;
    }

    [MenuItem("Tools/Detour/Duvar Dokularini Duzelt")]
    static void Run() {
        Scene scene = SceneManager.GetActiveScene();
        if (EditorApplication.isPlayingOrWillChangePlaymode || !scene.IsValid() ||
            scene.name != "SampleScene" || PrefabStageUtility.GetCurrentPrefabStage()!=null) {
            EditorUtility.DisplayDialog(Title,"Play modunu kapat, SampleScene sahnesini aç ve tekrar dene.","Tamam");
            return;
        }
        Material source = AssetDatabase.LoadAssetAtPath<Material>(AssetDatabase.GUIDToAssetPath(Concrete));
        if (!source) source=AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/Walls/M_ConcreteWall.mat");
        if (!source || !source.shader || !source.shader.isSupported || !source.HasProperty("_BaseMap") ||
            !source.GetTexture("_BaseMap")) {
            EditorUtility.DisplayDialog(Title,"M_ConcreteWall veya Base Map dokusu eksik. Hiçbir duvar değiştirilmedi.","Tamam");
            return;
        }
        var candidates = new List<MeshRenderer>();
        var groups = scene.GetRootGameObjects().SelectMany(root=>root.GetComponentsInChildren<MeshRenderer>(true))
            .GroupBy(r=>Hierarchy(r.transform));
        foreach (var g in groups) {
            if(!Targets.Contains(g.Key) || g.Count()!=1) continue;
            var r=g.First();
            var slots=r.sharedMaterials;
            if (slots.Length>1) continue;
            var m=r.sharedMaterial;
            if (m==source) continue;
            var expected = g.Key.StartsWith("Environment/Walls/") || g.Key.EndsWith("UpperWall") ? Plain : Block;
            if(m && AssetDatabase.AssetPathToGUID(AssetDatabase.GetAssetPath(m))!=expected) continue;
            candidates.Add(r);
        }
        if(candidates.Count==0) {
            EditorUtility.DisplayDialog(Title,"Eşleşen varsayılan veya boş duvar materyali kalmadı.","Tamam");return;
        }
        Debug.Log("Detour • Hedef duvarlar\n"+string.Join("\n",candidates.Select(r=>Hierarchy(r.transform))));
        if(!EditorUtility.DisplayDialog(Title, candidates.Count + " duvar parçasına beton uygulanacak. Liste Console'da. Dış duvarlar ve kapı üstleri için ölçekli materyal kopyaları oluşturulur. Sahne otomatik kaydedilmez.","Uygula","Vazgeç")) return;
        Undo.IncrementCurrentGroup();
        int group=Undo.GetCurrentGroup();
        Undo.SetCurrentGroupName(Title);
        try {
            foreach(var r in candidates) {
                var mat=ForWall(r,source);
                Undo.RecordObject(r,Title);
                r.sharedMaterial=mat;
                if(PrefabUtility.IsPartOfPrefabInstance(r)) PrefabUtility.RecordPrefabInstancePropertyModifications(r);
            }
            Undo.FlushUndoRecordObjects();
            Undo.CollapseUndoOperations(group);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorUtility.DisplayDialog(Title,candidates.Count+" parça güncellendi. Kontrol et ve Ctrl+S ile kaydet. Sahne değişikliğini Ctrl+Z ile geri alabilirsin.","Tamam");
        } catch(System.Exception ex) {
            Undo.FlushUndoRecordObjects();
            Undo.RevertAllDownToGroup(group);
            Debug.LogException(ex);
            EditorUtility.DisplayDialog(Title,"İşlem geri alındı. Console'u kontrol et.","Tamam");
        }
    }
}
}
