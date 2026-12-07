using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;

[DisallowMultipleComponent]
public sealed class PopupHost : MonoSingleton<PopupHost>
{
    [Header("弹窗 Prefab")]
    public ActionPopup.Binding[] actions;
    public TextInputPopup.Binding[] inputs;
    public SingleChoicePopup.Binding[] choices;
    public ResultPopup.Binding[] results;
    [SerializeField] private CanvasGroup background;

    private static PopupHost current;
    private readonly List<PopupBase> stack = new List<PopupBase>();
    private GameObject backgroundFocus;
    private bool backgroundWasInteractable;

    internal static PopupHost Current
    {
        get
        {
            if (!current) current = FindObjectOfType<PopupHost>();
            return current;
        }
    }

    internal PopupBase Top => stack.Count == 0 ? null : stack[stack.Count - 1];

    internal T Open<T>(T prefab, Action<T> fill) where T : PopupBase
    {
        var view = Instantiate(prefab, transform, false);
        view.Attach(this);
        try { fill(view); }
        catch { view.Close(); throw; } // 业务初始化失败时收回半成品。
        var events = EventSystem.current;
        var focus = events ? events.currentSelectedGameObject : null;
        if (Top)
        {
            Top.LastSelection = focus;
            Top.SetTop(false);
        }
        else
        {
            backgroundFocus = focus;
            if (background)
            {
                backgroundWasInteractable = background.interactable;
                background.interactable = false;
            }
        }
        stack.Add(view);
        view.gameObject.SetActive(true);
        view.transform.SetAsLastSibling();
        view.SetTop(true);
        if (events) events.SetSelectedGameObject(view.InitialFocus);
        return view;
    }

    internal void Remove(PopupBase view)
    {
        bool wasTop = Top == view;
        stack.Remove(view);
        if (!wasTop) return;
        var focus = backgroundFocus;
        if (Top)
        {
            Top.SetTop(true);
            focus = Top.LastSelection && Top.LastSelection.activeInHierarchy ? Top.LastSelection : Top.InitialFocus;
        }
        else if (background) background.interactable = backgroundWasInteractable;
        if (EventSystem.current)
            EventSystem.current.SetSelectedGameObject(focus && focus.activeInHierarchy ? focus : null);
    }

    private void Update()
    {
        if (Top && Input.GetKeyDown(KeyCode.Escape)) Top.Escape();
    }

    private void OnDestroy()
    {
        if (stack.Count > 0 && background) background.interactable = backgroundWasInteractable;
        if (current == this) current = null;
    }
}
