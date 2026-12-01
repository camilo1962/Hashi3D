using UnityEngine;
using UnityEngine.UI;

// Solo cambia qué clasificación se ve; los datos siguen en Hashi3DRecords.
public sealed class Hashi3DRecordsDropdown : MonoBehaviour
{
    public Dropdown difficultyDropdown;
    public Text easyColumn;
    public Text mediumColumn;
    public Text hardColumn;

    private void OnEnable()
    {
        if (difficultyDropdown != null) ShowDifficulty(difficultyDropdown.value);
    }

    public void ShowDifficulty(int index)
    {
        if (easyColumn != null) easyColumn.gameObject.SetActive(index == 0);
        if (mediumColumn != null) mediumColumn.gameObject.SetActive(index == 1);
        if (hardColumn != null) hardColumn.gameObject.SetActive(index == 2);
    }
}
