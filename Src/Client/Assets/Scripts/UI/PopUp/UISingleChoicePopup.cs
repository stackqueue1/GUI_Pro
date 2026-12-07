using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

public sealed class UISingleChoicePopup : SingleChoicePopup
{
    [SerializeField] private RectTransform content;
    [SerializeField] private PopupItemView itemPrefab;
    public event UnityAction<string> OnSelect;

    internal void Bind(string selectedId, IReadOnlyList<PopupChoice> options, string title)
    {
        if (options == null || options.Count == 0) throw new ArgumentException("至少需要一个选项。");
        SetTitle(title);
        var ids = new HashSet<string>(StringComparer.Ordinal);
        foreach (var option in options)
        {
            if (option == null || string.IsNullOrWhiteSpace(option.id) || !ids.Add(option.id))
                throw new ArgumentException("选项 ID 必须非空且唯一。");
            var row = Instantiate(itemPrefab, content, false);
            string id = option.id;
            bool current = id == selectedId;
            row.SetChoice(option, current, () => RunAction(() => OnSelect?.Invoke(id)));
            row.gameObject.SetActive(true);
        }
        // 原勾标保留到保存成功；失败时玩家仍能在原选择基础上重试。
    }
}
