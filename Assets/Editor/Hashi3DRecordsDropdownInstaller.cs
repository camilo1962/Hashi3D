#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

// Ajusta el panel creado con la versión anterior; la escena queda editable.
public static class Hashi3DRecordsDropdownInstaller
{
    [MenuItem("Herramientas/Hashi 3D/Records con desplegable")]
    public static void Install()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        { EditorUtility.DisplayDialog("Hashi 3D", "Sal del modo Play y vuelve a intentarlo.", "Aceptar"); return; }
        var scene = EditorSceneManager.GetActiveScene();
        if (scene.path != "Assets/Scenes/NewStart.unity")
        { EditorUtility.DisplayDialog("Hashi 3D", "Abre la escena Assets/Scenes/NewStart.unity.", "Aceptar"); return; }
        var menu = Object.FindObjectOfType<Hashi3DMenu>();
        if (menu == null || menu.recordsPanel == null || menu.easyColumn == null || menu.mediumColumn == null || menu.hardColumn == null)
        { EditorUtility.DisplayDialog("Hashi 3D", "No se encontró el menú de récords anterior con todas sus referencias. No se ha realizado ningún cambio.", "Aceptar"); return; }
        GameObject panel = menu.recordsPanel;
        if (panel.GetComponent<Hashi3DRecordsDropdown>() != null || panel.transform.Find("DificultadDropdown") != null)
        { EditorUtility.DisplayDialog("Hashi 3D", "El desplegable ya existe. No se ha modificado la escena.", "Aceptar"); return; }
        if (!EditorUtility.DisplayDialog("Actualizar récords", "Se añadirá un desplegable y se reubicarán las tres columnas existentes, mostrando una a la vez. Antes de continuar, guarda una copia de seguridad de la escena. ¿Continuar?", "Continuar", "Cancelar")) return;

        // Reutilizamos las columnas, las claves y los botones de tamaño existentes.
        var controller = Undo.AddComponent<Hashi3DRecordsDropdown>(panel);
        controller.easyColumn = menu.easyColumn;
        controller.mediumColumn = menu.mediumColumn;
        controller.hardColumn = menu.hardColumn;
        LayoutColumn(menu.easyColumn);
        LayoutColumn(menu.mediumColumn);
        LayoutColumn(menu.hardColumn);

        var go = DefaultControls.CreateDropdown(new DefaultControls.Resources());
        go.name = "DificultadDropdown";
        Undo.RegisterCreatedObjectUndo(go, "Crear desplegable de dificultad");
        var rect = (RectTransform)go.transform;
        rect.SetParent(panel.transform, false);
        rect.anchorMin = new Vector2(.27f, .59f);
        rect.anchorMax = new Vector2(.73f, .70f);
        rect.offsetMin = Vector2.zero; rect.offsetMax = Vector2.zero;
        rect.localScale = Vector3.one;
        var dropdown = go.GetComponent<Dropdown>();
        dropdown.ClearOptions();
        dropdown.AddOptions(new System.Collections.Generic.List<string> { "FÁCIL", "MEDIO", "DIFÍCIL" });
        dropdown.value = 0;
        dropdown.RefreshShownValue();
        Font font = menu.easyColumn.font;
        foreach (Text text in go.GetComponentsInChildren<Text>(true))
        {
            if (font != null) text.font = font;
            text.resizeTextForBestFit = true;
            text.resizeTextMinSize = 10;
            text.resizeTextMaxSize = 28;
            text.color = new Color(.08f, .20f, .27f, 1f);
        }
        controller.difficultyDropdown = dropdown;
        UnityEventTools.AddPersistentListener(dropdown.onValueChanged, new UnityAction<int>(controller.ShowDifficulty));

        Undo.RecordObject(menu.easyColumn.gameObject, "Mostrar récords fáciles");
        Undo.RecordObject(menu.mediumColumn.gameObject, "Ocultar récords medios");
        Undo.RecordObject(menu.hardColumn.gameObject, "Ocultar récords difíciles");
        menu.easyColumn.gameObject.SetActive(true);
        menu.mediumColumn.gameObject.SetActive(false);
        menu.hardColumn.gameObject.SetActive(false);
        EditorUtility.SetDirty(controller);
        EditorSceneManager.MarkSceneDirty(scene);
        Selection.activeGameObject = go;
        EditorUtility.DisplayDialog("Panel actualizado", "Guarda la escena (Ctrl/Cmd+S) y prueba el desplegable y ambos tamaños en Play.", "Aceptar");
    }

    private static void LayoutColumn(Text column)
    {
        var rect = column.rectTransform;
        Undo.RecordObject(rect, "Reubicar récords");
        rect.anchorMin = new Vector2(.15f, .20f);
        rect.anchorMax = new Vector2(.85f, .56f);
        rect.offsetMin = Vector2.zero; rect.offsetMax = Vector2.zero;
        rect.localScale = Vector3.one;
    }
}
#endif
