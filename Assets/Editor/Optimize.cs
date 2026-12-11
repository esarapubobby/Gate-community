using System.Collections.Generic;
using System.Globalization;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// WebGL optimisation pass:
///  1. Consolidates the hundreds of duplicate sub-materials on the heavy building
///     meshes into a handful of identical ones and merges their submeshes.
///  2. Marks the static environment as batching-static.
///  3. Applies cheap render settings (shadows, MSAA, cascades, far plane).
/// </summary>
public static class Optimize
{
    const string MeshFolder = "Assets/Generated/Meshes";

    [MenuItem("Tools/Optimize")]
    public static void Run()
    {
        var scene = EditorSceneManager.OpenScene("Assets/Scenes/SampleScene.unity");

        // Collect heavy renderers + the model assets they come from.
        var heavy = new List<Renderer>();
        var modelPaths = new HashSet<string>();
        foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None))
        {
            if (r.sharedMaterials.Length <= 8) continue;
            heavy.Add(r);
            var mf = r.GetComponent<MeshFilter>();
            if (mf == null || mf.sharedMesh == null) continue;
            string p = AssetDatabase.GetAssetPath(mf.sharedMesh);
            if (!string.IsNullOrEmpty(p)) modelPaths.Add(p);
        }
        Debug.Log("Optimize: heavy renderers=" + heavy.Count + " models=" + string.Join(", ", modelPaths));

        // Make the source meshes readable (needed to rebuild them).
        bool reimported = false;
        foreach (var p in modelPaths)
        {
            var mi = AssetImporter.GetAtPath(p) as ModelImporter;
            if (mi != null && !mi.isReadable)
            {
                mi.isReadable = true;
                mi.SaveAndReimport();
                reimported = true;
            }
        }
        if (reimported)
        {
            AssetDatabase.Refresh();
            scene = EditorSceneManager.OpenScene("Assets/Scenes/SampleScene.unity");
        }

        if (!AssetDatabase.IsValidFolder("Assets/Generated"))
            AssetDatabase.CreateFolder("Assets", "Generated");
        if (!AssetDatabase.IsValidFolder(MeshFolder))
            AssetDatabase.CreateFolder("Assets/Generated", "Meshes");

        long beforeSlots = 0, afterSlots = 0;
        var done = new HashSet<Mesh>();

        foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None))
        {
            if (r.sharedMaterials.Length <= 8) continue;
            var mf = r.GetComponent<MeshFilter>();
            if (mf == null || mf.sharedMesh == null) continue;
            var mesh = mf.sharedMesh;
            if (done.Contains(mesh)) continue;

            beforeSlots += r.sharedMaterials.Length;
            var newMesh = MergeBySignature(mesh, r.sharedMaterials, out var newMats);
            if (newMesh == null) continue;

            string assetPath = MeshFolder + "/" + Sanitize(mesh.name) + "_opt.asset";
            if (AssetDatabase.LoadAssetAtPath<Mesh>(assetPath) != null)
                AssetDatabase.DeleteAsset(assetPath);
            AssetDatabase.CreateAsset(newMesh, assetPath);

            mf.sharedMesh = newMesh;
            r.sharedMaterials = newMats;
            done.Add(mesh);
            afterSlots += newMats.Length;
            Debug.Log("OPT " + GetPath(r.transform) + " : " + mesh.subMeshCount + " submeshes / " +
                      r.sharedMaterials.Length + " -> " + newMats.Length + " submeshes");
        }

        // Static batching for the whole static environment (keep the animated gate dynamic).
        int staticCount = 0;
        var gateRoot = GameObject.Find("environmnet/final fence gate ex");
        var envRoot = GameObject.Find("environmnet");
        if (envRoot != null)
        {
            foreach (var r in envRoot.GetComponentsInChildren<Renderer>(true))
            {
                if (gateRoot != null && r.transform.IsChildOf(gateRoot.transform)) continue;
                var flags = GameObjectUtility.GetStaticEditorFlags(r.gameObject);
                GameObjectUtility.SetStaticEditorFlags(r.gameObject, flags | StaticEditorFlags.BatchingStatic);
                r.gameObject.isStatic = true;
                staticCount++;
            }
        }
        Debug.Log("Optimize: static batching flagged on " + staticCount + " renderers");

        // Cheap render settings.
        var q = QualitySettings.GetQualityLevel();
        for (int i = 0; i < QualitySettings.names.Length; i++)
        {
            QualitySettings.SetQualityLevel(i, false);
            QualitySettings.shadowDistance = 28f;
            QualitySettings.shadows = ShadowQuality.HardOnly;
            QualitySettings.shadowCascades = 2;
            QualitySettings.antiAliasing = 2;
            QualitySettings.vSyncCount = 0;
        }
        QualitySettings.SetQualityLevel(q, false);

        foreach (var ua in AssetDatabase.FindAssets("t:UniversalRenderPipelineAsset"))
        {
            var rp = AssetDatabase.LoadAssetAtPath<Object>(AssetDatabase.GUIDToAssetPath(ua));
            if (rp == null) continue;
            var so = new SerializedObject(rp);
            SetIfExists(so, "m_ShadowDistance", 28f);
            SetIfExists(so, "m_ShadowCascadeCount", 2);
            SetIfExists(so, "m_MSAA", 2);
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(rp);
        }

        var cam = Camera.main;
        if (cam != null) { cam.farClipPlane = 150f; }

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();
        Debug.Log("Optimize complete. material slots " + beforeSlots + " -> " + afterSlots);
    }

    static void SetIfExists(SerializedObject so, string prop, float value)
    {
        var p = so.FindProperty(prop);
        if (p != null && p.propertyType == SerializedPropertyType.Float) p.floatValue = value;
        else if (p != null && p.propertyType == SerializedPropertyType.Integer) p.intValue = Mathf.RoundToInt(value);
    }

    // ------------------------------------------------------------------
    static Mesh MergeBySignature(Mesh src, Material[] srcMats, out Material[] outMats)
    {
        int subCount = src.subMeshCount;
        if (subCount < 2) { outMats = srcMats; return null; }

        var groups = new List<Group>();
        var sigToGroup = new Dictionary<string, int>();

        for (int s = 0; s < subCount; s++)
        {
            var mat = s < srcMats.Length ? srcMats[s] : null;
            string sig = Signature(mat);
            if (!sigToGroup.TryGetValue(sig, out int gi))
            {
                gi = groups.Count;
                sigToGroup[sig] = gi;
                groups.Add(new Group { mat = mat });
            }
            var g = groups[gi];
            g.submeshes.Add(s);
        }

        if (groups.Count == subCount) { outMats = srcMats; return null; }

        var verts = src.vertices;
        var normals = src.normals;
        var tangents = src.tangents;
        var uv = src.uv;
        var uv2 = src.uv2;
        var colors = src.colors;
        Vector3[] newVerts = new Vector3[verts.Length];
        Vector3[] newNormals = normals.Length == verts.Length ? new Vector3[verts.Length] : null;
        Vector4[] newTangents = tangents.Length == verts.Length ? new Vector4[verts.Length] : null;
        Vector2[] newUV = uv.Length == verts.Length ? new Vector2[verts.Length] : null;
        Vector2[] newUV2 = uv2.Length == verts.Length ? new Vector2[verts.Length] : null;
        Color[] newColors = colors.Length == verts.Length ? new Color[verts.Length] : null;

        var outTris = new List<int>[groups.Count];
        for (int i = 0; i < groups.Count; i++) outTris[i] = new List<int>();
        int next = 0;

        for (int gi = 0; gi < groups.Count; gi++)
        {
            var map = new Dictionary<int, int>();
            foreach (int s in groups[gi].submeshes)
            {
                var idx = src.GetIndices(s);
                for (int k = 0; k < idx.Length; k++)
                {
                    int oldIndex = idx[k];
                    if (!map.TryGetValue(oldIndex, out int ni))
                    {
                        ni = next++;
                        map[oldIndex] = ni;
                        newVerts[ni] = verts[oldIndex];
                        if (newNormals != null) newNormals[ni] = normals[oldIndex];
                        if (newTangents != null) newTangents[ni] = tangents[oldIndex];
                        if (newUV != null) newUV[ni] = uv[oldIndex];
                        if (newUV2 != null) newUV2[ni] = uv2[oldIndex];
                        if (newColors != null) newColors[ni] = colors[oldIndex];
                    }
                    outTris[gi].Add(ni);
                }
            }
        }

        var nm = new Mesh();
        nm.name = src.name + "_opt";
        nm.indexFormat = next > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16;
        nm.SetVertices(new List<Vector3>(newVerts).GetRange(0, next));
        if (newNormals != null) nm.SetNormals(new List<Vector3>(newNormals).GetRange(0, next));
        if (newTangents != null) nm.SetTangents(new List<Vector4>(newTangents).GetRange(0, next));
        if (newUV != null) nm.SetUVs(0, new List<Vector2>(newUV).GetRange(0, next));
        if (newUV2 != null) nm.SetUVs(1, new List<Vector2>(newUV2).GetRange(0, next));
        if (newColors != null) nm.SetColors(new List<Color>(newColors).GetRange(0, next));
        nm.subMeshCount = groups.Count;
        var mats = new Material[groups.Count];
        for (int gi = 0; gi < groups.Count; gi++)
        {
            nm.SetTriangles(outTris[gi], gi, false);
            mats[gi] = groups[gi].mat;
        }
        nm.RecalculateBounds();
        nm.UploadMeshData(false);
        outMats = mats;
        return nm;
    }

    class Group
    {
        public Material mat;
        public List<int> submeshes = new List<int>();
    }

    static string Signature(Material m)
    {
        if (m == null) return "null";
        var sh = m.shader;
        var sb = new StringBuilder(256);
        sb.Append(sh.name).Append('|').Append(m.renderQueue).Append('|');
        int n = sh.GetPropertyCount();
        for (int i = 0; i < n; i++)
        {
            string name = sh.GetPropertyName(i);
            var type = sh.GetPropertyType(i);
            switch (type)
            {
                case ShaderPropertyType.Texture:
                    var t = m.GetTexture(name);
                    sb.Append(name).Append('=').Append(t != null ? AssetDatabase.GetAssetPath(t) + t.GetInstanceID() : "-");
                    break;
                case ShaderPropertyType.Color:
                    sb.Append(name).Append('=').Append(m.GetColor(name).ToString("F3", CultureInfo.InvariantCulture));
                    break;
                case ShaderPropertyType.Vector:
                    sb.Append(name).Append('=').Append(m.GetVector(name).ToString("F3", CultureInfo.InvariantCulture));
                    break;
                case ShaderPropertyType.Float:
                case ShaderPropertyType.Range:
                    sb.Append(name).Append('=').Append(m.GetFloat(name).ToString("F4", CultureInfo.InvariantCulture));
                    break;
            }
            sb.Append(';');
        }
        return sb.ToString();
    }

    static string Sanitize(string s)
    {
        foreach (var c in new[] { '/', '\\', ':', '*', '?', '"', '<', '>', '|' })
            s = s.Replace(c, '_');
        return s;
    }

    static string GetPath(Transform t)
    {
        var s = t.name;
        while (t.parent != null) { s = t.parent.name + "/" + s; t = t.parent; }
        return s;
    }
}
