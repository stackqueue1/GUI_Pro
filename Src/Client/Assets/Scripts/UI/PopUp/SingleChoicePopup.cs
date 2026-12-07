using System;
using System.Collections.Generic;
using UnityEngine;

public enum SingleChoicePopupType { Language = 0 }

[Serializable]
public sealed class PopupChoice
{
    public string id;
    public string label;
    public Sprite icon;
    public bool enabled = true;
}

public abstract class SingleChoicePopup : PopupBase
{
    [Serializable]
    public struct Binding
    {
        public SingleChoicePopupType type;
        public UISingleChoicePopup prefab;
    }

    public static UISingleChoicePopup Show(SingleChoicePopupType type, string selectedId,
        IReadOnlyList<PopupChoice> options, string title = null)
    {
        var host = PopupHost.Current;
        foreach (var entry in host.choices)
        {
            if (entry.type == type)
                return host.Open(entry.prefab, view => view.Bind(selectedId, options, title));
        }
        throw new ArgumentException("未配置弹窗：" + type);
    }
}
