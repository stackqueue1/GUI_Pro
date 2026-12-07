using System;
using UnityEngine;

public enum ActionPopupType
{
    Maintenance = 0, NetworkError = 1, VersionUpdate = 2, UserAgreement = 3,
    Rate = 4, RemoveAds = 5, ExpandBag = 6
}

public abstract class ActionPopup : PopupBase
{
    [Serializable]
    public struct Binding
    {
        public ActionPopupType type;
        public UIActionPopup prefab;
    }

    // 不传 prefabs 时使用场景表；也可传一组临时皮肤覆盖整张动作表。
    public static UIActionPopup Show(ActionPopupType type, string message = null,
        string title = null, string yesText = null, string noText = null,
        Sprite illustration = null, Binding[] prefabs = null)
    {
        var host = PopupHost.Current;
        foreach (var entry in prefabs ?? host.actions)
        {
            if (entry.type == type)
                return host.Open(entry.prefab, view => view.Bind(type, message, title, yesText, noText, illustration));
        }
        throw new ArgumentException("未配置弹窗：" + type);
    }
}
