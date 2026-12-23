using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Adds victory and defeat overlays to the existing gameplay scene.</summary>
public static class GameEndScreensInstaller
{
    private const string GameplayScenePath = "Assets/Scenes/PauseMenu.unity";
    private static readonly Color Gold = new Color(.86f, .67f, .34f);
    private static readonly Color Cream = new Color(.94f, .89f, .80f);
    private static readonly Color Stone = new Color(.12f, .095f, .075f, .98f);
    private static readonly Color Red = new Color(.55f, .20f, .15f, .95f);

    [MenuItem("Arena of Iron/Install Victory and Defeat Screens")]
    public static void Install()
    {
        var scene = EditorSceneManager.OpenScene(GameplayScenePath, OpenSceneMode.Single);
        var old = GameObject.Find("Game End Screen Controller");
        if (old != null) Object.DestroyImmediate(old);

        var oldCanvas = GameObject.Find("Game End Screens Canvas");
        if (oldCanvas != null) Object.DestroyImmediate(oldCanvas);
        var canvasObject = new GameObject("Game End Screens Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        var canvas = canvasObject.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 200;
        var scaler = canvasObject.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = .5f;

        var controllerObject = new GameObject("Game End Screen Controller");
        var controller = controllerObject.AddComponent<GameEndScreenController>();
        var victory = BuildScreen(canvas.transform, "Victory Screen", "VICTORY", "YOU HAVE CONQUERED THE ARENA",
            "THE ARENA CHAMPION HAS FALLEN", new[] { "PLAY AGAIN", "MAIN MENU", "QUIT" }, Gold, Red);
        var defeat = BuildScreen(canvas.transform, "Defeat Screen", "DEFEAT", "THE ARENA HAS CLAIMED ANOTHER WARRIOR",
            "YOUR FIGHT ENDS HERE", new[] { "RETRY", "MAIN MENU", "QUIT" }, new Color(.68f,.25f,.20f), Red);

        var serialized = new SerializedObject(controller);
        serialized.FindProperty("victoryRoot").objectReferenceValue = victory;
        serialized.FindProperty("defeatRoot").objectReferenceValue = defeat;
        serialized.FindProperty("mainMenuSceneName").stringValue = "MainMenu";
        serialized.ApplyModifiedPropertiesWithoutUndo();
        victory.SetActive(false);
        defeat.SetActive(false);

        EnsureSceneInBuildSettings(GameplayScenePath);
        EnsureSceneInBuildSettings("Assets/Scenes/MainMenu.unity");
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Debug.Log("Victory and Defeat screens installed in PauseMenu gameplay scene. Call ShowVictory or ShowDefeat on Game End Screen Controller.");
    }

    private static GameObject BuildScreen(Transform parent, string name, string title, string subtitle, string support,
        string[] labels, Color titleColor, Color accentColor)
    {
        var scrim = MakeRect(name, parent, Vector2.zero, Vector2.one);
        scrim.GetComponent<Image>().color = new Color(.025f,.02f,.018f,.76f);
        var panel = MakeRect("Stone Panel", scrim.transform, new Vector2(.30f,.18f), new Vector2(.70f,.82f));
        panel.GetComponent<Image>().color = Stone;
        var border = MakeRect("Gold Panel Border", panel.transform, new Vector2(.018f,.025f), new Vector2(.982f,.975f));
        border.GetComponent<Image>().color = titleColor;
        var inset = MakeRect("Panel Inset", border.transform, new Vector2(.006f,.01f), new Vector2(.994f,.99f));
        inset.GetComponent<Image>().color = Stone;

        AddText(inset.transform, title, 58, titleColor, .73f, .89f);
        AddText(inset.transform, subtitle, 19, Cream, .64f, .73f);
        AddText(inset.transform, support, 15, new Color(.72f,.65f,.53f), .57f, .64f);
        var rule = MakeRect("Title Rule", inset.transform, new Vector2(.34f,.555f), new Vector2(.66f,.562f));
        rule.GetComponent<Image>().color = titleColor;

        for (int i=0; i<labels.Length; i++)
        {
            float top = .49f - i*.135f;
            var rect = MakeRect(labels[i]+" Button", inset.transform, new Vector2(.19f,top-.09f), new Vector2(.81f,top));
            var image = rect.GetComponent<Image>();
            image.color = new Color(.16f,.13f,.105f,.98f);
            var button = rect.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            var colors = button.colors;
            colors.normalColor = new Color(.16f,.13f,.105f,.98f);
            colors.highlightedColor = new Color(.36f,.25f,.14f,1f);
            colors.pressedColor = new Color(.48f,.17f,.11f,1f);
            colors.selectedColor = colors.highlightedColor;
            colors.fadeDuration = .12f;
            button.colors = colors;
            AddText(rect.transform, labels[i], 22, Cream, 0, 1);
            var accent = MakeRect("Button Accent", rect.transform, Vector2.zero, new Vector2(.016f,1));
            accent.GetComponent<Image>().color = i == 0 ? titleColor : accentColor;
        }
        AddText(inset.transform,"PC  |  ARENA OF IRON",13,new Color(.72f,.65f,.53f),.045f,.105f);
        return scrim.gameObject;
    }

    private static RectTransform MakeRect(string name, Transform parent, Vector2 min, Vector2 max)
    {
        var obj = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        obj.transform.SetParent(parent, false);
        var rect = obj.GetComponent<RectTransform>();
        rect.anchorMin = min; rect.anchorMax = max; rect.offsetMin = Vector2.zero; rect.offsetMax = Vector2.zero;
        return rect;
    }

    private static void AddText(Transform parent, string value, int size, Color color, float minY, float maxY)
    {
        var obj = new GameObject(value, typeof(RectTransform), typeof(CanvasRenderer), typeof(Text));
        obj.transform.SetParent(parent, false);
        var text = obj.GetComponent<Text>();
        text.text = value; text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        text.fontSize = size; text.fontStyle = FontStyle.Bold; text.alignment = TextAnchor.MiddleCenter;
        text.color = color; text.raycastTarget = false;
        var rect = text.rectTransform;
        rect.anchorMin = new Vector2(.07f,minY); rect.anchorMax = new Vector2(.93f,maxY);
        rect.offsetMin = Vector2.zero; rect.offsetMax = Vector2.zero;
    }

    private static void EnsureSceneInBuildSettings(string path)
    {
        var scenes = EditorBuildSettings.scenes;
        foreach (var scene in scenes)
            if (scene.path == path) { scene.enabled = true; EditorBuildSettings.scenes = scenes; return; }
        var expanded = new EditorBuildSettingsScene[scenes.Length+1];
        scenes.CopyTo(expanded,0); expanded[scenes.Length] = new EditorBuildSettingsScene(path,true);
        EditorBuildSettings.scenes = expanded;
    }
}
