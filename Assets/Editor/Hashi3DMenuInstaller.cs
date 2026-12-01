#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

// Construye objetos UI normales de Unity en la escena (no en tiempo de juego).
// Se ejecuta una vez desde el menú Herramientas con NewStart abierta.
public static class Hashi3DMenuInstaller
{
    private static Font font;
    private static readonly Color buttonColor = new Color(.08f, .29f, .42f, 1f);
    private static readonly Color panelColor = new Color(.08f, .25f, .36f, .94f);
    private static readonly Color textColor = Color.white;

    [MenuItem("Herramientas/Hashi 3D/Preparar nuevo menu NewStart")]
    public static void Install()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        { EditorUtility.DisplayDialog("Hashi 3D", "Sal del modo Play antes de preparar el menú.", "Aceptar"); return; }
        var scene = EditorSceneManager.GetActiveScene();
        if (scene.path != "Assets/Scenes/NewStart.unity")
        { EditorUtility.DisplayDialog("Hashi 3D", "Abre Assets/Scenes/NewStart.unity y vuelve a ejecutar esta opción.", "Aceptar"); return; }
        Canvas canvas = Object.FindObjectOfType<Canvas>();
        if (canvas == null)
        { EditorUtility.DisplayDialog("Hashi 3D", "No se encontró el Canvas original de NewStart.", "Aceptar"); return; }
        if (canvas.transform.Find("MenuHashi3D") != null)
        { EditorUtility.DisplayDialog("Hashi 3D", "El nuevo menú ya está instalado. No se han hecho cambios.", "Aceptar"); return; }
        if (!EditorUtility.DisplayDialog("Preparar menú Hashi 3D",
            "Se conservarán los controles antiguos desactivados y se añadirá el menú nuevo. Haz antes una copia del proyecto. ¿Continuar?", "Continuar", "Cancelar")) return;

        Transform originalTitle = canvas.transform.Find("Text");
        Text originalText = originalTitle == null ? null : originalTitle.GetComponent<Text>();
        font = originalText != null && originalText.font != null ? originalText.font : Resources.GetBuiltinResource<Font>("Arial.ttf");
        string[] oldNames = { "Text", "Select Stuff", "Victories", "VictoriesText", "Record", "RecordText", "Play", "Tutorial", "SALIR" };
        foreach (string name in oldNames)
        {
            Transform old = canvas.transform.Find(name);
            if (old != null) { Undo.RecordObject(old.gameObject, "Ocultar menú anterior"); old.gameObject.SetActive(false); }
        }
        RecordSetter[] oldRecords = Object.FindObjectsOfType<RecordSetter>();
        foreach (var old in oldRecords) { Undo.RecordObject(old, "Desactivar visualización anterior"); old.enabled = false; }

        GameObject root = NewRect("MenuHashi3D", canvas.transform, 0, 0, 1, 1);
        Undo.RegisterCreatedObjectUndo(root, "Crear menú Hashi 3D");
        root.AddComponent<Hashi3DSafeAreaMenu>();
        var menu = root.AddComponent<Hashi3DMenu>();
        var actions = root.AddComponent<UIButtons>();
        menu.gameActions = actions;

        var main = NewRect("PanelPrincipal", root.transform, .04f, .03f, .96f, .97f);
        var play = NewRect("PanelPartida", root.transform, .04f, .03f, .96f, .97f);
        var records = NewRect("PanelRecords", root.transform, .04f, .03f, .96f, .97f);
        menu.mainPanel = main; menu.playPanel = play; menu.recordsPanel = records;

        Label("Titulo", main.transform, "HASHI 3D · PUENTES", .05f, .80f, .95f, .97f, 56, TextAnchor.MiddleCenter);
        ButtonUI("Jugar", main.transform, "JUGAR", .24f, .61f, .76f, .75f, menu.ShowPlay);
        ButtonUI("Records", main.transform, "RÉCORDS", .24f, .44f, .76f, .58f, menu.ShowRecords);
        ButtonUI("Tutorial", main.transform, "TUTORIAL", .24f, .27f, .76f, .41f, menu.Tutorial);
        ButtonUI("Salir", main.transform, "SALIR", .24f, .10f, .76f, .24f, menu.Quit);

        AddPanel(play);
        Label("Titulo", play.transform, "NUEVA PARTIDA", .04f, .84f, .96f, .97f, 48, TextAnchor.MiddleCenter);
        Label("Dificultad", play.transform, "DIFICULTAD", .05f, .71f, .95f, .82f, 35, TextAnchor.MiddleCenter);
        var difficultyGroup = play.AddComponent<ToggleGroup>();
        actions.a = ToggleUI("Facil", play.transform, "FÁCIL", .04f, .57f, .34f, .70f, difficultyGroup);
        actions.b = ToggleUI("Medio", play.transform, "MEDIO", .35f, .57f, .65f, .70f, difficultyGroup);
        actions.c = ToggleUI("Dificil", play.transform, "DIFÍCIL", .66f, .57f, .96f, .70f, difficultyGroup);
        actions.a.isOn = true;
        Label("Tamano", play.transform, "TAMAÑO DEL TABLERO", .05f, .44f, .95f, .56f, 35, TextAnchor.MiddleCenter);
        var sizeGroupObject = NewRect("GrupoTamano", play.transform, 0, 0, 1, 1);
        var sizeGroup = sizeGroupObject.AddComponent<ToggleGroup>();
        actions.x = ToggleUI("Normal", sizeGroupObject.transform, "NORMAL", .13f, .30f, .49f, .43f, sizeGroup);
        actions.y = ToggleUI("Grande", sizeGroupObject.transform, "GRANDE", .52f, .30f, .88f, .43f, sizeGroup);
        actions.x.isOn = true;
        ButtonUI("Volver", play.transform, "VOLVER", .06f, .07f, .46f, .23f, menu.ShowMain);
        ButtonUI("Comenzar", play.transform, "COMENZAR", .54f, .07f, .94f, .23f, menu.Play);

        AddPanel(records);
        Label("Titulo", records.transform, "RÉCORDS", .05f, .87f, .95f, .98f, 48, TextAnchor.MiddleCenter);
        ButtonUI("TamanoNormal", records.transform, "NORMAL", .06f, .73f, .37f, .84f, menu.NormalRecords);
        menu.sizeCaption = Label("TamanoActual", records.transform, "NORMAL · 3×3×3", .38f, .73f, .62f, .84f, 27, TextAnchor.MiddleCenter);
        ButtonUI("TamanoGrande", records.transform, "GRANDE", .63f, .73f, .94f, .84f, menu.LargeRecords);
        menu.easyColumn = Label("MarcasFacil", records.transform, "", .02f, .22f, .34f, .70f, 32, TextAnchor.UpperCenter);
        menu.mediumColumn = Label("MarcasMedio", records.transform, "", .34f, .22f, .66f, .70f, 32, TextAnchor.UpperCenter);
        menu.hardColumn = Label("MarcasDificil", records.transform, "", .66f, .22f, .98f, .70f, 32, TextAnchor.UpperCenter);
        ButtonUI("Volver", records.transform, "VOLVER", .27f, .04f, .73f, .18f, menu.ShowMain);
        play.SetActive(false);
        records.SetActive(false);
        EditorSceneManager.MarkSceneDirty(scene);
        Selection.activeGameObject = root;
        EditorUtility.DisplayDialog("Menú preparado", "Se han creado paneles editables en el Canvas. Guarda la escena (Ctrl/Cmd+S) y prueba en Play en vertical y horizontal.", "Aceptar");
    }

    private static GameObject NewRect(string name, Transform parent, float left, float bottom, float right, float top)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.layer = 5;
        var rt = (RectTransform)go.transform;
        rt.SetParent(parent, false);
        rt.anchorMin = new Vector2(left, bottom); rt.anchorMax = new Vector2(right, top);
        rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;
        rt.localScale = Vector3.one;
        return go;
    }
    private static void AddPanel(GameObject go)
    {
        Image image = go.AddComponent<Image>(); image.color = panelColor; image.raycastTarget = true;
    }
    private static Text Label(string name, Transform parent, string text, float l, float b, float r, float t, int maxFont, TextAnchor alignment)
    {
        var go = NewRect(name, parent, l, b, r, t);
        var label = go.AddComponent<Text>(); label.font = font; label.text = text; label.color = textColor;
        label.alignment = alignment; label.raycastTarget = false; label.supportRichText = false;
        label.resizeTextForBestFit = true; label.resizeTextMinSize = 8; label.resizeTextMaxSize = maxFont;
        label.horizontalOverflow = HorizontalWrapMode.Wrap; label.verticalOverflow = VerticalWrapMode.Truncate;
        return label;
    }
    private static Button ButtonUI(string name, Transform parent, string text, float l, float b, float r, float t, UnityAction action)
    {
        var go = NewRect(name, parent, l, b, r, t);
        var image = go.AddComponent<Image>(); image.color = buttonColor;
        var button = go.AddComponent<Button>(); button.targetGraphic = image;
        Label("Texto", go.transform, text, .04f, .05f, .96f, .95f, 38, TextAnchor.MiddleCenter);
        UnityEventTools.AddPersistentListener(button.onClick, action);
        return button;
    }
    private static Toggle ToggleUI(string name, Transform parent, string text, float l, float b, float r, float t, ToggleGroup group)
    {
        var go = NewRect(name, parent, l, b, r, t);
        // Toda la fila, incluido el texto, debe responder al toque.
        var hitArea = go.AddComponent<Image>(); hitArea.color = new Color(1f, 1f, 1f, 0f); hitArea.raycastTarget = true;
        var bg = NewRect("Casilla", go.transform, .03f, .22f, .25f, .78f).AddComponent<Image>();
        bg.color = new Color(.8f, .9f, .94f, 1f);
        var tick = NewRect("Marca", bg.transform, .18f, .18f, .82f, .82f).AddComponent<Image>();
        tick.color = new Color(.1f, .45f, .65f, 1f); tick.raycastTarget = false;
        Label("Texto", go.transform, text, .29f, 0f, 1f, 1f, 32, TextAnchor.MiddleLeft);
        Toggle toggle = go.AddComponent<Toggle>(); toggle.targetGraphic = bg; toggle.graphic = tick;
        toggle.isOn = false; toggle.group = group;
        return toggle;
    }
}
#endif
