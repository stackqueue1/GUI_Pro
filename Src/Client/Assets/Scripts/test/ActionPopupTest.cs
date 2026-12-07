using UnityEngine;

public sealed class ActionPopupTest : MonoBehaviour
{
    public ActionPopupType type;

    public void Open()
    {
        var popup = ActionPopup.Show(type);
        popup.OnYes += () => Debug.Log("Popup test confirmed: " + type);
        if (type == ActionPopupType.UserAgreement)
        {
            popup.OnNo += () => ActionPopup.Show(ActionPopupType.Maintenance,
                title: "Terms of service", message: "Demo terms. Close this page to return to the agreement.");
            popup.OnInfo += () => ActionPopup.Show(ActionPopupType.Maintenance,
                title: "Privacy", message: "Demo privacy notice.");
        }
        else popup.OnNo += () => Debug.Log("Popup test secondary action: " + type);
    }
}
