using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public enum PopupCloseReason { Primary, Secondary, Dismissed, Removed }

[RequireComponent(typeof(CanvasGroup))]
public abstract class PopupBase : MonoBehaviour
{
    [SerializeField] private TMP_Text titleLabel, errorLabel;
    [SerializeField] private Selectable initialFocus;
    [SerializeField] private Button closeButton, backdropButton;
    [SerializeField] private bool closeOnBackdrop, closeOnEscape = true;

    public event Action<PopupCloseReason> OnClosed;
    public bool IsBusy { get; private set; }

    private PopupHost host;
    private CanvasGroup group;
    private bool closed, insideClick, closeAfterClick;
    private int requestId;
    private PopupCloseReason clickReason;

    internal GameObject LastSelection { get; set; }
    internal GameObject InitialFocus => initialFocus && initialFocus.isActiveAndEnabled &&
        initialFocus.IsInteractable() ? initialFocus.gameObject : null;

    internal void Attach(PopupHost owner)
    {
        host = owner;
        group = GetComponent<CanvasGroup>();
        if (closeButton) closeButton.onClick.AddListener(Dismiss);
        backdropButton.onClick.AddListener(() => { if (closeOnBackdrop) Dismiss(); });
        SetError(null);
    }

    internal void SetTop(bool top)
    {
        group.interactable = top && !IsBusy;
        group.blocksRaycasts = top; // 等回执时继续挡住底层。
    }

    protected void RequireExplicitAction()
    {
        closeOnEscape = closeOnBackdrop = false;
        if (closeButton) closeButton.gameObject.SetActive(false);
    }

    internal void Escape() { if (closeOnEscape) Dismiss(); }
    private bool CanClick => !closed && !IsBusy && !insideClick && host.Top == this;
    private void Dismiss() { if (CanClick) Finish(PopupCloseReason.Dismissed); }
    public void Close() => Finish(PopupCloseReason.Removed);

    protected void SetTitle(string text)
    {
        if (titleLabel && text != null) titleLabel.text = text;
    }

    protected void SetError(string text)
    {
        if (!errorLabel) return;
        errorLabel.text = text ?? "";
        errorLabel.gameObject.SetActive(!string.IsNullOrEmpty(text));
    }

    protected void RunAction(Action action, PopupCloseReason reason = PopupCloseReason.Primary,
                             bool keepOpen = false)
    {
        if (!CanClick) return;
        insideClick = true;
        clickReason = reason;
        closeAfterClick = !keepOpen;
        SetError(null);
        try { action?.Invoke(); }
        catch (Exception ex)
        {
            IsBusy = false;
            closeAfterClick = false;
            if (!closed) { SetTop(host.Top == this); SetError("操作失败，请重试。"); }
            Debug.LogException(ex, this);
        }
        finally { insideClick = false; }
        if (closeAfterClick) Finish(reason);
    }

    // 业务在点击回调内取得 done；成功传 null，失败传给玩家看的原因。
    public Action<string> WaitForResult()
    {
        if (!insideClick || IsBusy || closed)
            throw new InvalidOperationException("请在按钮回调内调用一次 WaitForResult。");
        closeAfterClick = false;
        IsBusy = true;
        SetTop(host.Top == this);
        int id = ++requestId;
        var reason = clickReason;
        return error =>
        {
            if (!this || closed || !IsBusy || id != requestId) return;
            IsBusy = false;
            if (string.IsNullOrEmpty(error)) Finish(reason);
            else { SetTop(host.Top == this); SetError(error); }
        };
    }

    private void Finish(PopupCloseReason reason)
    {
        if (closed) return;
        closed = true;
        host.Remove(this);
        gameObject.SetActive(false);
        Destroy(gameObject);
        OnClosed?.Invoke(reason);
    }

    protected virtual void OnDestroy()
    {
        if (closed) return;
        closed = true;
        if (host) host.Remove(this);
        OnClosed?.Invoke(PopupCloseReason.Removed);
    }
}
