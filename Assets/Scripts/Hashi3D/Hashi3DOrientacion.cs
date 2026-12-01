using System;
using UnityEngine;
using UnityEngine.UI;

// Las posiciones horizontales se editan en el Inspector del Canvas.
// No cambia el tablero ni fuerza una orientación concreta desde el código.
[RequireComponent(typeof(Canvas))]
public sealed class Hashi3DOrientacion : MonoBehaviour
{
    [Serializable] public sealed class HorizontalElement
    {
        public RectTransform target;
        public Vector2 anchor = new Vector2(.5f,.5f);
        public Vector2 position;
        public Vector2 size = new Vector2(100,50);
        public Vector3 scale = Vector3.one;
        public bool fitSafeArea;
        public bool bestFitText;
        public int minimumFontSize=16;
        public int maximumFontSize=40;
    }
    [Tooltip("Ajustes usados solo en horizontal; en vertical se conserva la escena original.")]
    public HorizontalElement[] horizontalElements;
    [Tooltip("Grupos de diseño desactivados en horizontal para colocar sus hijos manualmente.")]
    public LayoutGroup[] disableGroupsInLandscape;
    private sealed class Original
    {
        public Vector2 min, max, pivot, position, size;
        public Vector3 scale;
        public Text text;
        public bool bestFit;
        public int minFont, maxFont;
    }
    private Original[] originals;
    private bool[] originalGroups;
    private Canvas canvas;
    private int lastWidth=-1, lastHeight=-1;
    private Rect lastSafe;
    private bool inLandscape;

    private void Awake()
    {
        canvas=GetComponent<Canvas>();
        if(horizontalElements==null) horizontalElements=new HorizontalElement[0];
        if(disableGroupsInLandscape==null) disableGroupsInLandscape=new LayoutGroup[0];
        originals=new Original[horizontalElements.Length];
        for(int i=0;i<horizontalElements.Length;i++)
        {
            var element=horizontalElements[i];
            if(element==null || element.target==null) continue;
            var r=element.target; var text=r.GetComponent<Text>();
            var state=new Original { min=r.anchorMin, max=r.anchorMax, pivot=r.pivot, position=r.anchoredPosition, size=r.sizeDelta, scale=r.localScale, text=text };
            if(text!=null) { state.bestFit=text.resizeTextForBestFit; state.minFont=text.resizeTextMinSize; state.maxFont=text.resizeTextMaxSize; }
            originals[i]=state;
        }
        originalGroups=new bool[disableGroupsInLandscape.Length];
        for(int i=0;i<disableGroupsInLandscape.Length;i++)
            if(disableGroupsInLandscape[i]!=null) originalGroups[i]=disableGroupsInLandscape[i].enabled;
    }
    private void Update()
    {
        int w=Screen.width, h=Screen.height; if(w<=0 || h<=0) return;
        Rect safe=Screen.safeArea;
        if(w==lastWidth && h==lastHeight && safe==lastSafe) return;
        lastWidth=w; lastHeight=h; lastSafe=safe;
        if(w>h) ApplyHorizontal(safe,w,h);
        else if(inLandscape) RestoreVertical();
    }
    private void ApplyHorizontal(Rect safe,int screenWidth,int screenHeight)
    {
        inLandscape=true;
        for(int i=0;i<disableGroupsInLandscape.Length;i++) if(disableGroupsInLandscape[i]!=null) disableGroupsInLandscape[i].enabled=false;
        Canvas.ForceUpdateCanvases();
        // CanvasScaler utiliza unidades distintas de los píxeles de pantalla.
        float inverse=1f/Mathf.Max(.001f,canvas.scaleFactor);
        float left=safe.xMin*inverse, right=(screenWidth-safe.xMax)*inverse;
        float bottom=safe.yMin*inverse, top=(screenHeight-safe.yMax)*inverse;
        float safeWidth=safe.width*inverse, safeHeight=safe.height*inverse;
        for(int i=0;i<horizontalElements.Length;i++)
        {
            var e=horizontalElements[i]; if(e==null || e.target==null) continue;
            var r=e.target;
            r.anchorMin=e.anchor; r.anchorMax=e.anchor; r.pivot=new Vector2(.5f,.5f);
            // Acerca los elementos anclados a los bordes al área sin recortes.
            float dx=Mathf.Lerp(left,-right,e.anchor.x), dy=Mathf.Lerp(bottom,-top,e.anchor.y);
            r.anchoredPosition=e.position+new Vector2(dx,dy); r.sizeDelta=e.size;
            Vector3 scale=e.scale;
            if(e.fitSafeArea && e.size.x>0 && e.size.y>0)
            {
                float fit=Mathf.Min(1f,Mathf.Max(.1f,(safeWidth-40f)/e.size.x),Mathf.Max(.1f,(safeHeight-40f)/e.size.y));
                scale*=fit;
            }
            r.localScale=scale;
            if(e.bestFitText && originals[i]!=null && originals[i].text!=null)
            {
                var text=originals[i].text; text.resizeTextForBestFit=true;
                text.resizeTextMinSize=Mathf.Max(1,e.minimumFontSize);
                text.resizeTextMaxSize=Mathf.Max(text.resizeTextMinSize,e.maximumFontSize);
            }
        }
    }
    private void RestoreVertical()
    {
        inLandscape=false;
        for(int i=0;i<horizontalElements.Length;i++)
        {
            var e=horizontalElements[i]; var o=originals[i];
            if(e==null || e.target==null || o==null) continue;
            var r=e.target; r.anchorMin=o.min; r.anchorMax=o.max; r.pivot=o.pivot;
            r.sizeDelta=o.size; r.anchoredPosition=o.position; r.localScale=o.scale;
            if(o.text!=null) { o.text.resizeTextForBestFit=o.bestFit; o.text.resizeTextMinSize=o.minFont; o.text.resizeTextMaxSize=o.maxFont; }
        }
        for(int i=0;i<disableGroupsInLandscape.Length;i++) if(disableGroupsInLandscape[i]!=null)
        {
            disableGroupsInLandscape[i].enabled=originalGroups[i];
            var r=disableGroupsInLandscape[i].transform as RectTransform;
            if(r!=null) LayoutRebuilder.MarkLayoutForRebuild(r);
        }
    }
}
