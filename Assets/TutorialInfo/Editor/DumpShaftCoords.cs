#if UNITY_EDITOR
using System.Text;
using UnityEditor;
using UnityEngine;

public static class DumpShaftCoords
{
    [MenuItem("Tools/Motor Twin/Log Shaft & Coupling Coords")]
    public static void LogCoords()
    {
        StringBuilder sb = new StringBuilder();
        string[] names = { "Rotor_spin", "Rotor_Assembly", "Shaft", "Coupling_Hub", "Fan", "Loaded_Indicator", "Cylinder", "Collar" };

        foreach (string n in names)
        {
            foreach (Transform t in Object.FindObjectsByType<Transform>(FindObjectsInactive.Include))
            {
                if (t.name != n) continue;
                sb.AppendLine($"[{GetHierarchyPath(t)}]");
                sb.AppendLine($"  localPos={t.localPosition} worldPos={t.position} rot={t.localEulerAngles} localScale={t.localScale} lossyScale={t.lossyScale}");

                Renderer[] rs = t.GetComponentsInChildren<Renderer>(true);
                if (rs.Length > 0)
                {
                    Bounds b = rs[0].bounds;
                    for (int i = 1; i < rs.Length; i++) b.Encapsulate(rs[i].bounds);
                    sb.AppendLine($"  boundsCenter={b.center} boundsSize={b.size} boundsMin={b.min} boundsMax={b.max}");
                }
            }
        }

        Debug.Log(sb.ToString());
    }

    static string GetHierarchyPath(Transform t)
    {
        string path = t.name;
        while (t.parent != null)
        {
            t = t.parent;
            path = t.name + "/" + path;
        }
        return path;
    }
}
#endif