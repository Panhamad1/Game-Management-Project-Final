using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>Builds the pause overlay directly into SampleScene.</summary>
public static class PauseMenuSceneInstaller
{
    private const string GameplayScene = "Assets/Scenes/PauseMenu.unity";
    private static readonly Color Gold = new Color(.86f, .67f, .34f);
    private static readonly Color Cream = new Color(.94f, .89f, .80f);
    private static readonly Color Red = new Color(.55f, .20f, .15f, .95f);

    [MenuItem("Arena of Iron/Install Pause Menu in Gameplay Scene")]
    public static void Install()
    {
        var scene = EditorSceneManager.OpenScene(GameplayScene, OpenSceneMode.Single);
        var old = GameObject.Find("Pause Menu Controller");
        if (old != null) Object.DestroyImmediate(old);

        var controllerObject = new GameObject("Pause Menu Controller");
        var controller = controllerObject.AddComponent<PauseMenuController>();
        var canvasObject = new GameObject("Pause Menu Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        var canvas = canvasObject.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 100;
        var scaler = canvasObject.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = .5f;

        EnsureInputSystemEventSystem();
        var scrim = MakeRect("Pause Scrim", canvasObject.transform, Vector2.zero, Vector2.one);
        scrim.GetComponent<Image>().color = new Color(.025f, .02f, .018f, .72f);
        var panel = MakeRect("Stone Panel", scrim, new Vector2(.34f,.12f), new Vector2(.66f,.88f));
        panel.GetComponent<Image>().color = new Color(.12f,.095f,.075f,.97f);
        var border = MakeRect("Gold Panel Rule", panel, new Vector2(.025f,.025f), new Vector2(.975f,.975f));
        var borderImage = border.GetComponent<Image>();
        borderImage.color = Gold;
        borderImage.raycastTarget = false;
        var inner = MakeRect("Panel Inset", border, new Vector2(.006f,.006f), new Vector2(.994f,.994f));
        inner.GetComponent<Image>().color = new Color(.12f,.095f,.075f,.98f);
        AddText(inner, "GAME PAUSED", 54, Gold, .70f, .87f);
        AddText(inner, "TAKE A MOMENT TO REST", 18, new Color(.91f,.86f,.76f), .63f, .70f);
        var rule = MakeRect("Title Gold Rule", inner, new Vector2(.35f,.605f), new Vector2(.65f,.612f));
        rule.GetComponent<Image>().color = Gold;
        string[] labels = { "RESUME", "SETTINGS", "MAIN MENU", "QUIT" };
        for (int i=0;i<labels.Length;i++)
        {
            float top = .55f - i*.115f;
            var buttonRect = MakeRect(labels[i]+" Button", inner, new Vector2(.19f,top-.085f),new Vector2(.81f,top));
            var image=buttonRect.GetComponent<Image>(); image.color=new Color(.16f,.13f,.105f,.98f);
            var button=buttonRect.gameObject.AddComponent<Button>(); button.targetGraphic=image;
            var colors=button.colors; colors.normalColor=new Color(.16f,.13f,.105f,.98f); colors.highlightedColor=new Color(.36f,.25f,.14f,1); colors.pressedColor=new Color(.48f,.17f,.11f,1); colors.selectedColor=colors.highlightedColor; colors.fadeDuration=.12f; button.colors=colors;
            AddText(buttonRect,labels[i],22,Cream,0,1);
            var accent=MakeRect("Button Accent",buttonRect,Vector2.zero,new Vector2(.016f,1)); accent.GetComponent<Image>().color=i==0?Gold:Red;
            if(i==0) button.onClick.AddListener(controller.Resume);
            else if(i==1) button.onClick.AddListener(controller.OpenSettings);
            else if(i==2) button.onClick.AddListener(controller.ReturnToMainMenu);
            else button.onClick.AddListener(controller.QuitGame);
        }
        AddText(inner,"PC  |  ARENA OF IRON",13,new Color(.72f,.65f,.53f),.07f,.13f);
        var serialized = new SerializedObject(controller);
        serialized.FindProperty("pauseMenuRoot").objectReferenceValue = scrim.gameObject;
        serialized.ApplyModifiedPropertiesWithoutUndo();
        scrim.gameObject.SetActive(false);

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        EnsureSceneInBuildSettings(GameplayScene);
        EnsureSceneInBuildSettings("Assets/Scenes/MainMenu.unity");
        Debug.Log("Pause Menu installed in SampleScene. Controller is on Pause Menu Controller.");
    }

    private static void EnsureInputSystemEventSystem()
    {
        var systems=Object.FindObjectsByType<EventSystem>(FindObjectsSortMode.None);
        if(systems.Length>0)
        {
            foreach(var system in systems)
            {
                if(system.GetComponent<InputSystemUIInputModule>()==null)
                {
                    var old=system.GetComponent<StandaloneInputModule>();
                    if(old!=null) Object.DestroyImmediate(old);
                    system.gameObject.AddComponent<InputSystemUIInputModule>();
                }
            }
            return;
        }
        new GameObject("EventSystem",typeof(EventSystem),typeof(InputSystemUIInputModule));
    }
    private static void EnsureSceneInBuildSettings(string path)
    {
        var scenes=EditorBuildSettings.scenes;
        foreach(var item in scenes) if(item.path==path){item.enabled=true;EditorBuildSettings.scenes=scenes;return;}
        var expanded=new EditorBuildSettingsScene[scenes.Length+1]; scenes.CopyTo(expanded,0); expanded[scenes.Length]=new EditorBuildSettingsScene(path,true); EditorBuildSettings.scenes=expanded;
    }
    private static RectTransform MakeRect(string name,Transform parent,Vector2 min,Vector2 max)
    {
        var obj=new GameObject(name,typeof(RectTransform),typeof(CanvasRenderer),typeof(Image)); obj.transform.SetParent(parent,false);
        var rect=obj.GetComponent<RectTransform>(); rect.anchorMin=min;rect.anchorMax=max;rect.offsetMin=Vector2.zero;rect.offsetMax=Vector2.zero; return rect;
    }
    private static void AddText(Transform parent,string value,int size,Color color,float minY,float maxY)
    {
        var obj=new GameObject(value,typeof(RectTransform),typeof(CanvasRenderer),typeof(Text));obj.transform.SetParent(parent,false);
        var text=obj.GetComponent<Text>();text.text=value;text.font=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");text.fontSize=size;text.fontStyle=FontStyle.Bold;text.alignment=TextAnchor.MiddleCenter;text.color=color;text.raycastTarget=false;
        var rect=text.rectTransform;rect.anchorMin=new Vector2(.08f,minY);rect.anchorMax=new Vector2(.92f,maxY);rect.offsetMin=Vector2.zero;rect.offsetMax=Vector2.zero;
    }
}
