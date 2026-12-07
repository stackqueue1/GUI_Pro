using UnityEngine;

public sealed class SingleChoicePopupTest : MonoBehaviour
{
    public PopupChoice[] languages;
    private static string selectedId;
    public void Open()
    {
        var popup = SingleChoicePopup.Show(SingleChoicePopupType.Language, selectedId ?? languages[0].id, languages);
        popup.OnSelect += id => selectedId = id;
    }
}
