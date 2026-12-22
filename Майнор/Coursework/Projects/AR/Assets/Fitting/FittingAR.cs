using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;
using Northlight.Fitting;

public sealed class FittingAR : MonoBehaviour
{
    public Mesh cubeMesh, sphereMesh;
    Wardrobe wardrobe;
    Text status;
    Image[] tiles = new Image[6];
    Transform tracked;
    public const float PanelHeight = .26f;

    static RectTransform Rect(Transform root, string name, float x, float y, float w, float h)
    {
        var t = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
        t.SetParent(root,false);
        t.anchorMin = new Vector2(x,y);
        t.anchorMax = new Vector2(x+w,y+h);
        t.offsetMin = t.offsetMax = Vector2.zero;
        return t;
    }

    static Text Label(RectTransform root, string title, int size)
    {
        var text = Rect(root,title,.04f,.05f,.92f,.9f).gameObject.AddComponent<Text>();
        text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        text.text = title;
        text.fontSize = size;
        text.resizeTextForBestFit = true;
        text.resizeTextMinSize = 10;
        text.resizeTextMaxSize = size;
        text.alignment = TextAnchor.MiddleCenter;
        text.raycastTarget = false;
        return text;
    }

    void Awake()
    {
        Atelier.SetDetailMeshes(cubeMesh, sphereMesh);
        wardrobe = gameObject.AddComponent<Wardrobe>();
        new GameObject("Touch events",typeof(EventSystem),typeof(InputSystemUIInputModule));
        var canvas = new GameObject("Collection",typeof(Canvas),typeof(CanvasScaler),typeof(GraphicRaycaster)).GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        var scaler = canvas.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1080,1920);
        scaler.matchWidthOrHeight = .5f;
        var panel = Rect(canvas.transform,"Wardrobe",0,0,1,PanelHeight);
        panel.gameObject.AddComponent<Image>().color = new Color(.05f,.105f,.13f,.96f);
        status=Label(Rect(panel,"Status",.015f,.73f,.675f,.24f),"",32);
        var reset=Rect(panel,"Clear",.71f,.754f,.26f,.19f);
        reset.gameObject.AddComponent<Image>().color = new Color(.46f,.24f,.2f);
        reset.gameObject.AddComponent<Button>().onClick.AddListener(wardrobe.Clear);
        Label(reset,"Сбросить",32);
        for(int i=0;i<6;i++)
        {
            int id=i;
            var t=Rect(panel,Wardrobe.Names[i],.03f+(i%3)*.318f,.385f-(i/3)*.325f,.302f,.288f);
            tiles[i]=t.gameObject.AddComponent<Image>();
            t.gameObject.AddComponent<Button>().onClick.AddListener(()=>wardrobe.Select((Garment)id));
            Label(t,Wardrobe.Names[i],40);
        }
        wardrobe.Changed+=Refresh;
        Refresh();
    }

    public void Show(Transform body)
    {
        if (body == tracked) return;
        var camera = Camera.main;
        if (camera) Align(body, camera.transform);
        wardrobe.Attach(body);
        tracked=body;
    }

    public static void Align(Transform body, Transform camera)
    {
        var marker = body.parent;
        bool wall = Mathf.Abs(Vector3.Dot(marker.up, Vector3.up)) < .5f;
        Vector3 up = wall ? Vector3.up : marker.up;
        Vector3 forward = Vector3.ProjectOnPlane(camera.position - marker.position, up);
        if (forward.sqrMagnitude < .0001f)
            forward = Vector3.ProjectOnPlane(-camera.up, up);
        if (forward.sqrMagnitude < .0001f) return;
        body.rotation = Quaternion.LookRotation(forward, up);
        if (wall) body.position = marker.position - up * .065f + forward.normalized * .035f;
    }

    void Update()
    {
        status.text = tracked && tracked.gameObject.activeInHierarchy ?
            "NORTHLIGHT   /   Примерочная 1.1" : "Наведите камеру на маркер";
    }

    void Refresh()
    {
        for(int i=0;i<6;i++)
            tiles[i].color=wardrobe.Current.IsWorn((Garment)i) ?
                new Color(.035f,.46f,.41f) : new Color(.16f,.23f,.27f);
    }
}
