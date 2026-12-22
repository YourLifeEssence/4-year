using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.InputSystem.XR;
using UnityEngine.UI;
using UnityEngine.XR.Interaction.Toolkit.Interactors;
using UnityEngine.XR.Interaction.Toolkit.Interactors.Visuals;
using Northlight.Fitting;
using static Northlight.Fitting.Atelier;

public sealed class FittingRoom : MonoBehaviour
{
    public GameObject model, origin, simulator;
    const string Ink="17282E", Cream="F3E9D7", Gold="E5B878", Wood="965F43";
    readonly Dictionary<Collider,int> targets=new Dictionary<Collider,int>();
    readonly Transform[] stock=new Transform[6];
    readonly Renderer[] keys=new Renderer[6];
    readonly Vector3[] home=new Vector3[6];
    Wardrobe wardrobe;
    Camera desktop;
    Transform body;
    XRRayInteractor hand;
    Text help;
    int held=-1;
    bool xr;
    float depth;
    InputAction trigger;
    static Vector3 P(float x,float y,float z)=>new Vector3(x,y,z);

    Transform Box(string name,string color,Vector3 position,Vector3 size,bool flat=false)
        => Shape(transform,name,color,position,size,PrimitiveType.Cube,flat);

    Text Sign(string title,Vector3 point,float width,float height,string color=Cream)
    {
        var c=new GameObject("Lettering",typeof(Canvas)).GetComponent<Canvas>();
        c.renderMode=RenderMode.WorldSpace;
        c.transform.SetParent(transform,false);
        c.transform.position=point;
        c.transform.localScale=Vector3.one*.001f;
        var t=new GameObject(title,typeof(RectTransform),typeof(Text)).GetComponent<Text>();
        t.transform.SetParent(c.transform,false);
        t.rectTransform.sizeDelta=new Vector2(width,height)*1000;
        t.font=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        t.fontSize=(int)(height*800);
        t.resizeTextForBestFit=true;
        t.resizeTextMinSize=16;
        t.resizeTextMaxSize=t.fontSize;
        t.alignment=TextAnchor.MiddleCenter;
        t.raycastTarget=false;
        t.text=title;
        ColorUtility.TryParseHtmlString("#"+color,out var tint);
        t.color=tint;
        return t;
    }

    void Start()
    {
        Application.targetFrameRate=60;
        desktop=new GameObject("Presentation camera",typeof(Camera),typeof(AudioListener)).GetComponent<Camera>();
        desktop.tag="MainCamera";
        desktop.transform.position=P(0,1.39f,-3.15f);
        desktop.transform.LookAt(P(0,1.18f,0));
        desktop.nearClipPlane=.03f;
        origin.transform.position=P(0,-.18f,-3.15f);
        hand=origin.GetComponentsInChildren<XRRayInteractor>(true).First(r=>r.transform.parent.name=="Right Controller");
        simulator.GetComponent<UnityEngine.XR.Interaction.Toolkit.Inputs.Simulation.XRDeviceSimulator>().deviceSimulatorUI=null;
        foreach(var t in origin.GetComponentsInChildren<Transform>(true))
        {
            if(t.name=="Left Controller") t.gameObject.SetActive(false);
            if(t.name=="Controller Visual") t.localScale*=.32f;
        }
        trigger=new InputAction("Try on",InputActionType.Button,"<XRController>{RightHand}/triggerPressed");
        trigger.Enable();
        foreach(var visual in origin.GetComponentsInChildren<XRInteractorLineVisual>(true)) visual.lineWidth=.004f;
        body=Instantiate(model,transform).transform;
        body.localPosition=P(0,.1f,0);
        body.localRotation=Quaternion.Euler(0,180,0);
        body.localScale=Vector3.one*7.5f;
        wardrobe=gameObject.AddComponent<Wardrobe>();
        wardrobe.Attach(body);
        BuildRoom();
        BuildRack();
        BuildPanel();
        wardrobe.Changed+=Refresh;
        Refresh();
        if(System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-showcase")>=0) StartCoroutine(Showcase());
    }

    void BuildRoom()
    {
        RenderSettings.ambientMode=UnityEngine.Rendering.AmbientMode.Flat;
        RenderSettings.ambientLight=new Color(.64f,.61f,.58f);
        var sun=new GameObject("Softbox").AddComponent<Light>();
        sun.type=LightType.Directional;
        sun.transform.rotation=Quaternion.Euler(38,27,0);
        sun.intensity=1.38f;
        sun.shadows=LightShadows.Soft;
        sun.shadowStrength=.48f;
        sun.color=new Color(1,.94f,.87f);
        RenderSettings.sun=sun;
        for(int i=-18;i<=18;i++)
            Box("Oak","B48B68",P(i*.32f,-.04f,-1),P(.318f,.08f,9));
        Box("Plaster","E0D4C1",P(0,1.8f,1.21f),P(12,4,.1f));
        Box("Ceiling","E0D4C1",P(0,3.54f,-1),P(12,.1f,10));
        Box("Rear wall","B1997D",P(0,1.75f,-5),P(12,3.5f,.12f));
        foreach(int s in new[]{-1,1})
        {
            Box("Side","B1997D",P(s*4,1.75f,-1),P(.12f,3.5f,9));
            for(int j=0;j<21;j++) Box("Walnut",Wood,P(s*(1.15f+j*.094f),1.75f,1.1f),P(.056f,3.5f,.09f));
            Box("Light", "FFE7B4",P(s*1.04f,1.75f,1.07f),P(.028f,3.5f,.04f),true);
        }
        Box("Inset","365655",P(0,1.75f,1.12f),P(2.04f,3.5f,.08f));
        Sign("N O R T H L I G H T",P(0,2.52f,1.04f),1.83f,.194f);
        Sign("A T E L I E R     /     0 1",P(0,2.35f,1.04f),1.5f,.081f,Gold);
        Shape(transform,"Stage",Ink,P(0,.045f,0),P(1.37f,.045f,1.37f),PrimitiveType.Cylinder);
        Shape(transform,"Trim",Gold,P(0,.094f,0),P(1.36f,.006f,1.36f),PrimitiveType.Cylinder);
        help=Sign("",P(0,.265f,-.72f),3.22f,.073f);
        Box("Guide",Ink,P(0,.265f,-.705f),P(3.35f,.122f,.016f),true);
    }

    void BuildRack()
    {
        const float x=-1.52f;
        Box("Display", "DED1BA",P(x,1.22f,.24f),P(1.24f,1.98f,.055f));
        Sign("01    /    КОЛЛЕКЦИЯ",P(x,2.055f,.19f),1.08f,.106f,Ink);
        foreach(int side in new[]{-1,1})
            Box("Post",Ink,P(x+side*.62f,1.11f,.06f),P(.036f,2.22f,.34f));
        for(int j=0;j<3;j++)
            Box("Rail",Wood,P(x,1.914f-j*.522f,0),P(1.23f,.028f,.037f));
        for(int i=0;i<6;i++)
        {
            float px=x+(i%2==0?-.293f:.293f);
            float py=1.914f-i/2*.522f;
            Box("Hook",Ink,P(px,py-.05f,0),P(.014f,.11f,.014f));
            for(int side=-1;side<=1;side+=2)
                Box("Hanger",Wood,P(px+side*.098f,py-.136f,0),P(.222f,.024f,.021f)).localRotation=Quaternion.Euler(0,0,-side*21);
            var grip=Node(transform,Wardrobe.Names[i],P(px,py-.263f,-.105f));
            var piece=Make(grip,(Garment)i);
            piece.localRotation=Quaternion.Euler(0,180,0);
            piece.localScale=Vector3.one*(i<4?1.19f:.81f);
            piece.localPosition=Vector3.up*(i==5?.029f:i==4?.106f:-.062f);
            stock[i]=grip;
            home[i]=grip.position;
            var col=grip.gameObject.AddComponent<BoxCollider>();
            col.size=P(.52f,.46f,.16f);
            targets.Add(col,i);
        }
    }

    void BuildPanel()
    {
        const float x=1.52f;
        Box("Wardrobe",Ink,P(x,1.22f,.035f),P(1.22f,1.98f,.07f),true);
        Sign("02    /    ПРИМЕРКА",P(x,2.05f,-.005f),1.07f,.109f,Gold);
        for(int i=0;i<=6;i++)
        {
            float y=1.82f-i*.226f;
            var key=Box("Selection",i==6?"815344":"2D4149",P(x,y,-.021f),P(1.046f,.185f,.034f),true);
            if(i<6) keys[i]=key.GetComponent<Renderer>();
            var col=key.GetComponent<BoxCollider>();
            col.enabled=true;
            targets.Add(col,6+i);
            Sign(i==6?"Сбросить комплект":Wardrobe.Names[i],P(x,y,-.044f),.98f,.11f);
        }
    }

    void Refresh()
    {
        for(int i=0;i<6;i++) keys[i].sharedMaterial=Paint(wardrobe.Current.IsWorn((Garment)i)?"137C71":"2D4149",true);
        help.text=xr?"Пробел + мышь — правый луч     •     ЛКМ — курок     •     R — поворот     •     F2 — назад":
            "Перетащите вещь на манекен или нажмите кнопку     •     A / D — поворот     •     F2 — XR";
    }

    void Mode()
    {
        CancelDrag();
        xr=!xr;
        desktop.gameObject.SetActive(!xr);
        origin.SetActive(xr);
        simulator.SetActive(xr);
        Refresh();
    }

    void Update()
    {
        desktop.fieldOfView=Mathf.Max(46,Mathf.Rad2Deg*2*Mathf.Atan(.74f/desktop.aspect));
        var k=Keyboard.current;
        if(k!=null)
        {
            if(k.escapeKey.wasPressedThisFrame) Application.Quit();
            if(k.f2Key.wasPressedThisFrame) Mode();
            float turn=(k.dKey.isPressed?1:0)-(k.aKey.isPressed?1:0);
            if(!xr) body.Rotate(Vector3.up,turn*Time.deltaTime*85);
        }
        var mouse=Mouse.current;
        if(!xr && mouse==null) return;
        Ray ray=xr?new Ray(hand.rayOriginTransform.position,hand.rayOriginTransform.forward):
            desktop.ScreenPointToRay(mouse.position.ReadValue());
        bool down=xr?trigger.WasPressedThisFrame():mouse.leftButton.wasPressedThisFrame;
        bool up=xr?trigger.WasReleasedThisFrame():mouse.leftButton.wasReleasedThisFrame;
        Interact(ray,down,up);
    }

    void Interact(Ray ray,bool down,bool up)
    {
        if(down && held<0 && Physics.Raycast(ray,out var hit,12) && targets.TryGetValue(hit.collider,out var id))
        {
            if(id==12) wardrobe.Clear();
            else if(id>=6) wardrobe.Select((Garment)(id-6));
            else
            {
                held=id;
                depth=home[id].z;
                help.text="Отпустите на манекене, чтобы надеть";
            }
        }
        if(held<0) return;
        if(Mathf.Abs(ray.direction.z)>.0001f)
        {
            float distance=(depth-ray.origin.z)/ray.direction.z;
            if(distance>0 && distance<12) stock[held].position=ray.GetPoint(distance);
        }
        Vector3 p=stock[held].position;
        bool over=Mathf.Abs(p.x)<.49f && p.y>.08f && p.y<2.22f;
        help.text=over?"Отпустите, чтобы надеть   /   "+Wardrobe.Names[held]:"Переместите вещь на манекен";
        if(up)
        {
            if(over) wardrobe.Wear((Garment)held);
            CancelDrag();
            Refresh();
        }
    }
    void CancelDrag()
    {
        if(held>=0) stock[held].position=home[held];
        held=-1;
    }
    void OnApplicationFocus(bool focus) { if(!focus && wardrobe){CancelDrag();Refresh();} }
    void OnDestroy() { trigger?.Dispose(); }

    void Capture(string file)
    {
        Camera camera=xr?origin.GetComponentInChildren<Camera>():desktop;
        var previous=RenderTexture.active;
        var target=RenderTexture.GetTemporary(1600,900,24,RenderTextureFormat.ARGB32);
        camera.targetTexture=target;
        camera.Render();
        RenderTexture.active=target;
        var image=new Texture2D(1600,900,TextureFormat.RGB24,false);
        image.ReadPixels(new Rect(0,0,1600,900),0,0);
        image.Apply();
        System.IO.File.WriteAllBytes(System.IO.Path.Combine(Application.dataPath,file),image.EncodeToPNG());
        Destroy(image);
        camera.targetTexture=null;
        RenderTexture.active=previous;
        RenderTexture.ReleaseTemporary(target);
    }

    IEnumerator Showcase()
    {
        yield return new WaitForSeconds(1);
        Ray Aim(Vector3 pos)=>new Ray(desktop.transform.position,(pos-desktop.transform.position).normalized);
        for(int i=0;i<6;i++)
        {
            Interact(Aim(home[i]),true,false);
            if(held!=i) throw new System.Exception("Rack failed "+i);
            Interact(Aim(P(0,1,-.105f)),false,true);
            if(!wardrobe.Current.IsWorn((Garment)i)) throw new System.Exception("Drop failed "+i);
            Interact(Aim(keys[i].transform.position),true,true);
            if(wardrobe.Current.IsWorn((Garment)i)) throw new System.Exception("Button failed "+i);
        }
        Debug.Log("PASS rack, drag, remove x6");
        Capture("Start.png");
        yield return new WaitForSeconds(.7f);
        wardrobe.Select(Garment.Vest);
        wardrobe.Select(Garment.Scarf);
        wardrobe.Select(Garment.Fedora);
        Capture("Look.png");
        yield return new WaitForSeconds(1);
        wardrobe.Select(Garment.Cap);
        Capture("Cap.png");
        yield return new WaitForSeconds(1);
        wardrobe.Select(Garment.Bucket);
        Capture("Bucket.png");
        yield return new WaitForSeconds(.4f);
        wardrobe.Select(Garment.Cap);
        Mode();
        yield return new WaitForSeconds(2);
        var keyboard=InputSystem.AddDevice<Keyboard>();
        var mouse=InputSystem.AddDevice<Mouse>();
        InputSystem.settings.backgroundBehavior=InputSettings.BackgroundBehavior.IgnoreFocus;
        var controller=hand.transform.parent;
        controller.GetComponent<TrackedPoseDriver>().enabled=false;
        controller.localPosition=P(.23f,-.25f,.35f);
        void Point(Vector3 point)=>controller.rotation=Quaternion.LookRotation(point-controller.position);
        InputSystem.QueueStateEvent(keyboard,new KeyboardState(Key.Space));
        Point(keys[1].transform.position);
        yield return new WaitForSeconds(.35f);
        InputSystem.QueueStateEvent(mouse,new MouseState().WithButton(MouseButton.Left));
        yield return new WaitForSeconds(.25f);
        InputSystem.QueueStateEvent(mouse,new MouseState());
        yield return new WaitForSeconds(.2f);
        Debug.Log("XR remove "+!wardrobe.Current.IsWorn(Garment.Cap));
        Capture("Remove.png");
        yield return new WaitForSeconds(.35f);
        Point(home[2]);
        yield return new WaitForSeconds(.25f);
        InputSystem.QueueStateEvent(mouse,new MouseState().WithButton(MouseButton.Left));
        yield return new WaitForSeconds(.2f);
        Point(P(-.69f,1.66f,-.105f));
        yield return new WaitForSeconds(.25f);
        Debug.Log("XR drag "+held);
        Capture("Drag.png");
        yield return new WaitForSeconds(.3f);
        Point(P(0,1.7f,-.105f));
        yield return new WaitForSeconds(.25f);
        InputSystem.QueueStateEvent(mouse,new MouseState());
        yield return new WaitForSeconds(.35f);
        Debug.Log("XR drop "+wardrobe.Current.IsWorn(Garment.TopHat));
        Point(keys[2].transform.position);
        yield return new WaitForSeconds(.25f);
        Capture("XR.png");
        yield return new WaitForSeconds(1);
        Application.Quit();
    }
}



