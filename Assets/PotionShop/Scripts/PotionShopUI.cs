using UnityEngine;
using UnityEngine.UI;

public class PotionShopUI : MonoBehaviour
{
    public static PotionShopUI Instance { get; private set; }
    public static bool IsOpen { get; private set; }
    private GameObject dialoguePanel;
    private Image portrait;
    private Text speakerText;
    private Text bodyText;
    private Text promptText;
    private Sprite miraPortrait;
    private Sprite runtimePortrait;
    private PotionShopPortraitAnimator portraitAnimator;

    private static readonly Color32 Ink = new Color32(27, 45, 39, 242);
    private static readonly Color32 Gold = new Color32(255, 207, 117, 255);
    private static readonly Color32 Cream = new Color32(249, 231, 195, 255);

    private void Awake()
    {
        Instance = this;
        IsOpen = false;
        BuildCanvas();
        miraPortrait = Resources.Load<Sprite>("PotionShop/Art/Mira_FullBody");
    }

    private void OnDestroy() { if (Instance == this) Instance = null; IsOpen = false; }

    private void BuildCanvas()
    {
        var canvasGo = new GameObject("Moonroot HUD", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        canvasGo.transform.SetParent(transform, false);
        var canvas = canvasGo.GetComponent<Canvas>(); canvas.renderMode = RenderMode.ScreenSpaceOverlay; canvas.sortingOrder = 20;
        var scaler = canvasGo.GetComponent<CanvasScaler>(); scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; scaler.referenceResolution = new Vector2(1600, 900); scaler.matchWidthOrHeight = .5f;

        var help = Panel(canvasGo.transform, "Exploration guide", new Color32(27,45,39,190), new Vector2(.025f,.90f), new Vector2(.30f,.975f));
        Label(help.transform,"Controls","MOONROOT  ·  TIENDA DE POCIONES\nWASD caminar   ·   Ratón mirar   ·   E interactuar",16,Gold,TextAnchor.MiddleLeft,new Vector2(.06f,.06f),new Vector2(.94f,.94f));

        var cross = Label(canvasGo.transform,"Crosshair","✦",26,Gold,TextAnchor.MiddleCenter,new Vector2(.487f,.475f),new Vector2(.513f,.525f));
        promptText = Label(canvasGo.transform,"Look prompt","",20,Cream,TextAnchor.MiddleCenter,new Vector2(.32f,.415f),new Vector2(.68f,.465f));
        dialoguePanel = Panel(canvasGo.transform,"Story dialogue",Ink,new Vector2(.035f,.035f),new Vector2(.965f,.315f));
        portrait = ImageElement(dialoguePanel.transform,"Portrait",Cream,new Vector2(.025f,.075f),new Vector2(.205f,.93f));
        portrait.preserveAspect = true;
        portraitAnimator = portrait.gameObject.AddComponent<PotionShopPortraitAnimator>();
        portraitAnimator.Initialize(portrait);
        speakerText = Label(dialoguePanel.transform,"Speaker","Mira · aprendiz del bosque",25,Gold,TextAnchor.MiddleLeft,new Vector2(.235f,.63f),new Vector2(.96f,.9f));
        bodyText = Label(dialoguePanel.transform,"Dialogue text","",22,Cream,TextAnchor.UpperLeft,new Vector2(.235f,.14f),new Vector2(.96f,.62f));
        Label(dialoguePanel.transform,"Dismiss hint","E o Esc · continuar explorando",15,new Color32(212,202,174,255),TextAnchor.MiddleRight,new Vector2(.64f,.015f),new Vector2(.96f,.12f));
        dialoguePanel.SetActive(false);
    }

    private GameObject Panel(Transform parent,string name,Color color,Vector2 min,Vector2 max)
    {
        var go = new GameObject(name,typeof(RectTransform),typeof(Image)); go.transform.SetParent(parent,false);
        var rt=go.GetComponent<RectTransform>(); rt.anchorMin=min; rt.anchorMax=max; rt.offsetMin=Vector2.zero; rt.offsetMax=Vector2.zero;
        go.GetComponent<Image>().color=color; return go;
    }
    private Image ImageElement(Transform parent,string name,Color color,Vector2 min,Vector2 max)
    {
        var go=Panel(parent,name,color,min,max); return go.GetComponent<Image>();
    }
    private Text Label(Transform parent,string name,string value,int size,Color color,TextAnchor anchor,Vector2 min,Vector2 max)
    {
        var go=new GameObject(name,typeof(RectTransform),typeof(Text)); go.transform.SetParent(parent,false);
        var rt=go.GetComponent<RectTransform>(); rt.anchorMin=min; rt.anchorMax=max; rt.offsetMin=Vector2.zero; rt.offsetMax=Vector2.zero;
        var t=go.GetComponent<Text>(); t.text=value; t.font=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"); t.fontSize=size; t.color=color; t.alignment=anchor; t.horizontalOverflow=HorizontalWrapMode.Wrap; t.verticalOverflow=VerticalWrapMode.Overflow; t.raycastTarget=false; return t;
    }

    public void Show(string speaker,string body,string portraitResource=null)
    {
        if (dialoguePanel==null) return;
        speakerText.text=speaker; bodyText.text=body;
        var portraitKey = string.IsNullOrEmpty(portraitResource) ? "Mira_FullBody" : portraitResource;
        var selectedPortrait = portraitKey == "Mira_FullBody" ? miraPortrait : Resources.Load<Sprite>("PotionShop/Art/Characters/" + portraitKey);
        if (runtimePortrait != null) Destroy(runtimePortrait);
        runtimePortrait = PotionShopPortraitAnimator.CreateFacePortrait(portraitKey, selectedPortrait != null ? selectedPortrait.texture : null);
        portrait.sprite = runtimePortrait != null ? runtimePortrait : (selectedPortrait != null ? selectedPortrait : miraPortrait);
        portraitAnimator.SetCharacter(portraitKey);
        portraitAnimator.SetSpeaking(true);
        dialoguePanel.SetActive(true); IsOpen=true; PotionShopFirstPersonController.SetCursor(false);
    }
    public void Close()
    {
        if (dialoguePanel!=null) dialoguePanel.SetActive(false);
        if (portraitAnimator != null) portraitAnimator.SetSpeaking(false);
        IsOpen=false; PotionShopFirstPersonController.SetCursor(true);
    }
    public void SetPrompt(string value) { if(promptText!=null) promptText.text=value; }
}

