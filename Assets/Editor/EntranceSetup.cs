using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// One-off editor setup for the Greenwood Residence entrance experience.
/// Safe to re-run: it removes the objects it created previously and rebuilds them.
/// </summary>
public static class EntranceSetup
{
    const string MatFolder = "Assets/Generated/Materials";

    [MenuItem("Tools/EntranceSetup")]
    public static void Run()
    {
        var scene = EditorSceneManager.OpenScene("Assets/Scenes/SampleScene.unity");

        var player = GameObject.Find("Player");
        if (player == null) { Debug.LogError("Player not found"); return; }

        // ---------------------------------------------------------------
        // 0. Remove objects created by previous runs
        // ---------------------------------------------------------------
        string[] old = { "GateTrigger", "WelcomeUI", "DiscoveryUI", "ExploreSpots",
                         "ApproachRoad", "Sidewalk", "BoundaryWallL", "BoundaryWallR",
                         "ApproachPlant", "Entrance", "EntranceSign" };
        foreach (var n in old)
        {
            var go = GameObject.Find(n);
            if (go != null) Object.DestroyImmediate(go);
        }

        // ---------------------------------------------------------------
        // 1. Player: normal human scale, spawn outside the gate, facing in
        // ---------------------------------------------------------------
        player.transform.position = new Vector3(12.4f, 1.15f, -22.6f);
        player.transform.rotation = Quaternion.identity;
        player.transform.localScale = Vector3.one;

        var cc = player.GetComponent<CharacterController>();
        if (cc != null)
        {
            cc.height = 1.8f;
            cc.radius = 0.32f;
            cc.center = Vector3.zero;
            cc.slopeLimit = 50f;
            cc.stepOffset = 0.35f;
            cc.skinWidth = 0.05f;
        }

        var cam = player.GetComponentInChildren<Camera>();
        if (cam != null)
        {
            cam.transform.localPosition = new Vector3(0f, 0.72f, 0f);
            cam.transform.localRotation = Quaternion.identity;
            cam.nearClipPlane = 0.1f;
            cam.farClipPlane = 150f;
        }

        var fpc = player.GetComponent<FirstPersonController>();
        if (fpc != null)
        {
            fpc.moveSpeed = 4.2f;
            fpc.runSpeed = 8f;
            fpc.jumpHeight = 1.1f;
            fpc.gravity = -22f;
            fpc.mouseSensitivity = 0.15f;
            fpc.maxLookAngle = 80f;
            if (cam != null) fpc.playerCamera = cam.transform;
        }

        // ---------------------------------------------------------------
        // 2. Materials
        // ---------------------------------------------------------------
        Material roadMat = RendererMat("environmnet/Road_1.001/Road_1_Modular_Road_0.001");
        Material concrete = MatAsset("M_Concrete", new Color(0.55f, 0.55f, 0.53f), 0.12f);
        Material wallBeige = MatAsset("M_EntranceWall", new Color(0.66f, 0.55f, 0.42f), 0.2f);

        // ---------------------------------------------------------------
        // 3. Approach: road, sidewalks, boundary walls, lamps, sign
        // ---------------------------------------------------------------
        var entrance = new GameObject("Entrance");
        CreateBox("ApproachRoad", entrance.transform,
            new Vector3(12.4f, 0f, -24.3f), new Vector3(7.6f, 0.1f, 16f), roadMat);
        CreateBox("SidewalkL", entrance.transform,
            new Vector3(8.9f, 0.09f, -24.3f), new Vector3(1.0f, 0.18f, 16f), concrete);
        CreateBox("SidewalkR", entrance.transform,
            new Vector3(15.9f, 0.09f, -24.3f), new Vector3(1.0f, 0.18f, 16f), concrete);
        CreateBox("BoundaryWallL", entrance.transform,
            new Vector3(8.3f, 1.3f, -24.4f), new Vector3(0.5f, 2.6f, 16.4f), wallBeige);
        CreateBox("BoundaryWallR", entrance.transform,
            new Vector3(16.5f, 1.3f, -24.4f), new Vector3(0.5f, 2.6f, 16.4f), wallBeige);
        CreateBox("ApproachEndWall", entrance.transform,
            new Vector3(12.4f, 1.3f, -32.4f), new Vector3(9f, 2.6f, 0.5f), wallBeige);

        // warm entrance lamps (no shadows; cheap in URP)
        CreateLamp(entrance.transform, new Vector3(9.6f, 0f, -17.4f));
        CreateLamp(entrance.transform, new Vector3(15.2f, 0f, -17.4f));
        CreateLamp(entrance.transform, new Vector3(9.6f, 0f, -28.5f));
        CreateLamp(entrance.transform, new Vector3(15.2f, 0f, -28.5f));

        AddHedges(entrance.transform);
        CreateSign(entrance.transform);

        // ---------------------------------------------------------------
        // 4. Gate trigger + animator wiring
        // ---------------------------------------------------------------
        var gtGO = new GameObject("GateTrigger");
        var col = gtGO.AddComponent<BoxCollider>();
        col.isTrigger = true;
        col.size = new Vector3(8f, 3f, 3f);
        col.center = Vector3.zero;
        gtGO.transform.position = new Vector3(12.4f, 1.2f, -19.2f);

        var gt = gtGO.AddComponent<GateTrigger>();
        gt.player = player.transform;
        gt.triggerRadius = 3.4f;
        gt.openDuration = 1f;

        var gateRoot = GameObject.Find("environmnet/final fence gate ex");
        if (gateRoot != null)
        {
            var anim = gateRoot.GetComponentInChildren<Animator>();
            if (anim != null)
            {
                gt.gateAnimator = anim;
                Debug.Log("Gate animator wired: " + GetPath(anim.transform));
            }
            else Debug.LogWarning("No Animator under the gate.");
        }

        // ---------------------------------------------------------------
        // 5. UI
        // ---------------------------------------------------------------
        BuildWelcomeUI();
        BuildDiscovery();

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();
        Debug.Log("EntranceSetup complete.");
    }

    // -------------------------------------------------------------------
    static void BuildWelcomeUI()
    {
        var font = GetUIFont();

        var root = new GameObject("WelcomeUI");
        var canvas = root.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 20;
        var scaler = root.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 0.5f;

        var panelGO = new GameObject("Panel", typeof(RectTransform));
        panelGO.transform.SetParent(root.transform, false);
        var cg = panelGO.AddComponent<CanvasGroup>();
        cg.alpha = 0f;
        cg.interactable = false;
        cg.blocksRaycasts = false;
        var prt = panelGO.GetComponent<RectTransform>();
        prt.anchorMin = Vector2.zero;
        prt.anchorMax = Vector2.one;
        prt.sizeDelta = Vector2.zero;
        prt.anchoredPosition = Vector2.zero;

        // Soft dark band behind the words for legibility
        var band = new GameObject("Band");
        band.transform.SetParent(panelGO.transform, false);
        var bandImg = band.AddComponent<Image>();
        bandImg.color = new Color(0.02f, 0.04f, 0.03f, 0.74f);
        bandImg.raycastTarget = false;
        var brt = band.GetComponent<RectTransform>();
        brt.anchorMin = new Vector2(0.5f, 0.5f);
        brt.anchorMax = new Vector2(0.5f, 0.5f);
        brt.sizeDelta = new Vector2(1520f, 380f);
        brt.anchoredPosition = new Vector2(0f, 10f);

        var gold = new Color(0.86f, 0.72f, 0.42f, 1f);
        var ivory = new Color(0.97f, 0.95f, 0.89f, 1f);

        CreateDivider(panelGO.transform, new Vector2(0f, 132f), gold);
        CreateText(panelGO.transform, "Title", "WELCOME TO GREENWOOD RESIDENCE", 54, ivory, font,
            new Vector2(0.5f, 0.5f), new Vector2(1480f, 90f), new Vector2(0f, 30f));
        CreateText(panelGO.transform, "Subtitle", "A  Place  to  Call  Home", 32, gold, font,
            new Vector2(0.5f, 0.5f), new Vector2(1000f, 60f), new Vector2(0f, -62f));
        CreateDivider(panelGO.transform, new Vector2(0f, -118f), gold);

        var wui = panelGO.AddComponent<WelcomeUI>();
        wui.panel = cg;
    }

    static void BuildDiscovery()
    {
        var font = GetUIFont();

        var root = new GameObject("DiscoveryUI");
        var canvas = root.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 21;
        var scaler = root.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 0.5f;

        var toast = new GameObject("Toast");
        toast.transform.SetParent(root.transform, false);
        var bg = toast.AddComponent<Image>();
        bg.color = new Color(0.02f, 0.04f, 0.03f, 0.72f);
        bg.raycastTarget = false;
        var cg = toast.AddComponent<CanvasGroup>();
        cg.alpha = 0f;
        cg.interactable = false;
        cg.blocksRaycasts = false;
        var trt = toast.GetComponent<RectTransform>();
        trt.anchorMin = new Vector2(0.5f, 0f);
        trt.anchorMax = new Vector2(0.5f, 0f);
        trt.pivot = new Vector2(0.5f, 0f);
        trt.sizeDelta = new Vector2(780f, 84f);
        trt.anchoredPosition = new Vector2(0f, 64f);

        var label = CreateText(toast.transform, "Label", "", 28, new Color(0.95f, 0.9f, 0.78f, 1f), font,
            new Vector2(0.5f, 0.5f), new Vector2(740f, 56f), Vector2.zero);

        var dui = root.AddComponent<DiscoveryUI>();
        dui.group = cg;
        dui.label = label;

        // Spots along the main boulevard
        var spots = new GameObject("ExploreSpots");
        AddSpot(spots.transform, "Grand Boulevard", new Vector3(12.4f, 1f, -12.0f));
        AddSpot(spots.transform, "Residents' Garden", new Vector3(12.4f, 1f, -7.0f));
        AddSpot(spots.transform, "Community Square", new Vector3(12.4f, 1f, -2.5f));
    }

    static void AddSpot(Transform parent, string title, Vector3 pos)
    {
        var go = new GameObject("Spot_" + title.Replace(" ", ""));
        go.transform.SetParent(parent, false);
        go.transform.position = pos;

        var sc = go.AddComponent<SphereCollider>();
        sc.isTrigger = true;
        sc.radius = 4f;
        sc.center = new Vector3(0f, 0.8f, 0f);

        var spot = go.AddComponent<ExploreSpot>();
        spot.title = title;

        // Glowing ring on the pavement (cheaper and classier than a floating ball)
        var marker = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        marker.name = "Marker";
        marker.transform.SetParent(go.transform, false);
        marker.transform.localPosition = new Vector3(0f, 0.25f - pos.y, 0f);
        marker.transform.localScale = new Vector3(1.1f, 0.02f, 1.1f);
        Object.DestroyImmediate(marker.GetComponent<Collider>());

        var mat = MatAsset("M_DiscoveryRing", new Color(1f, 0.8f, 0.4f), 0.5f);
        mat.EnableKeyword("_EMISSION");
        mat.SetColor("_EmissionColor", new Color(1.1f, 0.8f, 0.3f));
        marker.GetComponent<Renderer>().sharedMaterial = mat;
        spot.marker = marker.transform;
        spot.bobAmplitude = 0f;
    }

    static void AddHedges(Transform parent)
    {
        Material hedge = MatAsset("M_Hedge", new Color(0.10f, 0.23f, 0.09f), 0.08f);
        for (int i = 0; i < 3; i++)
        {
            float z = -22.5f - i * 3.2f;
            CreateBox("HedgeL" + i, parent, new Vector3(8.95f, 0.4f, z),
                new Vector3(0.85f, 0.7f, 2.4f), hedge);
            CreateBox("HedgeR" + i, parent, new Vector3(15.85f, 0.4f, z),
                new Vector3(0.85f, 0.7f, 2.4f), hedge);
        }
    }

    static void CreateSign(Transform parent)
    {
        float topY = 4.0f;
        var gate = GameObject.Find("environmnet/final fence gate ex");
        if (gate != null)
        {
            var r = gate.GetComponentInChildren<Renderer>();
            if (r != null) topY = Mathf.Clamp(r.bounds.max.y, 2.8f, 4.0f);
        }

        var sign = new GameObject("EntranceSign");
        sign.transform.SetParent(parent, false);

        Material postMat = MatAsset("M_SignPost", new Color(0.28f, 0.3f, 0.3f), 0.45f);
        CreateBox("SignPostL", sign.transform, new Vector3(10.2f, topY + 0.25f, -16.1f), new Vector3(0.16f, 1.1f, 0.16f), postMat);
        CreateBox("SignPostR", sign.transform, new Vector3(14.5f, topY + 0.25f, -16.1f), new Vector3(0.16f, 1.1f, 0.16f), postMat);

        var board = CreateBox("SignBoard", sign.transform,
            new Vector3(12.35f, topY + 0.8f, -16.1f), new Vector3(5.2f, 0.95f, 0.12f), postMat);
        var br = board.GetComponent<Renderer>();
        if (br != null) br.sharedMaterial = MatAsset("M_SignBoard", new Color(0.07f, 0.17f, 0.11f), 0.35f);

        var text = new GameObject("SignText");
        text.transform.SetParent(sign.transform, false);
        text.transform.position = new Vector3(12.35f, topY + 0.81f, -16.22f);
        text.transform.rotation = Quaternion.identity; // faces -Z (towards approaching player)

        var font = GetUIFont();
        var tm = text.AddComponent<TextMesh>();
        tm.font = font;
        tm.text = "GREENWOOD  RESIDENCE";
        tm.fontSize = 90;
        tm.characterSize = 0.042f;
        tm.anchor = TextAnchor.MiddleCenter;
        tm.alignment = TextAlignment.Center;
        tm.color = new Color(0.93f, 0.82f, 0.55f);

        var mr = text.GetComponent<MeshRenderer>();
        if (mr != null)
        {
            mr.sharedMaterial = font.material;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }
    }

    static void CreateLamp(Transform parent, Vector3 groundPos)
    {
        var lightGO = new GameObject("EntranceLamp");
        lightGO.transform.SetParent(parent, false);
        lightGO.transform.position = groundPos + new Vector3(0f, 2.75f, 0f);
        var l = lightGO.AddComponent<Light>();
        l.type = LightType.Point;
        l.color = new Color(1f, 0.85f, 0.65f);
        l.intensity = 2.2f;
        l.range = 9f;
        l.shadows = LightShadows.None;
        l.renderMode = LightRenderMode.ForceVertex;

        // slim post
        var post = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        post.name = "LampPost";
        post.transform.SetParent(parent, false);
        post.transform.position = groundPos + new Vector3(0f, 1.3f, 0f);
        post.transform.localScale = new Vector3(0.09f, 1.3f, 0.09f);
        post.GetComponent<Renderer>().sharedMaterial = MatAsset("M_LampPost", new Color(0.16f, 0.17f, 0.18f), 0.5f);

        var bulb = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        bulb.name = "Bulb";
        bulb.transform.SetParent(lightGO.transform, false);
        bulb.transform.localPosition = Vector3.zero;
        bulb.transform.localScale = Vector3.one * 0.22f;
        Object.DestroyImmediate(bulb.GetComponent<Collider>());

        var m = MatAsset("M_LampGlow", new Color(1f, 0.88f, 0.66f), 0.5f);
        m.EnableKeyword("_EMISSION");
        m.SetColor("_EmissionColor", new Color(2.2f, 1.7f, 1f));
        bulb.GetComponent<Renderer>().sharedMaterial = m;
    }

    static GameObject CreateBox(string name, Transform parent, Vector3 pos, Vector3 size, Material mat)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = name;
        go.transform.SetParent(parent, false);
        go.transform.position = pos;
        // Primitive cube is 1 unit, so localScale == desired world size.
        go.transform.localScale = size;
        var r = go.GetComponent<Renderer>();
        if (r != null && mat != null) r.sharedMaterial = mat;
        return go;
    }

    static void CreateDivider(Transform parent, Vector2 pos, Color color)
    {
        var go = new GameObject("Divider");
        go.transform.SetParent(parent, false);
        var img = go.AddComponent<Image>();
        img.color = color;
        img.raycastTarget = false;
        var rt = go.GetComponent<RectTransform>();
        rt.anchorMin = new Vector2(0.5f, 0.5f);
        rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = new Vector2(420f, 2f);
        rt.anchoredPosition = pos;
    }

    static Text CreateText(Transform parent, string name, string content, int size, Color color,
                           Font font, Vector2 anchor, Vector2 rectSize, Vector2 pos)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        var t = go.AddComponent<Text>();
        t.text = content;
        t.font = font;
        t.fontSize = size;
        t.color = color;
        t.alignment = TextAnchor.MiddleCenter;
        t.horizontalOverflow = HorizontalWrapMode.Overflow;
        t.verticalOverflow = VerticalWrapMode.Overflow;
        t.raycastTarget = false;

        var rt = go.GetComponent<RectTransform>();
        rt.anchorMin = anchor;
        rt.anchorMax = anchor;
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = rectSize;
        rt.anchoredPosition = pos;
        return t;
    }

    static Font GetUIFont()
    {
        var f = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        if (f == null) f = Font.CreateDynamicFontFromOSFont("Arial", 32);
        return f;
    }

    static Material RendererMat(string path)
    {
        var go = GameObject.Find(path);
        if (go == null) return null;
        var r = go.GetComponent<Renderer>();
        return r != null ? r.sharedMaterial : null;
    }

    static Material MatAsset(string name, Color color, float smoothness)
    {
        if (!AssetDatabase.IsValidFolder("Assets/Generated"))
            AssetDatabase.CreateFolder("Assets", "Generated");
        if (!AssetDatabase.IsValidFolder(MatFolder))
            AssetDatabase.CreateFolder("Assets/Generated", "Materials");

        string path = MatFolder + "/" + name + ".mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m == null)
        {
            m = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            AssetDatabase.CreateAsset(m, path);
        }
        m.SetColor("_BaseColor", color);
        m.SetFloat("_Smoothness", smoothness);
        EditorUtility.SetDirty(m);
        return m;
    }

    static string GetPath(Transform t)
    {
        var s = t.name;
        while (t.parent != null) { s = t.parent.name + "/" + s; t = t.parent; }
        return s;
    }
}
