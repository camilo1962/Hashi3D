using System;
using System.Collections;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.UI;

// Añadir al objeto Generator de NewGame. Los controles se asignan en el Inspector.
public class Hashi3DFeatures : MonoBehaviour
{
    public Generator generator;
    [Header("Pistas")]
    public Button hintButton;
    public Text hintCountText;
    public Text hintMessage;
    [Min(1)] public int searchBudget = 100000;
    [Header("Apariencia: índice 0 conserva el original")]
    public Color[] nodeColors = { Color.white, new Color(0.15f,0.6f,1f), new Color(1f,0.8f,0.15f), new Color(0.65f,0.35f,0.9f) };
    public Color[] bridgeColors = { Color.white, new Color(0.1f,0.65f,1f), new Color(1f,0.8f,0.15f), new Color(0.55f,0.25f,0.85f) };
    public Dropdown shapeDropdown, nodeColorDropdown, bridgeColorDropdown;
    [Header("Panel de ajustes")]
    public GameObject settingsPanel;
    [Header("Tamaño y textos de los nodos")]
    [Range(1f,2f)] public float nodeSize=1.3f;
    [Range(.2f,1f)] public float labelSize=.50f;
    [Range(.001f,.1f)] public float labelOffset=.012f;
    public bool showConeTopLabel=false;
    private const string ShapeKey="Hashi3D.Shape", NodeKey="Hashi3D.NodeColor", BridgeKey="Hashi3D.BridgeColor";
    private int remaining, shape, nodeColor, bridgeColor;
    private bool ready, searching, showErrors;
    private List<Hashi3DSolver.Node> nodes;
    private Hashi3DSolver.Result result;
    private Mesh originalMesh, sphere, pentagon, hexagon, cone;
    private Material bridgeTint, errorTint;

    IEnumerator Start()
    {
        if(generator==null) generator=GetComponent<Generator>();
        if(generator==null) { Debug.LogError("Hashi3DFeatures necesita el Generator."); enabled=false; yield break; }
        int difficulty=PlayerPrefs.GetInt("dificulty");
        remaining=difficulty==1 ? 1 : difficulty==2 ? 3 : difficulty==3 ? 5 : 0;
        shape=Mathf.Clamp(PlayerPrefs.GetInt(ShapeKey,0),0,4);
        nodeColor=SafeIndex(PlayerPrefs.GetInt(NodeKey,0),nodeColors);
        bridgeColor=SafeBridgeIndex(PlayerPrefs.GetInt(BridgeKey,0));
        InitDropdown(shapeDropdown, new[]{"Original","Esfera","Prisma pentagonal","Prisma hexagonal","Cono"},shape,SetShape);
        InitDropdown(nodeColorDropdown, ColorNames(nodeColors),nodeColor,SetNodeColor);
        InitDropdown(bridgeColorDropdown, ColorNames(bridgeColors),bridgeColor,SetBridgeColor);
        if(settingsPanel!=null) settingsPanel.SetActive(false);
        // Esperar al tablero validado evita registrar una solución de un candidato descartado.
        while(!generator.IsBoardReady) yield return null;
        if(generator.getGrid()==null || generator.getBridgeList()==null) yield break;
        nodes=generator.VerifiedNodes;
        result=generator.VerifiedSolution;
        if(nodes==null || result==null || result.outcome!=Hashi3DSolver.Outcome.Unique)
        { Message("No se dispone de una solución verificada."); yield break; }
        ready=true; ApplyAllIslands(); generator.updateBridges(); Refresh();
    }
    private static int SafeIndex(int index, Color[] colors) { return colors==null || index<0 || index>=colors.Length ? 0 : index; }
    private int SafeBridgeIndex(int index)
    {
        index=SafeIndex(index,bridgeColors);
        if(index>0) { Color c=bridgeColors[index]; if(c.r>.65f && c.g<.35f && c.b<.35f) return 0; }
        return index;
    }
    private static List<string> ColorNames(Color[] colors)
    {
        var names=new List<string>(); int count=colors==null ? 0 : colors.Length;
        for(int i=0;i<count;i++) names.Add(i==0 ? "Original" : "Color " + i);
        if(names.Count==0) names.Add("Original");
        return names;
    }
    private static void InitDropdown(Dropdown dropdown, IEnumerable<string> names, int index, UnityEngine.Events.UnityAction<int> callback)
    {
        if(dropdown==null) return;
        dropdown.ClearOptions(); dropdown.AddOptions(new List<string>(names));
        dropdown.SetValueWithoutNotify(index); dropdown.onValueChanged.AddListener(callback);
    }
    private void Refresh()
    {
        if(hintCountText!=null) hintCountText.text= remaining.ToString();
        if(hintButton!=null) hintButton.interactable=ready && !searching && remaining>0 && Time.timeScale>0;
    }
    private void Update() { if(ready && hintButton!=null) hintButton.interactable=!searching && remaining>0 && Time.timeScale>0; }
    private void Message(string text) { if(hintMessage!=null) hintMessage.text=text; else Debug.Log(text); }
    private List<Hashi3DSolver.Node> SnapshotNodes()
    {
        var list=new List<Hashi3DSolver.Node>(); var g=generator.getGrid().intersections;
        for(int x=0;x<g.GetLength(0);x++) for(int y=0;y<g.GetLength(1);y++) for(int z=0;z<g.GetLength(2);z++)
            if(g[x,y,z].hasIsland()) list.Add(new Hashi3DSolver.Node { position=new Vector3Int(x,y,z), clue=g[x,y,z].getIsland().getNeededBridges() });
        return list;
    }
    public void UseHint()
    {
        if(!ready || searching || remaining<=0 || Time.timeScale<=0) return;
        if(showErrors && HasIncorrect()) { Message("Corrige los puentes rojos antes de pedir otra pista."); return; }
        StartCoroutine(FindHint());
    }
    private IEnumerator FindHint()
    {
        searching=true; Refresh(); Message("Buscando pista…");
        if(result==null)
        {
            var snapshot=nodes; int budget=Mathf.Max(1,searchBudget);
            Task<Hashi3DSolver.Result> task=Task.Run(() => Hashi3DSolver.FindUnique(snapshot,budget));
            while(!task.IsCompleted) yield return null;
            if(task.IsFaulted || task.IsCanceled)
            {
                if(task.Exception!=null) Debug.LogException(task.Exception);
                searching=false; Refresh(); Message("No se pudo verificar la pista. No se ha descontado."); yield break;
            }
            result=task.Result;
        }
        if(result.outcome!=Hashi3DSolver.Outcome.Unique)
        {
            searching=false; Refresh();
            Message(result.outcome==Hashi3DSolver.Outcome.Multiple ? "Este tablero tiene varias soluciones. No se ha descontado la pista." : "No se pudo verificar la solución. No se ha descontado la pista.");
            yield break;
        }
        if(Time.timeScale<=0) { searching=false; Refresh(); Message("Partida pausada; no se ha descontado la pista."); yield break; }
        if(HasIncorrect())
        {
            showErrors=true; remaining--; generator.updateBridges();
            searching=false; Refresh(); Message("Corrige los puentes rojos."); yield break;
        }
        foreach(var e in result.solution)
        {
            var a=nodes[e.a].position; var b=nodes[e.b].position;
            Bridge existing=FindBridge(a,b);
            if(existing!=null && existing.isDoble()) continue;
            if(existing!=null && e.count==1) continue;
            if(existing==null)
            {
                MarkPath(a,b,true);
                generator.addBridge(generator.getIsland(a.x,a.y,a.z),generator.getIsland(b.x,b.y,b.z),e.axis);
            }
            else existing.setDoble(true);
            remaining--; generator.updateBridges(); searching=false; Refresh();
            Message("Se ha añadido un puente correcto."); generator.check(); yield break;
        }
        searching=false; Refresh(); Message("No queda ningún puente que añadir. No se ha descontado la pista.");
    }
    private void MarkPath(Vector3Int a,Vector3Int b,bool marked)
    {
        var d=b-a; var step=new Vector3Int(Math.Sign(d.x),Math.Sign(d.y),Math.Sign(d.z));
        for(var p=a+step;p!=b;p+=step) generator.getGrid().getIntersection(p.x,p.y,p.z).setBridged(marked);
    }
    private Bridge FindBridge(Vector3Int a,Vector3Int b)
    {
        Island ia=generator.getIsland(a.x,a.y,a.z), ib=generator.getIsland(b.x,b.y,b.z);
        foreach(var bridge in generator.getBridgeList()) if((bridge.getA()==ia && bridge.getB()==ib)||(bridge.getA()==ib && bridge.getB()==ia)) return bridge;
        return null;
    }
    private int Expected(Bridge bridge)
    {
        if(result==null || result.outcome!=Hashi3DSolver.Outcome.Unique) return -1;
        foreach(var e in result.solution)
        {
            var a=nodes[e.a].position; var b=nodes[e.b].position;
            var ia=generator.getIsland(a.x,a.y,a.z); var ib=generator.getIsland(b.x,b.y,b.z);
            if((bridge.getA()==ia && bridge.getB()==ib)||(bridge.getA()==ib && bridge.getB()==ia)) return e.count;
        }
        return 0;
    }
    private bool IsIncorrect(Bridge bridge) { int expected=Expected(bridge); return expected>=0 && (bridge.isDoble() ? 2 : 1)>expected; }
    private bool HasIncorrect() { foreach(var b in generator.getBridgeList()) if(IsIncorrect(b)) return true; return false; }
    // Llamado por Generator al reconstruir cada línea.
    public void StyleBridge(Bridge bridge, GameObject line)
    {
        var lr=line.GetComponent<LineRenderer>(); if(lr==null) return;
        bool red=showErrors && IsIncorrect(bridge);
        if(!red && bridgeColor==0) return;
        Material source=lr.sharedMaterial; if(source==null) return;
        if(red)
        {
            if(errorTint==null) { errorTint=new Material(source); errorTint.color=Color.red; }
            lr.sharedMaterial=errorTint;
        }
        else
        {
            if(bridgeTint==null) bridgeTint=new Material(source);
            bridgeTint.color=bridgeColors[bridgeColor]; lr.sharedMaterial=bridgeTint;
        }
        lr.startColor=Color.white; lr.endColor=Color.white;
    }
    public void AfterBridgeRedraw()
    {
        if(showErrors && !HasIncorrect()) { showErrors=false; Message("Puentes corregidos."); }
    }
    // Conserva los materiales de estado de Generator; solo colorea los nodos incompletos.
    public void StyleIsland(GameObject island, int actual, int needed)
    {
        if(island==null) return;
        var filter=island.GetComponent<MeshFilter>();
        if(filter!=null)
        {
            if(originalMesh==null) originalMesh=filter.sharedMesh;
            filter.sharedMesh=ShapeMesh();
        }
        var layout=island.GetComponent<Hashi3DNodeLayout>();
        if(layout==null) layout=island.AddComponent<Hashi3DNodeLayout>();
        layout.Apply(shape,nodeSize,labelSize,showConeTopLabel,labelOffset);
        var renderer=island.GetComponent<MeshRenderer>(); if(renderer==null) return;
        var block=new MaterialPropertyBlock(); renderer.GetPropertyBlock(block);
        if(nodeColor>0 && actual<needed && nodeColors!=null && nodeColor<nodeColors.Length)
        { block.SetColor("_Color",nodeColors[nodeColor]); block.SetColor("_BaseColor",nodeColors[nodeColor]); renderer.SetPropertyBlock(block); }
        else { renderer.SetPropertyBlock(null); }
    }
    private void ApplyAllIslands()
    {
        var g=generator.getGrid().intersections; var positions=generator.PositionGrid.GetComponent<PositionGrid>();
        for(int x=0;x<g.GetLength(0);x++) for(int y=0;y<g.GetLength(1);y++) for(int z=0;z<g.GetLength(2);z++) if(g[x,y,z].hasIsland())
        {
            Transform t=positions.getPosition(x,y,z).transform.Find("Island(Clone)");
            if(t!=null) { var i=g[x,y,z].getIsland(); StyleIsland(t.gameObject,i.getCount(),i.getNeededBridges()); }
        }
    }
    public void OpenSettings()
    {
        if(!ready || settingsPanel==null || Time.timeScale<=0) return;
        settingsPanel.SetActive(true); Time.timeScale=0;
    }
    public void CloseSettings()
    {
        if(settingsPanel==null || !settingsPanel.activeSelf) return;
        settingsPanel.SetActive(false); Time.timeScale=1;
    }
    public void SetShape(int index) { shape=Mathf.Clamp(index,0,4); PlayerPrefs.SetInt(ShapeKey,shape); PlayerPrefs.Save(); if(ready) ApplyAllIslands(); }
    public void SetNodeColor(int index) { nodeColor=SafeIndex(index,nodeColors); PlayerPrefs.SetInt(NodeKey,nodeColor); PlayerPrefs.Save(); if(ready) ApplyAllIslands(); }
    public void SetBridgeColor(int index)
    {
        // El rojo está reservado para las pistas de error, como en el juego 2D.
        bridgeColor=SafeBridgeIndex(index);
        PlayerPrefs.SetInt(BridgeKey,bridgeColor); PlayerPrefs.Save();
        if(bridgeTint!=null) { Destroy(bridgeTint); bridgeTint=null; }
        if(ready) generator.updateBridges();
    }
    private Mesh ShapeMesh()
    {
        if(shape==0) return originalMesh;
        if(shape==1)
        {
            if(sphere==null) { var primitive=GameObject.CreatePrimitive(PrimitiveType.Sphere); primitive.SetActive(false); sphere=primitive.GetComponent<MeshFilter>().sharedMesh; Destroy(primitive); }
            return sphere;
        }
        if(shape==2) { if(pentagon==null) pentagon=MakePrism(5,false); return pentagon; }
        if(shape==3) { if(hexagon==null) hexagon=MakePrism(6,false); return hexagon; }
        if(cone==null) cone=MakePrism(32,true); return cone;
    }
    private static Mesh MakePrism(int sides,bool pointed)
    {
        var vertices=new List<Vector3>(); var triangles=new List<int>();
        Action<Vector3,Vector3,Vector3> face=(a,b,c)=> { int n=vertices.Count; vertices.Add(a); vertices.Add(b); vertices.Add(c); triangles.Add(n); triangles.Add(n+1); triangles.Add(n+2); };
        for(int i=0;i<sides;i++)
        {
            float a=2f*Mathf.PI*i/sides, b=2f*Mathf.PI*(i+1)/sides;
            var p=new Vector3(.5f*Mathf.Cos(a),-.5f,.5f*Mathf.Sin(a)); var q=new Vector3(.5f*Mathf.Cos(b),-.5f,.5f*Mathf.Sin(b));
            var u=pointed ? new Vector3(0,.5f,0) : new Vector3(p.x,.5f,p.z);
            var v=pointed ? u : new Vector3(q.x,.5f,q.z);
            face(p,u,q); if(!pointed) { face(q,u,v); face(new Vector3(0,.5f,0),v,u); }
            face(new Vector3(0,-.5f,0),p,q);
        }
        var mesh=new Mesh(); mesh.name=pointed ? "Cono" : "Prisma " + sides; mesh.SetVertices(vertices); mesh.SetTriangles(triangles,0); mesh.RecalculateNormals(); mesh.RecalculateBounds(); return mesh;
    }
    private void OnDestroy()
    {
        if(bridgeTint!=null) Destroy(bridgeTint); if(errorTint!=null) Destroy(errorTint);
        if(pentagon!=null) Destroy(pentagon); if(hexagon!=null) Destroy(hexagon); if(cone!=null) Destroy(cone);
    }
}
