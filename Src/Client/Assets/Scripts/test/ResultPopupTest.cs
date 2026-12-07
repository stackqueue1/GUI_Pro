using UnityEngine;

public sealed class ResultPopupTest : MonoBehaviour
{
    public ResultPopupType type;
    public PopupReward[] rewards;
    public void Open()
    {
        var popup = ResultPopup.Show(type, badge: type == ResultPopupType.LevelUp ? "3" : null, rewards: rewards);
        popup.OnContinue += () => Debug.Log("Popup test continued: " + type);
    }
}
