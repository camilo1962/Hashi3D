using System.Collections;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;
using TMPro;
using UnityEngine.UI;
using UnityEngine.SceneManagement;

public class Generator : MonoBehaviour
{
    public GameObject loadingPanel;

    private Hashi3DFeatures features;
    [Header("Generación de solución única")]
    [Min(1)] public int maxUniqueAttempts = 250;
    [Min(1)] public int uniquenessBudget = 20000;
    public Text generationMessage;
    public GameObject retryGenerationButton;
    public GameObject returnToMenuButton;
    public bool IsBoardReady { get; private set; }
    public List<Hashi3DSolver.Node> VerifiedNodes { get; private set; }
    public Hashi3DSolver.Result VerifiedSolution { get; private set; }
    private List<Hashi3DSolver.Node> candidateNodes;
    private List<Hashi3DSolver.Edge> candidateEdges;
    private bool generating, generatingCandidate;
    private CancellationTokenSource cancellation;

    private int dimensionX, dimensionY, dimensionZ;

    private Grid3D grid;

    private List<Bridge> bridgeList;

    public GameObject PositionGrid;

    private List<GameObject> bridgeLines;

    public GameObject line, BridgeLines;

    public GameObject VictoryPanel, NewRecord;

    public Text notInterconnectedWarning;

    private int islandNum;

    public GameObject RegularLights;

    public GameObject ColoredLights;

    private bool lights;

    public void Awake()
    {
        features = GetComponent<Hashi3DFeatures>();
        Time.timeScale = 1;
        if (PlayerPrefs.GetInt("lights") == 0) lights = false;
        else lights = false;
        setLights();
        init();
        cancellation = new CancellationTokenSource();

    }

    public void setLights()
    {
        ColoredLights.SetActive(lights);
        RegularLights.SetActive(!lights);

    }

    public void changeLights()
    {
        if (PlayerPrefs.GetInt("lights") == 0) PlayerPrefs.SetInt("lights", 1);
        else PlayerPrefs.SetInt("lights", 0);
        lights = !lights;
        setLights();

    }

    IEnumerator closeLoadingPanel()
    {
        yield return new WaitForSeconds(0.5f);
        loadingPanel.SetActive(false);
    }

    private void init()
    {
        bridgeLines = new List<GameObject>();
        dimensionX = PlayerPrefs.GetInt("dimensionX");
        dimensionY = PlayerPrefs.GetInt("dimensionY");
        dimensionZ = PlayerPrefs.GetInt("dimensionZ");

        // Creamos el grid de la dimension dada (es siempre un cubo), esto tiene que ir en awake para que el touch manager lo encuentre antes??
        grid = new Grid3D(dimensionX, dimensionY, dimensionZ);
    }

    public void Start()
    {
        int difficulty=PlayerPrefs.GetInt("dificulty");
        if(difficulty==4)
        {
            generateTutorial();
            IsBoardReady=true;
            StartCoroutine(closeLoadingPanel());
        }
        else if(CanGenerate(difficulty))
            StartCoroutine(GenerateUniqueBoard());
        else
            GenerationFailed("Configuración de dificultad o dimensiones no válida.");
    }
    private bool CanGenerate(int difficulty)
    {
        return difficulty>=1 && difficulty<=3 && (dimensionX==3 || dimensionX==4) && dimensionX==dimensionY && dimensionX==dimensionZ;
    }
    private bool MatchesDifficulty(int difficulty)
    {
        if(dimensionX==3) return difficulty==1 ? islandNum>=6 && islandNum<=9 : difficulty==2 ? islandNum>=12 && islandNum<=18 : islandNum>=23;
        return difficulty==1 ? islandNum>=15 && islandNum<=21 : difficulty==2 ? islandNum>=28 && islandNum<=38 : islandNum>=48;
    }
    private IEnumerator GenerateUniqueBoard()
    {
        if(generating) yield break;
        generating=true; IsBoardReady=false;
        if(loadingPanel!=null) loadingPanel.SetActive(true);
        if(retryGenerationButton!=null) retryGenerationButton.SetActive(false);
        if(returnToMenuButton!=null) returnToMenuButton.SetActive(true);
        SetGenerationMessage("Preparando tablero único…");
        yield return null; // Deja que Awake/Start y la UI terminen antes de buscar.
        int difficulty=PlayerPrefs.GetInt("dificulty");
        for(int attempt=1;attempt<=Mathf.Max(1,maxUniqueAttempts);attempt++)
        {
            init(); generatingCandidate=true; generate(); generatingCandidate=false;
            if(MatchesDifficulty(difficulty))
            {
                SetGenerationMessage("Verificando tablero único… intento " + attempt + "/" + maxUniqueAttempts);
                var nodes=candidateNodes; var edges=candidateEdges;
                int seed=UnityEngine.Random.Range(1,int.MaxValue), budget=Mathf.Max(1,uniquenessBudget);
                var token=cancellation.Token;
                Task<Hashi3DPuzzleBuilder.BuildResult> task=Task.Run(() => Hashi3DPuzzleBuilder.Build(nodes,edges,seed,budget,token));
                while(!task.IsCompleted) yield return null;
                if(task.IsFaulted) { Debug.LogException(task.Exception); GenerationFailed("No se pudo comprobar el tablero."); yield break; }
                if(task.IsCanceled) { GenerationFailed("Se canceló la generación."); yield break; }
                var built=task.Result;
                if(built!=null && built.proof.outcome==Hashi3DSolver.Outcome.Unique)
                {
                    VerifiedNodes=built.nodes; VerifiedSolution=built.proof;
                    ApplyVerifiedClues();
                    generating=false; IsBoardReady=true;
                    if(loadingPanel!=null) loadingPanel.SetActive(false);
                    yield break;
                }
            }
            RemoveCandidateIslands();
            if(attempt%10==0) SetGenerationMessage("Buscando tablero único… intento " + attempt + "/" + maxUniqueAttempts);
            yield return null; // Destroy se completa antes de crear las siguientes islas.
        }
        GenerationFailed("No se encontró un tablero único. Prueba de nuevo o vuelve al menú.");
    }
    private void SetGenerationMessage(string message)
    {
        if(generationMessage!=null) generationMessage.text=message;
        else Debug.Log(message);
    }
    private void GenerationFailed(string message)
    {
        generating=false; IsBoardReady=false; SetGenerationMessage(message);
        if(loadingPanel!=null) loadingPanel.SetActive(true);
        if(retryGenerationButton!=null) retryGenerationButton.SetActive(true);
        if(returnToMenuButton!=null) returnToMenuButton.SetActive(true);
    }
    public void RetryGeneration()
    {
        if(generating) return;
        if(!CanGenerate(PlayerPrefs.GetInt("dificulty"))) { GenerationFailed("Configuración no válida. Vuelve al menú."); return; }
        StartCoroutine(GenerateUniqueBoard());
    }
    public void ReturnFromGeneration() { Time.timeScale=1; SceneManager.LoadScene("NewStart",LoadSceneMode.Single); }
    private void OnDestroy() { if(cancellation!=null) { cancellation.Cancel(); cancellation.Dispose(); } }
    private void RemoveCandidateIslands()
    {
        var positions=PositionGrid.GetComponent<PositionGrid>();
        for(int x=0;x<dimensionX;x++) for(int y=0;y<dimensionY;y++) for(int z=0;z<dimensionZ;z++) positions.clearPosition(x,y,z);
    }
    private void ApplyVerifiedClues()
    {
        var positions=PositionGrid.GetComponent<PositionGrid>();
        foreach(var n in VerifiedNodes)
        {
            var p=n.position;
            grid.getIntersection(p.x,p.y,p.z).getIsland().setNeededBridges(n.clue);
            var island=positions.getPosition(p.x,p.y,p.z).transform.Find("Island(Clone)");
            if(island!=null) foreach(var label in island.GetComponentsInChildren<TextMeshPro>(true)) label.text=n.clue.ToString();
        }
        check();
    }

    public void addBridge(Bridge b)
    {
        bridgeList.Add(b);
    }

    public void addBridge(Island a, Island b, int axis)
    {
        Bridge bridge = new Bridge(axis, a, b, false);
        a.addBridge(bridge);
        b.addBridge(bridge);
        bridgeList.Add(bridge);
    }

    public List<Bridge> getBridgeList()
    {
        return bridgeList;
    }

    public Grid3D getGrid()
    {
        return grid;
    }

    public Island getIsland(int x, int y, int z)
    {
        return grid.getIntersection(x, y, z).getIsland();
    }

    private void generateWinTest()
    {
        bridgeList = new List<Bridge>();
        Bridge auxBridge;
        Island auxIslandA, auxIslandB;

        grid.getIntersection(0, 0, 0).placeIsland();
        PositionGrid.GetComponent<PositionGrid>().setIsland(0, 0, 0);

        grid.getIntersection(0, 0, 1).placeIsland();
        PositionGrid.GetComponent<PositionGrid>().setIsland(0, 0, 1);

        auxIslandA = grid.getIntersection(0, 0, 0).getIsland();
        auxIslandB = grid.getIntersection(0, 0, 1).getIsland();
        auxBridge = new Bridge(2, auxIslandA, auxIslandB, false);

        bridgeList.Add(auxBridge);
        auxIslandA.addBridge(auxBridge);
        auxIslandB.addBridge(auxBridge);

        printAllBridges();
        calculateNeededBridges();
        unprintAllBridges();
        deleteAllBridges();
    }

    public void generateTutorial()
    {
        bridgeList = new List<Bridge>();
        Bridge auxBridge;
        Island auxIslandA, auxIslandB;

        grid.getIntersection(0, 0, 0).placeIsland();
        PositionGrid.GetComponent<PositionGrid>().setIsland(0, 0, 0);

        grid.getIntersection(0, 0, 1).placeIsland();
        PositionGrid.GetComponent<PositionGrid>().setIsland(0, 0, 1);

        grid.getIntersection(0, 0, 2).placeIsland();
        PositionGrid.GetComponent<PositionGrid>().setIsland(0, 0, 2);

        grid.getIntersection(0, 2, 0).placeIsland();
        PositionGrid.GetComponent<PositionGrid>().setIsland(0, 2, 0);

        grid.getIntersection(1, 0, 1).placeIsland();
        PositionGrid.GetComponent<PositionGrid>().setIsland(1, 0, 1);

        auxIslandA = grid.getIntersection(0, 0, 0).getIsland();
        auxIslandB = grid.getIntersection(0, 0, 1).getIsland();
        auxBridge = new Bridge(2, auxIslandA, auxIslandB, false);

        bridgeList.Add(auxBridge);
        auxIslandA.addBridge(auxBridge);
        auxIslandB.addBridge(auxBridge);

        auxIslandA = grid.getIntersection(0, 0, 1).getIsland();
        auxIslandB = grid.getIntersection(0, 0, 2).getIsland();
        auxBridge = new Bridge(2, auxIslandA, auxIslandB, false);

        bridgeList.Add(auxBridge);
        auxIslandA.addBridge(auxBridge);
        auxIslandB.addBridge(auxBridge);

        auxIslandA = grid.getIntersection(0, 0, 1).getIsland();
        auxIslandB = grid.getIntersection(1, 0, 1).getIsland();
        auxBridge = new Bridge(1, auxIslandA, auxIslandB, true);

        bridgeList.Add(auxBridge);
        auxIslandA.addBridge(auxBridge);
        auxIslandB.addBridge(auxBridge);

        auxIslandA = grid.getIntersection(0, 2, 0).getIsland();
        auxIslandB = grid.getIntersection(0, 0, 0).getIsland();
        auxBridge = new Bridge(2, auxIslandA, auxIslandB, false);

        bridgeList.Add(auxBridge);
        auxIslandA.addBridge(auxBridge);
        auxIslandB.addBridge(auxBridge);

        printAllBridges();
        calculateNeededBridges();
        unprintAllBridges();
        deleteAllBridges();
    }

    public void generate()
    {
        // Island num init
        islandNum = 1;

        // Inicializamos la lista de bridges
        bridgeList = new List<Bridge>();

        // Elegimos una interseccion al azar y creamos a partir de ahi un camino conexo aleatorio
        int rX = Random.Range(0, dimensionX), rY = Random.Range(0, dimensionY), rZ = Random.Range(0, dimensionZ);


        grid.getIntersection(rX, rY, rZ).placeIsland();
        PositionGrid.GetComponent<PositionGrid>().setIsland(rX, rY, rZ);

        generateNewFromIntersection(rX, rY, rZ);


        // Elegimos una interseccion que contenga una isla creada en el camino anterior para generar un nuevo camino a partir de esa isla (deberiamos repetir este paso? cuantas veces? De momento se ejecuta una sola vez)
        while (true)
        {
            rX = Random.Range(0, dimensionX); rY = Random.Range(0, dimensionY); rZ = Random.Range(0, dimensionZ);
            if (grid.getIntersection(rX, rY, rZ).hasIsland()) break;
        }


        generateNewFromIntersection(rX, rY, rZ);


        if (PlayerPrefs.GetInt("dificulty") == 3)
        {
            while (true)
            {
                rX = Random.Range(0, dimensionX); rY = Random.Range(0, dimensionY); rZ = Random.Range(0, dimensionZ);
                if (grid.getIntersection(rX, rY, rZ).hasIsland()) break;
            }


            generateNewFromIntersection(rX, rY, rZ);


            if (PlayerPrefs.GetInt("dimensionX") == 4)
            {
                while (true)
                {
                    rX = Random.Range(0, dimensionX); rY = Random.Range(0, dimensionY); rZ = Random.Range(0, dimensionZ);
                    if (grid.getIntersection(rX, rY, rZ).hasIsland()) break;
                }


                generateNewFromIntersection(rX, rY, rZ);

            }
        }

        // Generar puentes dobles
        // Este paso lo he introducido en la propia generacion, hay un 50% de que los puentes creados sean dobles

        // Partimos de un grafo conectado y maximal, con puentes dobles.
        // Después se reducen conexiones solo si se conserva la unicidad.
        if (generatingCandidate) CompleteCandidateGraph();

        // Print bridges
        printAllBridges();


        // Echar cuentas

        calculateNeededBridges();
        if (generatingCandidate) CaptureCandidate();

        // Borar todos los puentes

        deleteAllBridges();

    }


    private struct CandidatePair { public Vector3Int a,b; public int axis; }
    private void CompleteCandidateGraph()
    {
        foreach(var b in bridgeList) b.setDoble(true);
        var pairs=new List<CandidatePair>();
        for(int x=0;x<dimensionX;x++) for(int y=0;y<dimensionY;y++) for(int z=0;z<dimensionZ;z++)
        {
            var a=new Vector3Int(x,y,z);
            if(!grid.getIntersection(x,y,z).hasIsland()) continue;
            for(int axis=1;axis<=3;axis++)
            {
                var step=axis==1 ? Vector3Int.right : axis==2 ? Vector3Int.up : new Vector3Int(0,0,1);
                var p=a+step;
                while(p.x<dimensionX && p.y<dimensionY && p.z<dimensionZ)
                {
                    if(grid.getIntersection(p.x,p.y,p.z).hasIsland()) { pairs.Add(new CandidatePair { a=a,b=p,axis=axis }); break; }
                    p+=step;
                }
            }
        }
        for(int i=pairs.Count-1;i>0;i--) { int j=UnityEngine.Random.Range(0,i+1); var t=pairs[i]; pairs[i]=pairs[j]; pairs[j]=t; }
        foreach(var pair in pairs)
        {
            var a=getIsland(pair.a.x,pair.a.y,pair.a.z); var b=getIsland(pair.b.x,pair.b.y,pair.b.z);
            bool exists=false;
            foreach(var edge in bridgeList) if((edge.getA()==a && edge.getB()==b)||(edge.getA()==b && edge.getB()==a)) { exists=true; break; }
            if(exists) continue;
            var step=pair.axis==1 ? Vector3Int.right : pair.axis==2 ? Vector3Int.up : new Vector3Int(0,0,1);
            bool free=true;
            for(var p=pair.a+step;p!=pair.b;p+=step) if(!grid.getIntersection(p.x,p.y,p.z).isEmptY()) { free=false; break; }
            if(!free) continue;
            for(var p=pair.a+step;p!=pair.b;p+=step) grid.getIntersection(p.x,p.y,p.z).setBridged(true);
            var bridge=new Bridge(pair.axis,a,b,true); a.addBridge(bridge); b.addBridge(bridge); bridgeList.Add(bridge);
        }
    }
    private void CaptureCandidate()
    {
        candidateNodes=new List<Hashi3DSolver.Node>(); candidateEdges=new List<Hashi3DSolver.Edge>();
        var indexes=new Dictionary<Island,int>();
        for(int x=0;x<dimensionX;x++) for(int y=0;y<dimensionY;y++) for(int z=0;z<dimensionZ;z++)
        {
            var intersection=grid.getIntersection(x,y,z); if(!intersection.hasIsland()) continue;
            var island=intersection.getIsland(); indexes.Add(island,candidateNodes.Count);
            candidateNodes.Add(new Hashi3DSolver.Node { position=new Vector3Int(x,y,z), clue=island.getNeededBridges() });
        }
        foreach(var b in bridgeList) candidateEdges.Add(new Hashi3DSolver.Edge(indexes[b.getA()],indexes[b.getB()],b.getAxis(),b.isDoble()?2:1));
    }

    private void generateNewFromIntersection(int rX, int rY, int rZ)
    {
        grid.getIntersection(rX, rY, rZ);

        int direction; // shufflear el array e ir sacando de ahi los numeros? Creo que no

        int aux, length = 0, maxPossibleLength = 0, bridges, failed = 0, maxFailed;

        switch (PlayerPrefs.GetInt("dificulty"))
        {
            case 1:
                maxFailed = 2;
                break;
            case 2:
                maxFailed = 7;
                break;
            case 3:
                maxFailed = 15;
                break;
            default:
                Debug.LogError("Wrong difficulty sent (PlayerPrefs)");
                maxFailed = 10;
                break;
        }

        bool doble;

        Island a, b;
        Bridge auxBridge;

        while (failed < maxFailed)
        {


            bridges = Random.Range(1, 3);
            doble = bridges > 1 ? true : false;
            direction = Random.Range(0, 6);

            // +x
            if (direction == 0)
            {
                aux = rX;
                maxPossibleLength = 0;
                //calculate max possible distance
                while (aux + 1 < dimensionX)
                {
                    if (grid.getIntersection(aux + 1, rY, rZ).isEmptY())
                    {
                        aux++;
                        maxPossibleLength++;
                    }
                    else break;
                }

                //random distance
                if (maxPossibleLength >= 1)
                {
                    aux = 1;
                    length = Random.Range(1, maxPossibleLength + 1);

                    grid.getIntersection(rX + length, rY, rZ).placeIsland();
                    PositionGrid.GetComponent<PositionGrid>().setIsland(rX + length, rY, rZ);
                    islandNum++;

                    a = grid.getIntersection(rX, rY, rZ).getIsland();
                    b = grid.getIntersection(rX + length, rY, rZ).getIsland();

                    auxBridge = new Bridge(1, a, b, doble);

                    bridgeList.Add(auxBridge);
                    a.addBridge(auxBridge);
                    b.addBridge(auxBridge);

                    do
                    {
                        grid.getIntersection(rX + aux, rY, rZ).setBridged(true);
                        aux++;
                    }
                    while (aux < length);
                    failed = 0;
                    rX = rX + length;
                }
                else
                {
                    failed++;
                }
            }

            // -x
            if (direction == 1)
            {
                aux = rX;
                maxPossibleLength = 0;
                //calculate max possible distance
                while (aux - 1 >= 0)
                {
                    if (grid.getIntersection(aux - 1, rY, rZ).isEmptY())
                    {
                        aux--;
                        maxPossibleLength++;
                    }
                    else break;
                }

                //random distance
                if (maxPossibleLength >= 1)
                {
                    aux = 1;
                    length = Random.Range(1, maxPossibleLength + 1);

                    grid.getIntersection(rX - length, rY, rZ).placeIsland();
                    PositionGrid.GetComponent<PositionGrid>().setIsland(rX - length, rY, rZ);
                    islandNum++;

                    a = grid.getIntersection(rX, rY, rZ).getIsland();
                    b = grid.getIntersection(rX - length, rY, rZ).getIsland();

                    auxBridge = new Bridge(1, a, b, doble);

                    bridgeList.Add(auxBridge);
                    a.addBridge(auxBridge);
                    b.addBridge(auxBridge);

                    do
                    {
                        grid.getIntersection(rX - aux, rY, rZ).setBridged(true);
                        aux++;
                    }
                    while (aux < length);
                    failed = 0;
                    rX = rX - length;
                }
                else
                {
                    failed++;
                }
            }

            // +y
            if (direction == 2)
            {
                aux = rY;
                maxPossibleLength = 0;
                //calculate max possible distance
                while (aux + 1 < dimensionY)
                {
                    if (grid.getIntersection(rX, aux + 1, rZ).isEmptY())
                    {
                        aux++;
                        maxPossibleLength++;
                    }
                    else break;
                }

                //random distance
                if (maxPossibleLength >= 1)
                {
                    aux = 1;
                    length = Random.Range(1, maxPossibleLength + 1);

                    grid.getIntersection(rX, rY + length, rZ).placeIsland();
                    PositionGrid.GetComponent<PositionGrid>().setIsland(rX, rY + length, rZ);
                    islandNum++;

                    a = grid.getIntersection(rX, rY, rZ).getIsland();
                    b = grid.getIntersection(rX, rY + length, rZ).getIsland();

                    auxBridge = new Bridge(2, a, b, doble);

                    bridgeList.Add(auxBridge);
                    a.addBridge(auxBridge);
                    b.addBridge(auxBridge);

                    do
                    {
                        grid.getIntersection(rX, rY + aux, rZ).setBridged(true);
                        aux++;
                    }
                    while (aux < length);
                    failed = 0;
                    rY = rY + length;
                }
                else
                {
                    failed++;
                }
            }

            // -y
            if (direction == 3)
            {
                aux = rY;
                maxPossibleLength = 0;
                //calculate max possible distance
                while (aux - 1 >= 0)
                {
                    if (grid.getIntersection(rX, aux - 1, rZ).isEmptY())
                    {
                        aux--;
                        maxPossibleLength++;
                    }
                    else break;
                }

                //random distance
                if (maxPossibleLength >= 1)
                {
                    aux = 1;
                    length = Random.Range(1, maxPossibleLength + 1);

                    grid.getIntersection(rX, rY - length, rZ).placeIsland();
                    PositionGrid.GetComponent<PositionGrid>().setIsland(rX, rY - length, rZ);
                    islandNum++;

                    a = grid.getIntersection(rX, rY, rZ).getIsland();
                    b = grid.getIntersection(rX, rY - length, rZ).getIsland();

                    auxBridge = new Bridge(2, a, b, doble);

                    bridgeList.Add(auxBridge);
                    a.addBridge(auxBridge);
                    b.addBridge(auxBridge);

                    do
                    {
                        grid.getIntersection(rX, rY - aux, rZ).setBridged(true);
                        aux++;
                    }
                    while (aux < length);
                    failed = 0;
                    rY = rY - length;
                }
                else
                {
                    failed++;
                }
            }

            // +z
            if (direction == 4)
            {
                aux = rZ;
                maxPossibleLength = 0;
                //calculate max possible distance
                while (aux + 1 < dimensionZ)
                {
                    if (grid.getIntersection(rX, rY, aux + 1).isEmptY())
                    {
                        aux++;
                        maxPossibleLength++;
                    }
                    else break;
                }

                //random distance
                if (maxPossibleLength >= 1)
                {
                    aux = 1;
                    length = Random.Range(1, maxPossibleLength + 1);

                    grid.getIntersection(rX, rY, rZ + length).placeIsland();
                    PositionGrid.GetComponent<PositionGrid>().setIsland(rX, rY, rZ + length);
                    islandNum++;

                    a = grid.getIntersection(rX, rY, rZ).getIsland();
                    b = grid.getIntersection(rX, rY, rZ + length).getIsland();

                    auxBridge = new Bridge(3, a, b, doble);

                    bridgeList.Add(auxBridge);
                    a.addBridge(auxBridge);
                    b.addBridge(auxBridge);

                    do
                    {
                        grid.getIntersection(rX, rY, rZ + aux).setBridged(true);
                        aux++;
                    }
                    while (aux < length);
                    failed = 0;
                    rZ = rZ + length;
                }
                else
                {
                    failed++;
                }
            }

            // -z
            if (direction == 5)
            {
                aux = rZ;
                maxPossibleLength = 0;
                //calculate max possible distance
                while (aux - 1 >= 0)
                {
                    if (grid.getIntersection(rX, rY, aux - 1).isEmptY())
                    {
                        aux--;
                        maxPossibleLength++;
                    }
                    else break;
                }

                //random distance
                if (maxPossibleLength >= 1)
                {
                    aux = 1;
                    length = Random.Range(1, maxPossibleLength + 1);

                    grid.getIntersection(rX, rY, rZ - length).placeIsland();
                    PositionGrid.GetComponent<PositionGrid>().setIsland(rX, rY, rZ - length);
                    islandNum++;

                    a = grid.getIntersection(rX, rY, rZ).getIsland();
                    b = grid.getIntersection(rX, rY, rZ - length).getIsland();

                    auxBridge = new Bridge(3, a, b, doble);

                    bridgeList.Add(auxBridge);
                    a.addBridge(auxBridge);
                    b.addBridge(auxBridge);

                    do
                    {
                        grid.getIntersection(rX, rY, rZ - aux).setBridged(true);
                        aux++;
                    }
                    while (aux < length);
                    failed = 0;
                    rZ = rZ - length;
                }
                else
                {
                    failed++;
                }
            }
        }
    }


    public void calculateNeededBridges()
    {
        int count;
        for (int i = 0; i < dimensionX; i++)
        {
            for (int j = 0; j < dimensionY; j++)
            {
                for (int k = 0; k < dimensionZ; k++)
                {

                    if (grid.getIntersection(i, j, k).hasIsland())
                    {
                        Island island = grid.getIntersection(i, j, k).getIsland();
                        count = island.getCount();
                        island.setNeededBridges(count);
                        foreach (Transform child in GameObject.Find("PositionGrid").GetComponent<PositionGrid>().getPosition(i, j, k).transform)
                        {
                            foreach (Transform child2 in child)
                            {
                                child2.gameObject.GetComponent<TextMeshPro>().text = "" + count;
                            }
                        }
                    }
                }
            }
        }
    }

    public void printAllBridges()
    {
        bridgeLines = new List<GameObject>();
        Vector3 A, B;
        int aux = 0;
        foreach (Bridge b in bridgeList)
        {
            bridgeLines.Add(Instantiate(line, BridgeLines.transform));
            A = GameObject.Find("PositionGrid").GetComponent<PositionGrid>().getPosition(b.getA().getIntersection().getCoordinates()).transform.position;
            B = GameObject.Find("PositionGrid").GetComponent<PositionGrid>().getPosition(b.getB().getIntersection().getCoordinates()).transform.position;
            if (b.isDoble())
            {
                if (b.getAxis() == 1) //x
                {
                    A.z += 0.2f;
                    B.z += 0.2f;
                    bridgeLines[aux].GetComponent<LineRenderer>().SetPosition(0, A);
                    bridgeLines[aux].GetComponent<LineRenderer>().SetPosition(1, B);
                    aux++;
                    bridgeLines.Add(Instantiate(line, BridgeLines.transform));
                    A.z -= 0.4f;
                    B.z -= 0.4f;
                    bridgeLines[aux].GetComponent<LineRenderer>().SetPosition(0, A);
                    bridgeLines[aux].GetComponent<LineRenderer>().SetPosition(1, B);
                }
                else if (b.getAxis() == 2) //y
                {
                    A.x += 0.2f;
                    B.x += 0.2f;
                    bridgeLines[aux].GetComponent<LineRenderer>().SetPosition(0, A);
                    bridgeLines[aux].GetComponent<LineRenderer>().SetPosition(1, B);
                    aux++;
                    bridgeLines.Add(Instantiate(line, BridgeLines.transform));
                    A.x -= 0.4f;
                    B.x -= 0.4f;
                    bridgeLines[aux].GetComponent<LineRenderer>().SetPosition(0, A);
                    bridgeLines[aux].GetComponent<LineRenderer>().SetPosition(1, B);
                }
                else if (b.getAxis() == 3) //z
                {
                    A.x += 0.2f;
                    B.x += 0.2f;
                    bridgeLines[aux].GetComponent<LineRenderer>().SetPosition(0, A);
                    bridgeLines[aux].GetComponent<LineRenderer>().SetPosition(1, B);
                    aux++;
                    bridgeLines.Add(Instantiate(line, BridgeLines.transform));
                    A.x -= 0.4f;
                    B.x -= 0.4f;
                    bridgeLines[aux].GetComponent<LineRenderer>().SetPosition(0, A);
                    bridgeLines[aux].GetComponent<LineRenderer>().SetPosition(1, B);
                }
                else
                {
                    Debug.LogError("No axis bridge");
                }
            }
            else
            {
                bridgeLines[aux].GetComponent<LineRenderer>().SetPosition(0, A);
                bridgeLines[aux].GetComponent<LineRenderer>().SetPosition(1, B);
            }
            if (features != null)
            {
                // En un puente doble hay dos líneas; ambas reciben el mismo estilo.
                features.StyleBridge(b, bridgeLines[aux]);
                if (b.isDoble()) features.StyleBridge(b, bridgeLines[aux - 1]);
            }
            aux++;
        }
        if (features != null) features.AfterBridgeRedraw();
    }

    public void unprintAllBridges()
    {
        foreach (GameObject g in bridgeLines)
        {
            Destroy(g);
        }
    }

    public void deleteAllBridges()
    {
        for (int i = 0; i < dimensionX; i++)
        {
            for (int j = 0; j < dimensionY; j++)
            {
                for (int k = 0; k < dimensionZ; k++)
                {
                    Intersection intersection = grid.getIntersection(i, j, k);
                    intersection.setBridged(false);
                    if (intersection.hasIsland()) intersection.getIsland().clearBridges();
                }
            }
        }
        bridgeList = new List<Bridge>();
        foreach (GameObject g in bridgeLines)
        {
            Destroy(g);
        }
        check();
    }

    public void setDobleBridge(int index)
    {
        bridgeList[index].setDoble(true);
    }

    public void deleteBridge(int index)
    {
        bridgeList.RemoveAt(index);
    }

    public void updateBridges()
    {
        unprintAllBridges();
        printAllBridges();
    }

    public Material Incomplete, Complete, TooMuch;

    private bool victoryRecorded;

    public void check()
    {
        Intersection intersection;
        Island island;
        int neededBridges, actualBridges;
        bool victory = true;
        GameObject IslandClone;
        for (int i = 0; i < dimensionX; i++)
        {
            for (int j = 0; j < dimensionY; j++)
            {
                for (int k = 0; k < dimensionZ; k++)
                {
                    intersection = grid.getIntersection(i, j, k);
                    if (intersection.hasIsland())
                    {
                        island = intersection.getIsland();
                        actualBridges = island.getCount();
                        neededBridges = island.getNeededBridges();
                        if (actualBridges > neededBridges)
                        {
                            // Too much
                            victory = false;
                            IslandClone = GameObject.Find("PositionGrid/" + intersection.getCoordinates() + "/Island(Clone)");
                            IslandClone.GetComponent<MeshRenderer>().material = TooMuch;
                        }
                        else if (actualBridges == neededBridges)
                        {
                            // Complete
                            IslandClone = GameObject.Find("PositionGrid/" + intersection.getCoordinates() + "/Island(Clone)");
                            IslandClone.GetComponent<MeshRenderer>().material = Complete;
                        }
                        else
                        {
                            // Uncomplete
                            victory = false;
                            IslandClone = GameObject.Find("PositionGrid/" + intersection.getCoordinates() + "/Island(Clone)");
                            IslandClone.GetComponent<MeshRenderer>().material = Incomplete;
                        }
                        if (features != null) features.StyleIsland(IslandClone, actualBridges, neededBridges);
                    }
                }
            }
        }
        if (victory && !generatingCandidate && !victoryRecorded)
        {
            // Hay que checkear si estan interconectados todos los puentes
            if (interconnectedBridges())
            {
                VictoryPanel.SetActive(true);
                Time.timeScale = 0;
                int time = GameObject.Find("Canvas/TimeCounter").GetComponent<TimeCount>().getTimeInSeconds();
                victoryRecorded = true;
                int difficulty = PlayerPrefs.GetInt("dificulty");
                int size = PlayerPrefs.GetInt("dimensionX");
                // El tutorial (dificultad 4) no entra en la clasificación.
                if (difficulty >= 1 && difficulty <= 3 && (size == 3 || size == 4))
                {
                    bool record = Hashi3DRecords.RecordVictory(difficulty, size, time);
                    if (record && NewRecord != null) NewRecord.SetActive(true);
                }

                GameObject.Find("TouchManager").SetActive(false);
            }
            else
            {
                StartCoroutine(showNotInterconnectedWarning());
            }
        }
    }

    IEnumerator showNotInterconnectedWarning()
    {
        notInterconnectedWarning.gameObject.SetActive(true);
        yield return new WaitForSeconds(5);
        notInterconnectedWarning.gameObject.SetActive(false);
    }

    private void unvisitIslands()
    {
        for (int i = 0; i < dimensionX; i++)
        {
            for (int j = 0; j < dimensionY; j++)
            {
                for (int k = 0; k < dimensionZ; k++)
                {
                    if (grid.getIntersection(i, j, k).hasIsland()) grid.getIntersection(i, j, k).getIsland().setVisited(false);
                }
            }
        }
    }

    private bool interconnectedBridges()
    {
        unvisitIslands();
        int rX, rY, rZ;
        // Elegimos una interseccion que contenga una isla creada en el camino anterior para generar un nuevo camino a partir de esa isla (deberiamos repetir este paso? cuantas veces? De momento se ejecuta una sola vez)
        while (true)
        {
            rX = Random.Range(0, dimensionX); rY = Random.Range(0, dimensionY); rZ = Random.Range(0, dimensionZ);
            if (grid.getIntersection(rX, rY, rZ).hasIsland()) break;
        }
        dfsVisited(grid.getIntersection(rX, rY, rZ).getIsland());

        return checkIfFullyConnected();
    }

    private void dfsVisited(Island island)
    {
        island.setVisited(true);
        foreach (Bridge b in island.getBridgeList())
        {
            if (b.getA().getIntersection().getCoordinates().Equals(island.getIntersection().getCoordinates()))
            {
                if (!b.getB().isVisited())
                {
                    dfsVisited(b.getB());
                }

            }
            else
            {
                if (!b.getA().isVisited())
                {
                    dfsVisited(b.getA());
                }

            }
        }
    }

    private bool checkIfFullyConnected()
    {
        bool result = true;
        for (int i = 0; i < dimensionX; i++)
        {
            for (int j = 0; j < dimensionY; j++)
            {
                for (int k = 0; k < dimensionZ; k++)
                {
                    if (grid.getIntersection(i, j, k).hasIsland())
                    {
                        if (!grid.getIntersection(i, j, k).getIsland().isVisited())
                        {
                            result = false;
                        }

                    }

                }
            }
        }
        return result;
    }

}
