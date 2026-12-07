using System;
using System.Collections.Generic;
using UnityEngine;

public enum ResultPopupType { RewardReceived = 0, LevelUp = 1, SuperPassive = 2 }

[Serializable]
public sealed class PopupReward
{
    public string id;
    public Sprite icon;
    public string displayValue;   // 例如 "1,000"、"上限 +1"
    public string badge;
}

public abstract class ResultPopup : PopupBase
{
    [Serializable]
    public struct Binding
    {
        public ResultPopupType type;
        public UIResultPopup prefab;
    }

    public static UIResultPopup Show(ResultPopupType type, string title = null,
        Sprite heroIcon = null, string badge = null, string description = null,
        IReadOnlyList<PopupReward> rewards = null)
    {
        var host = PopupHost.Current;
        foreach (var entry in host.results)
        {
            if (entry.type == type)
                return host.Open(entry.prefab, view => view.Bind(title, heroIcon, badge, description, rewards));
        }
        throw new ArgumentException("未配置弹窗：" + type);
    }
}
