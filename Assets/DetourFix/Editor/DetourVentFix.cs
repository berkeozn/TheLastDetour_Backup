#if UNITY_EDITOR
using UnityEngine;
using UnityEditor;
using System.Text;

namespace LastDetour.Fixes
{
    internal static class DetourVentFix
    {
        [MenuItem("Tools/Detour/Izgara Parlamasini Duzelt")]
        static void Run()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                EditorUtility.DisplayDialog("Detour", "Önce Play modundan çık.", "Tamam");
                return;
            }
            var report = new StringBuilder();
            foreach (string path in new[] {
                "Assets/DetourPlan/Generated/Vent.asset",
                "Assets/DetourDecor/Generated/DetourVent.asset",
                "Assets/DetourDecor/Generated/Vent.asset"
            })
            {
                Mesh mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
                if (!mesh) continue;
                if (!mesh.isReadable || mesh.subMeshCount != 3 || mesh.normals.Length != mesh.vertexCount)
                {
                    report.AppendLine(path + " uyumsuz, değiştirilmedi.");
                    continue;
                }
                Vector3[] p = mesh.vertices, n = mesh.normals;
                int[] tris = mesh.GetTriangles(1);
                int count = 0;
                // The narrow screw slots use separate vertices for each planar face.
                for (int i = 0; i < tris.Length; i += 3)
                {
                    int a = tris[i], b = tris[i+1], c = tris[i+2];
                    Vector3 cross = Vector3.Cross(p[b] - p[a], p[c] - p[a]);
                    float length = cross.magnitude;
                    if (!(length > 1e-12f)) continue;
                    Vector3 normal = cross / length;
                    for (int j = i; j < i+3; j++)
                    {
                        int v = tris[j];
                        if (n[v].sqrMagnitude > 0.000001f) continue;
                        n[v] = normal;
                        count++;
                    }
                }
                if (count > 0)
                {
                    Undo.RegisterCompleteObjectUndo(mesh, "Izgara normallerini düzelt");
                    mesh.normals = n;
                    EditorUtility.SetDirty(mesh);
                    AssetDatabase.SaveAssetIfDirty(mesh);
                }
                report.AppendLine(path + "\nDüzeltilen normal: " + count);
            }
            if (report.Length == 0)
                report.AppendLine("Vent.asset bulunamadı. Mesh Filter içindeki Vent'e tıklayıp dosya yolunu kontrol et.");
            Debug.Log(report.ToString());
            EditorUtility.DisplayDialog("Detour", report.ToString(), "Tamam");
        }
    }
}
#endif
