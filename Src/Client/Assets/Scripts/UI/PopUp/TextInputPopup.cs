using System;
using UnityEngine;

public enum TextInputPopupType { SetName = 0, ChangeName = 1 }

public abstract class TextInputPopup : PopupBase
{
    [Serializable]
    public struct Binding
    {
        public TextInputPopupType type;
        public UITextInputPopup prefab;
    }

    // validate 返回错误原因；null 或空串表示通过。费用文字可与 Prefab 上的货币图标搭配。
    public static UITextInputPopup Show(TextInputPopupType type, string initialValue = "",
        Func<string, string> validate = null, string title = null, string placeholder = null,
        string help = null, string submitText = null, Sprite costIcon = null)
    {
        var host = PopupHost.Current;
        foreach (var entry in host.inputs)
        {
            if (entry.type == type)
                return host.Open(entry.prefab, view => view.Bind(type, initialValue, validate, title, placeholder, help, submitText, costIcon));
        }
        throw new ArgumentException("未配置弹窗：" + type);
    }
}
