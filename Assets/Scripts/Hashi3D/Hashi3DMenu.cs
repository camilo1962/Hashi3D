using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// Las referencias se asignan en la escena: los paneles y textos se pueden
// personalizar desde el Inspector sin generar elementos durante la partida.
public sealed class Hashi3DMenu : MonoBehaviour
{
    public GameObject mainPanel;
    public GameObject playPanel;
    public GameObject recordsPanel;
    public UIButtons gameActions;
    public Text sizeCaption;
    public Text easyColumn;
    public Text mediumColumn;
    public Text hardColumn;
    private int recordsSize = 3;

    private void Start() { ShowMain(); }

    public void ShowMain()
    {
        mainPanel.SetActive(true);
        playPanel.SetActive(false);
        recordsPanel.SetActive(false);
    }
    public void ShowPlay()
    {
        mainPanel.SetActive(false);
        playPanel.SetActive(true);
        recordsPanel.SetActive(false);
    }
    public void ShowRecords()
    {
        mainPanel.SetActive(false);
        playPanel.SetActive(false);
        recordsPanel.SetActive(true);
        RefreshRecords();
    }
    public void NormalRecords() { recordsSize = 3; RefreshRecords(); }
    public void LargeRecords() { recordsSize = 4; RefreshRecords(); }
    public void Play() { gameActions.play(); }
    public void Tutorial() { gameActions.playTutorial(); }
    public void Quit() { Application.Quit(); }

    public void RefreshRecords()
    {
        sizeCaption.text = recordsSize == 3 ? "NORMAL · 3×3×3" : "GRANDE · 4×4×4";
        FillColumn(easyColumn, "FÁCIL", 1);
        FillColumn(mediumColumn, "MEDIO", 2);
        FillColumn(hardColumn, "DIFÍCIL", 3);
    }
    private void FillColumn(Text column, string title, int difficulty)
    {
        List<int> times = Hashi3DRecords.GetTimes(difficulty, recordsSize);
        string value = title + "\nVictorias: " + Hashi3DRecords.Victories(difficulty, recordsSize) + "\n\n";
        for (int i = 0; i < 5; i++)
            value += (i + 1) + ". " + (i < times.Count ? Hashi3DRecords.Format(times[i]) : "--:--:--") + (i < 4 ? "\n" : "");
        column.text = value;
    }
}
