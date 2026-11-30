#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

public static class SetupLoadIndicator
{
    // Clear radial & axial dimensions so the ring spins coaxially without clipping the hub/shaft
    const float InnerRadius = 0.052f;
    const float OuterRadius = 0.068f;
    const float CollarAxialWidth = 0.022f;
    const int Segments = 40;

    // Fine X nudge along the coupling axis if needed (0 = centered between MotorHub and PumpHub)
    const float CouplingOffsetX = 0f;

    [MenuItem("Tools/Motor Twin/Apply X-Axis Load Collar")]
    public static void Apply()
    {
        RotorSpin rotorSpin = Object.FindAnyObjectByType<RotorSpin>();
        if (rotorSpin == null)
        {
            Debug.LogError("SetupLoadIndicator: RotorSpin not found in scene.");
            return;
        }

        // Remove duplicate Loaded_Indicator objects or leftover Cylinder children
        foreach (Transform t in Object.FindObjectsByType<Transform>(FindObjectsInactive.Include))
        {
            if (t == null) continue;
            if (t.name == "Cylinder" && t.parent != null && t.parent.name == "Loaded_Indicator")
                Undo.DestroyObjectImmediate(t.gameObject);
        }

        Transform primaryIndicator = null;
        foreach (Transform t in Object.FindObjectsByType<Transform>(FindObjectsInactive.Include))
        {
            if (t != null && t.name == "Loaded_Indicator")
            {
                if (primaryIndicator == null)
                    primaryIndicator = t;
                else
                    Undo.DestroyObjectImmediate(t.gameObject);
            }
        }

        GameObject indicatorGo;
        Transform indicatorTr;
        if (primaryIndicator == null)
        {
            indicatorGo = new GameObject("Loaded_Indicator");
            Undo.RegisterCreatedObjectUndo(indicatorGo, "Create Loaded_Indicator");
            indicatorGo.transform.SetParent(rotorSpin.transform, false);
            indicatorTr = indicatorGo.transform;
        }
        else
        {
            indicatorGo = primaryIndicator.gameObject;
            indicatorTr = primaryIndicator;
            if (indicatorTr.parent != rotorSpin.transform)
                Undo.SetTransformParent(indicatorTr, rotorSpin.transform, "Parent Loaded_Indicator to RotorSpin");
        }

        Transform motorHub = FindByName("Coupling_MotorHub");
        Transform pumpHub = FindByName("Coupling_PumpHub");
        Transform shaftTr = FindByName("Shaft");

        Vector3 targetWorldPos;
        if (motorHub != null && pumpHub != null)
            targetWorldPos = (motorHub.position + pumpHub.position) * 0.5f;
        else if (motorHub != null)
            targetWorldPos = motorHub.position;
        else if (shaftTr != null)
            targetWorldPos = GetBoundsCenter(shaftTr);
        else
            targetWorldPos = rotorSpin.transform.position;

        if (shaftTr != null)
        {
            Vector3 shaftCenter = GetBoundsCenter(shaftTr);
            targetWorldPos.y = shaftCenter.y;
            targetWorldPos.z = shaftCenter.z;
        }
        targetWorldPos.x += CouplingOffsetX;

        Undo.RecordObject(indicatorTr, "Align Loaded_Indicator Coaxially");
        indicatorTr.position = targetWorldPos;
        indicatorTr.rotation = Quaternion.identity;
        indicatorTr.localScale = Vector3.one;

        Transform collarTr = indicatorTr.Find("Collar");
        GameObject collarGo;
        if (collarTr == null)
        {
            collarGo = new GameObject("Collar");
            Undo.RegisterCreatedObjectUndo(collarGo, "Create Collar");
            collarGo.transform.SetParent(indicatorTr, false);
            collarTr = collarGo.transform;
        }
        else
        {
            collarGo = collarTr.gameObject;
        }

        Undo.RecordObject(collarTr, "Reset Collar Local Transform");
        collarTr.localPosition = Vector3.zero;
        collarTr.localRotation = Quaternion.identity;
        collarTr.localScale = Vector3.one;

        MeshFilter mf = collarGo.GetComponent<MeshFilter>() ?? collarGo.AddComponent<MeshFilter>();
        MeshRenderer mr = collarGo.GetComponent<MeshRenderer>() ?? collarGo.AddComponent<MeshRenderer>();
        mf.sharedMesh = BuildSlimCollar(InnerRadius, OuterRadius, CollarAxialWidth, Segments);

        Material cyanMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Mat_LoadCyan.mat");
        if (cyanMat == null)
        {
            string[] guids = AssetDatabase.FindAssets("Mat_LoadCyan t:Material");
            if (guids.Length > 0)
                cyanMat = AssetDatabase.LoadAssetAtPath<Material>(AssetDatabase.GUIDToAssetPath(guids[0]));
        }
        if (cyanMat != null)
        {
            Undo.RecordObject(mr, "Assign Mat_LoadCyan");
            mr.sharedMaterial = cyanMat;
        }

        Undo.RecordObject(rotorSpin, "Link Loaded_Indicator");
        rotorSpin.loadedIndicator = indicatorGo;

        EditorUtility.SetDirty(indicatorGo);
        EditorUtility.SetDirty(collarGo);
        EditorUtility.SetDirty(rotorSpin);
        Selection.activeGameObject = collarGo;
        SceneView.lastActiveSceneView?.FrameSelected();

        Debug.Log($"SetupLoadIndicator: Coaxial collar placed at {targetWorldPos}.");
    }

    static Mesh BuildSlimCollar(float rIn, float rOut, float widthX, int segs)
    {
        Mesh mesh = new Mesh { name = "CouplingLoadCollarMesh" };
        float x0 = -widthX * 0.5f;
        float x1 = widthX * 0.5f;
        Vector3[] verts = new Vector3[segs * 4];

        for (int i = 0; i < segs; i++)
        {
            float a = (i / (float)segs) * Mathf.PI * 2f;
            float c = Mathf.Cos(a);
            float s = Mathf.Sin(a);
            verts[i]            = new Vector3(x0, c * rOut, s * rOut);
            verts[segs + i]     = new Vector3(x1, c * rOut, s * rOut);
            verts[2 * segs + i] = new Vector3(x0, c * rIn,  s * rIn);
            verts[3 * segs + i] = new Vector3(x1, c * rIn,  s * rIn);
        }

        var tris = new System.Collections.Generic.List<int>();
        for (int i = 0; i < segs; i++)
        {
            int next = (i + 1) % segs;
            int of0 = i, of1 = next, ob0 = segs + i, ob1 = segs + next;
            int if0 = 2 * segs + i, if1 = 2 * segs + next, ib0 = 3 * segs + i, ib1 = 3 * segs + next;

            tris.Add(of0); tris.Add(ob0); tris.Add(ob1); tris.Add(of0); tris.Add(ob1); tris.Add(of1);
            tris.Add(if0); tris.Add(ib1); tris.Add(ib0); tris.Add(if0); tris.Add(if1); tris.Add(ib1);
            tris.Add(of0); tris.Add(if1); tris.Add(if0); tris.Add(of0); tris.Add(of1); tris.Add(if1);
            tris.Add(ob0); tris.Add(ib0); tris.Add(ib1); tris.Add(ob0); tris.Add(ib1); tris.Add(ob1);
        }

        mesh.vertices = verts;
        mesh.triangles = tris.ToArray();
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        return mesh;
    }

    static Transform FindByName(string name)
    {
        foreach (Transform t in Object.FindObjectsByType<Transform>(FindObjectsInactive.Include))
        {
            if (t.name == name) return t;
        }
        return null;
    }

    static Vector3 GetBoundsCenter(Transform t)
    {
        Renderer[] rs = t.GetComponentsInChildren<Renderer>(true);
        if (rs.Length == 0) return t.position;
        Bounds b = rs[0].bounds;
        for (int i = 1; i < rs.Length; i++) b.Encapsulate(rs[i].bounds);
        return b.center;
    }
}
#endif