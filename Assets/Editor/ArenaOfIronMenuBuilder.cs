using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>Creates a polished, self-contained 16:9 main menu scene for Arena of Iron.</summary>
public static class ArenaOfIronMenuBuilder
{
    private const string ScenePath = "Assets/Scenes/MainMenu.unity";
    private static readonly Color Stone = new Color(0.31f, 0.25f, 0.19f);
    private static readonly Color StoneLight = new Color(0.57f, 0.45f, 0.31f);
    private static readonly Color Gold = new Color(0.86f, 0.67f, 0.34f);
    private static readonly Color Sand = new Color(0.72f, 0.56f, 0.34f);

    [MenuItem("Arena of Iron/Create Main Menu Scene")]
    public static void CreateMenuScene()
    {
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        BuildArena();
        BuildLighting();
        BuildUI();
        EnsureEventSystem();
        EditorSceneManager.SaveScene(scene, ScenePath);

        var settings = EditorBuildSettings.scenes;
        var entries = new EditorBuildSettingsScene[settings.Length + 1];
        entries[0] = new EditorBuildSettingsScene(ScenePath, true);
        for (var i = 0; i < settings.Length; i++)
        {
            if (settings[i].path == ScenePath) { entries = settings; entries[i] = new EditorBuildSettingsScene(ScenePath, true); break; }
            if (i == settings.Length - 1) settings.CopyTo(entries, 1);
        }
        EditorBuildSettings.scenes = entries;
        Debug.Log("Arena of Iron main menu created at " + ScenePath);
    }

    private static void BuildArena()
    {
        var root = new GameObject("Low-poly Colosseum");
        var ground = MakeMaterial(Sand);
        var stone = MakeMaterial(Stone);
        var sunlit = MakeMaterial(StoneLight);
        var gold = MakeMaterial(Gold);
        var shadow = MakeMaterial(new Color(0.19f, 0.16f, 0.13f));
        var red = MakeMaterial(new Color(0.39f, 0.10f, 0.08f));

        Box(root, "Arena floor", new Vector3(0, -2.15f, 4), new Vector3(42, 1, 34), ground);
        // Broad, quiet seating tiers create a readable Roman-arena silhouette behind the menu.
        for (int tier = 0; tier < 5; tier++)
        {
            float y = -0.55f + tier * 0.76f;
            float z = 8.0f + tier * 0.6f;
            float depth = 1.25f;
            Box(root, "Seating tier", new Vector3(0, y, z), new Vector3(36 - tier * 1.2f, 0.72f, depth), tier % 2 == 0 ? stone : shadow);
            Box(root, "Tier highlight", new Vector3(0, y + 0.37f, z - depth * 0.34f), new Vector3(36 - tier * 1.2f, 0.08f, 0.12f), sunlit);
        }
        // Repeated simple arches are expressed as columns and lintels, keeping the low-poly backdrop calm.
        for (int i = -5; i <= 5; i++)
        {
            float x = i * 3.15f;
            Box(root, "Colosseum pier", new Vector3(x, 2.55f, 12.8f), new Vector3(0.74f, 5.1f, 0.9f), sunlit);
            Box(root, "Pier capital", new Vector3(x, 5.18f, 12.8f), new Vector3(1.05f, 0.32f, 1.15f), gold);
        }
        Box(root, "Upper arcade", new Vector3(0, 5.52f, 12.8f), new Vector3(35, 0.78f, 1.3f), stone);
        Box(root, "Arena parapet", new Vector3(0, 0.05f, 6.9f), new Vector3(36, 0.32f, 0.55f), sunlit);
        // Restrained red standards add a small game-world accent at the far end of the arena.
        for (int side = -1; side <= 1; side += 2)
        {
            Box(root, "Banner pole", new Vector3(side * 12f, 2.05f, 6.2f), new Vector3(0.11f, 3.8f, 0.11f), gold);
            Box(root, "Crimson standard", new Vector3(side * 12f, 2.65f, 6.3f), new Vector3(1.15f, 1.35f, 0.10f), red);
        }
        var cameraObject = new GameObject("Main Camera");
        cameraObject.tag = "MainCamera";
        var camera = cameraObject.AddComponent<Camera>();
        camera.clearFlags = CameraClearFlags.SolidColor;
        camera.backgroundColor = new Color(0.69f, 0.76f, 0.78f);
        camera.fieldOfView = 48;
        cameraObject.transform.position = new Vector3(0, 1.55f, -15.5f);
        cameraObject.transform.rotation = Quaternion.Euler(2.8f, 0, 0);
        camera.farClipPlane = 100;
        camera.allowHDR = true;
    }

    private static void BuildLighting()
    {
        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(0.58f, 0.52f, 0.42f);
        var sun = new GameObject("Warm afternoon sun").AddComponent<Light>();
        sun.type = LightType.Directional;
        sun.color = new Color(1f, 0.82f, 0.60f);
        sun.intensity = 1.45f;
        sun.transform.rotation = Quaternion.Euler(35, -28, 0);
        sun.shadows = LightShadows.Soft;
    }

    private static void BuildUI()
{
    var canvasObject = new GameObject("Main Menu Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
    var canvas = canvasObject.GetComponent<Canvas>();
    canvas.renderMode = RenderMode.ScreenSpaceOverlay;
    canvas.sortingOrder = 5;
    var scaler = canvasObject.GetComponent<CanvasScaler>();
    scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
    scaler.referenceResolution = new Vector2(1920, 1080);
    scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
    scaler.matchWidthOrHeight = 0.5f;

    // --- BACKGROUND SCRIM (Full screen dark tint so centered text is readable) ---
    var scrim = Rect("Menu scrim", canvasObject.transform);
    Anchor(scrim, new Vector2(0, 0), new Vector2(1, 1), Vector2.zero, Vector2.zero);
    scrim.GetComponent<Image>().color = new Color(0.035f, 0.03f, 0.026f, 0.45f); // 0.45 opacity keeps arena visible

    // --- CENTER TITLE ---
    Text(canvasObject.transform, "ARENA OF IRON", 80, Gold, FontStyle.Bold, TextAnchor.MiddleCenter,
        new Vector2(0.15f, 0.65f), new Vector2(0.85f, 0.80f));

    // --- CENTER SUBTITLE ---
    Text(canvasObject.transform, "FIGHT FOR YOUR FREEDOM", 24, new Color(0.91f, 0.86f, 0.76f), FontStyle.Normal, TextAnchor.MiddleCenter,
        new Vector2(0.15f, 0.60f), new Vector2(0.85f, 0.65f));

    // --- CENTER GOLD RULE ---
    var rule = Rect("Title rule", canvasObject.transform);
    Anchor(rule, new Vector2(0.42f, 0.585f), new Vector2(0.58f, 0.590f), Vector2.zero, Vector2.zero);
    rule.GetComponent<Image>().color = Gold;

    // --- CENTER BUTTONS ---
    string[] labels = { "PLAY", "SETTINGS", "CONTROLS", "QUIT" };
    for (int i = 0; i < labels.Length; i++)
    {
        var buttonRect = Rect(labels[i] + " Button", canvasObject.transform);
        float top = 0.52f - i * 0.085f; // Vertical spacing between buttons

        // Anchored horizontally in the center: X from 0.37 to 0.63 (26% of screen width)
        Anchor(buttonRect, new Vector2(0.37f, top - 0.065f), new Vector2(0.63f, top), Vector2.zero, Vector2.zero);

        var image = buttonRect.GetComponent<Image>();
        image.color = new Color(0.16f, 0.13f, 0.105f, 0.90f);

        var button = buttonRect.gameObject.AddComponent<Button>();
        button.targetGraphic = image;
        var colors = button.colors;
        colors.normalColor = new Color(0.16f, 0.13f, 0.105f, 0.90f);
        colors.highlightedColor = new Color(0.36f, 0.25f, 0.14f, 0.98f);
        colors.pressedColor = new Color(0.48f, 0.17f, 0.11f, 1f);
        colors.selectedColor = colors.highlightedColor;
        colors.fadeDuration = 0.12f;
        button.colors = colors;

        // Center the label text inside the button
        var label = Text(buttonRect, labels[i], 25, new Color(0.94f, 0.89f, 0.80f), FontStyle.Bold, TextAnchor.MiddleCenter,
            Vector2.zero, Vector2.one);

        // Gold accent bar on left edge of button
        var accent = Rect("Button accent", buttonRect);
        Anchor(accent, Vector2.zero, new Vector2(0.015f, 1), Vector2.zero, Vector2.zero);
        accent.GetComponent<Image>().color = i == 0 ? Gold : new Color(0.55f, 0.20f, 0.15f, 0.85f);

        if (i == 0) button.onClick.AddListener(() => SceneManager.LoadScene("PauseMenu"));
        else if (i == 3) { button.onClick.AddListener(() => {
        #if UNITY_EDITOR
                UnityEditor.EditorApplication.isPlaying = false;
        #else
                Application.Quit();
        #endif
            });
        }else button.onClick.AddListener(() => Debug.Log(labels[i] + " menu selected. Connect this button to the relevant panel when ready."));
    }

    // --- CENTER FOOTER ---
    Text(canvasObject.transform, "PC  |  ARENA OF IRON", 14, new Color(0.72f, 0.65f, 0.53f), FontStyle.Normal, TextAnchor.MiddleCenter,
        new Vector2(0.15f, 0.05f), new Vector2(0.85f, 0.09f));
}

    private static void EnsureEventSystem()
    {
        var events = new GameObject("EventSystem", typeof(EventSystem));
        events.AddComponent<StandaloneInputModule>();
    }
    private static Material MakeMaterial(Color color)
    {
        var shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null) shader = Shader.Find("Standard");
        return new Material(shader) { color = color };
    }
    private static void Box(GameObject root, string name, Vector3 position, Vector3 scale, Material material)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = name; go.transform.SetParent(root.transform); go.transform.position = position; go.transform.localScale = scale;
        go.GetComponent<Renderer>().sharedMaterial = material;
    }
    private static RectTransform Rect(string name, Transform parent)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        go.transform.SetParent(parent, false);
        return go.GetComponent<RectTransform>();
    }
    private static void Anchor(RectTransform rect, Vector2 min, Vector2 max, Vector2 offsetMin, Vector2 offsetMax)
    {
        rect.anchorMin = min; rect.anchorMax = max; rect.offsetMin = offsetMin; rect.offsetMax = offsetMax;
    }
    private static Text Text(Transform parent, string value, int size, Color color, FontStyle style, TextAnchor align,
        Vector2 min, Vector2 max)
    {
        var go = new GameObject(value, typeof(RectTransform), typeof(CanvasRenderer), typeof(Text));
        go.transform.SetParent(parent, false);

        // Force clean transform scale before anything else
        go.transform.localScale = Vector3.one;
        go.transform.localRotation = Quaternion.identity;
        go.transform.localPosition = Vector3.zero;

        var text = go.GetComponent<Text>();
        text.text = value;
        text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"); // Unity 6 renamed Arial.ttf to LegacyRuntime.ttf
        text.fontSize = size;
        text.fontStyle = style;
        text.alignment = align;
        text.color = color;
        text.horizontalOverflow = HorizontalWrapMode.Wrap;
        text.verticalOverflow = VerticalWrapMode.Overflow;
        text.resizeTextForBestFit = false;
        text.raycastTarget = false;

        var rect = text.rectTransform;
        rect.anchorMin = min;
        rect.anchorMax = max;
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
        rect.localScale = Vector3.one;

        return text;
    }
}
