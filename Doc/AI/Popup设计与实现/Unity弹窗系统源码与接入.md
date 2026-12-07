# Unity 弹窗系统 · 精简版

打开维护公告只需一行 `ActionPopup.Show(ActionPopupType.Maintenance, message: "服务器维护中")`。需要处理按钮时，先拿到返回的 UI 实例，再用 `+=` 订阅。所有界面按同一顺序打开：遍历对应的 Prefab 表，找到类型，实例化，填入内容，显示。

## 四类窗口怎么用

| 入口 | 类型 | 玩家操作与对应事件 |
| --- | --- | --- |
| `ActionPopup.Show` | 维护公告、网络错误、版本更新、用户协议、评分、去广告、背包扩容 | 主按钮触发 `OnYes`，次按钮触发 `OnNo`，信息按钮触发 `OnInfo`。× 只关闭。 |
| `TextInputPopup.Show` | 取名、改名 | 输入有效才允许提交。`OnSubmit(string)` 给业务的是去掉首尾空格的值。 |
| `SingleChoicePopup.Show` | 语言选择 | 标记当前语言。点其他可用选项触发 `OnSelect(id)`，调用方按 ID 保存。 |
| `ResultPopup.Show` | 获得奖励、等级提升、解锁被动 | 显示已确认的结果。`OnContinue` 通知上层继续，发奖由业务处理。 |

`PopupBase : MonoBehaviour` 管关闭、遮罩和等待提交；四个子类提供静态入口；四个 `UI…Popup` 负责填充各自的控件。`UIActionPopup.Show(...)` 和 `ActionPopup.Show(...)` 都能返回 `UIActionPopup`。

## Unity 中的配置

1. 将后面的 11 个源码块分别保存为同名 `.cs` 文件。如果已经接过上一版，沿用原脚本文件和现有 Prefab 绑定。
2. 在 Canvas 下最后一个全屏节点挂 `PopupHost`。将同层主界面的 `CanvasGroup` 拖到 `background`，保留场景的 `EventSystem` 和 Canvas 的 `GraphicRaycaster`。在四张表中各填“枚举 + Prefab”，每个类型填一项。需要换皮时，`ActionPopup.Show(..., prefabs: localPrefabs)` 仍可接收单独一张表。
3. 窗口根节点挂相应 `UI…Popup`。全屏遮罩 Button 放在内容下方，绑定 `backdropButton`；有 × 的样式再绑 `closeButton`。为需要显示业务错误的窗口绑定独立的 `errorLabel`。按各图设置 `closeOnBackdrop`、`closeOnEscape`；需要键盘焦点时指定 `initialFocus`。脚本负责按钮事件，Inspector 的 On Click 列表留空。
4. 输入窗绑定输入框和提交按钮；单选窗绑定空的网格容器与选项 Prefab；结果窗绑定继续按钮，带奖励时再绑定奖励容器与格子 Prefab。两种条目都挂 `PopupItemView`。被动解锁的全屏透明继续按钮可配置 `inputDelay`，与动画时长对齐；关闭它的遮罩和 Esc 提前退出选项。

| ActionPopupType | 主按钮 OnYes | 次按钮 OnNo |
| --- | --- | --- |
| `Maintenance` | 知道了 | 隐藏 |
| `NetworkError` | 确认 | 隐藏 |
| `VersionUpdate` | 更新 | 稍后 |
| `UserAgreement` | 同意 | 查看条款，原窗保留；信息按钮可打开隐私说明 |
| `Rate` | 去评分 | 以后再说 |
| `RemoveAds` | 按显示价格购买 | 稍后 |
| `ExpandBag` | 花金币扩容 | 看广告扩容 |

## 调用示例

以下方法可放进业务脚本。引入 `System` 和 `UnityEngine`，支付、广告、注册昵称和保存语言的实际服务由参数传入。

### 版本更新 · 两个入口可互换

```csharp
public static void ShowUpdate(string message, UnityEngine.Events.UnityAction openUpdatePage)
{
    UIActionPopup action = UIActionPopup.Show(ActionPopupType.VersionUpdate,
        message: message, title: "发现新版本", yesText: "更新", noText: "稍后");
    action.OnYes += () => openUpdatePage();
    action.OnNo += () => Debug.Log("玩家选择稍后更新");
    action.OnClosed += reason => Debug.Log("更新提示已关闭：" + reason);
}
```

同一位置写 `ActionPopup.Show(...)` 也会得到 `UIActionPopup`。×、Esc、遮罩关闭走 `OnClosed(Dismissed)`，不会执行“稍后”或任何付费动作。维护公告和网络错误只需传枚举与正文。

### 背包扩容 · 两个按钮都可以提交业务

```csharp
public static void ShowExpand(int slots, int coins, bool adReady,
    Action<Action<string>> buyWithCoins, Action<Action<string>> watchRewardedAd)
{
    var action = ActionPopup.Show(ActionPopupType.ExpandBag,
        message: $"增加 {slots} 个背包格？", yesText: $"{coins:N0}", noText: "看广告免费扩容");
    action.SetActionsAvailable(yes: true, no: adReady);
    action.OnYes += () => buyWithCoins(action.WaitForResult());
    action.OnNo += () => watchRewardedAd(action.WaitForResult());
}
```

两个业务函数都接收一个 `Action<string>` 完成回调。扩容成功传 `null`；余额不足、取消或广告失败传提示文本。等待期间锁定交互；旧请求迟到、重复回调或窗口已关闭时，回执自动失效。仅在 Unity 主线程调用完成回调。若服务返回后台线程，请在服务层切回主线程。

### 改名 · 等待结果，重名时留在输入框

```csharp
public static void ShowRename(string oldName, string fee,
    Func<string, string> validateName, Action<string, Action<string>> rename)
{
    var input = TextInputPopup.Show(TextInputPopupType.ChangeName,
        initialValue: oldName, validate: validateName,
        title: "修改昵称", placeholder: "输入新昵称", submitText: fee);
    input.OnSubmit += value => rename(value, input.WaitForResult());
}
```

`validateName` 返回错误文案会禁用提交。`rename` 成功时由资料系统刷新昵称和余额，再调用完成回调；如果服务返回重名，错误会显示在同一窗口，原输入保留。免费取名可用 `TextInputPopupType.SetName`。

### 选择语言 · 按稳定 ID 保存

```csharp
public static void ShowLanguage(string currentCode, Action<string, Action<string>> saveLanguage)
{
    var options = new[]
    {
        new PopupChoice { id = "zh-Hans", label = "简体中文" },
        new PopupChoice { id = "en", label = "English" }
    };
    var choice = SingleChoicePopup.Show(SingleChoicePopupType.Language, currentCode, options);
    choice.OnSelect += code => saveLanguage(code, choice.WaitForResult());
}
```

当前语言显示勾标。保存成功后窗口关闭，失败则保留原勾标。每个选项还可传 `icon` 和 `enabled`。

### 获得奖励 · 显示业务已确认的快照

```csharp
public static void ShowCoins(Sprite coinIcon, int amount, UnityEngine.Events.UnityAction resume)
{
    var result = ResultPopup.Show(ResultPopupType.RewardReceived, title: "获得奖励",
        rewards: new[] { new PopupReward { id = "gold", icon = coinIcon,
                                           displayValue = amount.ToString("N0") } });
    result.OnContinue += resume;
}
```

升级时传 `badge: 新等级字符串` 并附多项奖励；解锁被动时传 `heroIcon` 和 `description`，可省略奖励列表。继续按钮只通知上层放行。

**什么时候调用 `WaitForResult()`？** 普通公告点击后直接关闭；查看条款默认留窗。需要等业务结果时，在按钮回调里取一次完成函数 `done`：服务成功调用 `done(null)`，失败或取消调用 `done("原因")`。提交期间挡住重复点击，失败后保留原输入或原语言勾标。扣费、保存、发奖以服务结果为准。

## 完整源码

### PopupBase.cs

共用的窗口操作。普通按钮自动收起，业务需要等待时调用 WaitForResult。

```csharp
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
```

### ActionPopup.cs

七种操作窗共用这一张绑定表。Show 直接按 type 找 Prefab。

```csharp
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
```

### UIActionPopup.cs

这里把 Prefab 上的按钮连接到业务订阅的事件。

```csharp
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

public sealed class UIActionPopup : ActionPopup
{
    [SerializeField] private TMP_Text messageLabel;
    [SerializeField] private Image illustrationImage;
    [SerializeField] private Button yesButton, noButton, infoButton;
    [SerializeField] private TMP_Text yesLabel, noLabel;
    public event UnityAction OnYes;
    public event UnityAction OnNo;
    public event UnityAction OnInfo;

    internal void Bind(ActionPopupType type, string message, string title,
                       string yesText, string noText, Sprite illustration)
    {
        SetTitle(title);
        if (message != null && messageLabel) messageLabel.text = message;
        if (yesText != null && yesLabel) yesLabel.text = yesText;
        if (noText != null && noLabel) noLabel.text = noText;
        if (illustration && illustrationImage) illustrationImage.sprite = illustration;

        bool hasNo = type != ActionPopupType.Maintenance && type != ActionPopupType.NetworkError;
        bool agreement = type == ActionPopupType.UserAgreement;
        if (agreement) RequireExplicitAction();
        yesButton.onClick.AddListener(() => RunAction(() => OnYes?.Invoke()));
        if (noButton)
        {
            noButton.gameObject.SetActive(hasNo);
            noButton.onClick.AddListener(() =>
                RunAction(() => OnNo?.Invoke(), PopupCloseReason.Secondary, keepOpen: agreement));
        }
        if (infoButton)
            infoButton.onClick.AddListener(() => RunAction(() => OnInfo?.Invoke(), keepOpen: true));
    }

    public void SetActionsAvailable(bool yes, bool no)
    {
        yesButton.interactable = yes;
        if (noButton) noButton.interactable = no;
    }
}
```

### TextInputPopup.cs

提供取名与改名的打开入口。

```csharp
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
```

### UITextInputPopup.cs

管理输入、校验、错误提示及费用显示。

```csharp
using System;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

public sealed class UITextInputPopup : TextInputPopup
{
    [SerializeField] private TMP_InputField input;
    [SerializeField] private TMP_Text helpLabel, submitLabel;
    [SerializeField] private Image costImage;
    [SerializeField] private Button submitButton;

    public event UnityAction<string> OnSubmit;
    private Func<string, string> validate;
    private TextInputPopupType kind;
    private string original;

    internal void Bind(TextInputPopupType type, string initial, Func<string, string> rule,
        string title, string placeholder, string help, string submitText, Sprite costIcon)
    {
        kind = type;
        original = (initial ?? "").Trim();
        validate = rule;
        SetTitle(title);
        if (help != null && helpLabel) helpLabel.text = help;
        if (submitText != null && submitLabel) submitLabel.text = submitText;
        if (costIcon && costImage) costImage.sprite = costIcon;
        if (placeholder != null && input.placeholder is TMP_Text label) label.text = placeholder;
        input.SetTextWithoutNotify(initial ?? "");
        input.onValueChanged.AddListener(HandleEdit);
        submitButton.onClick.AddListener(Submit);
        submitButton.interactable = string.IsNullOrEmpty(GetError(input.text.Trim()));
    }

    private string GetError(string value)
    {
        if (value.Length == 0) return "请输入昵称。";
        if (kind == TextInputPopupType.ChangeName && value == original)
            return "请输入与当前昵称不同的新昵称。";
        return validate?.Invoke(value);
    }

    private void HandleEdit(string text)
    {
        string error = GetError(text.Trim());
        SetError(error);
        submitButton.interactable = string.IsNullOrEmpty(error);
    }

    private void Submit()
    {
        string value = input.text.Trim();
        string error = GetError(value);
        if (string.IsNullOrEmpty(error)) RunAction(() => OnSubmit?.Invoke(value));
        else SetError(error);
    }
}
```

### SingleChoicePopup.cs

按选项 ID 打开单选窗。

```csharp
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
```

### UISingleChoicePopup.cs

生成可选项并把选中的 ID 交给业务。

```csharp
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
```

### ResultPopup.cs

传入一份已确认的结果和可选的奖励列表。

```csharp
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
```

### UIResultPopup.cs

显示结果与继续操作。

```csharp
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

public sealed class UIResultPopup : ResultPopup
{
    [SerializeField] private Image heroImage;
    [SerializeField] private TMP_Text badgeLabel, descriptionLabel;
    [SerializeField] private RectTransform rewardContent;
    [SerializeField] private PopupItemView rewardPrefab;
    [SerializeField] private Button continueButton;
    [SerializeField, Min(0)] private float inputDelay;
    public event UnityAction OnContinue;

    internal void Bind(string title, Sprite heroIcon, string badge, string description,
                       IReadOnlyList<PopupReward> rewards)
    {
        SetTitle(title);
        if (heroIcon && heroImage) heroImage.sprite = heroIcon;
        if (badge != null && badgeLabel) badgeLabel.text = badge;
        if (description != null && descriptionLabel) descriptionLabel.text = description;

        bool hasRewards = rewards != null && rewards.Count > 0;
        if (rewardContent) rewardContent.gameObject.SetActive(hasRewards);
        if (hasRewards)
        {
            foreach (var reward in rewards)
            {
                if (reward == null) continue;
                var row = Instantiate(rewardPrefab, rewardContent, false);
                row.SetReward(reward);
                row.gameObject.SetActive(true);
            }
        }
        float acceptAfter = Time.unscaledTime + inputDelay;
        continueButton.onClick.AddListener(() =>
        {
            if (Time.unscaledTime >= acceptAfter) RunAction(() => OnContinue?.Invoke());
        });
    }
}
```

### PopupHost.cs

只负责实例化、弹窗前后顺序，以及打开和关闭时的输入焦点。

```csharp
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;

[DisallowMultipleComponent]
public sealed class PopupHost : MonoBehaviour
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
```

### PopupItemView.cs

供语言格与奖励格显示图标、文字和状态。

```csharp
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

public sealed class PopupItemView : MonoBehaviour
{
    [SerializeField] private TMP_Text label, badge;
    [SerializeField] private Image icon;
    [SerializeField] private GameObject checkmark;
    [SerializeField] private Button optionButton;

    public void SetChoice(PopupChoice option, bool selected, UnityAction pick)
    {
        SetContent(option.label, option.icon, null);
        checkmark.SetActive(selected);
        optionButton.interactable = option.enabled && !selected;
        optionButton.onClick.AddListener(pick);
    }

    public void SetReward(PopupReward reward)
    {
        SetContent(reward.displayValue, reward.icon, reward.badge);
        if (checkmark) checkmark.SetActive(false);
        if (optionButton) optionButton.interactable = false;
    }

    private void SetContent(string text, Sprite sprite, string badgeText)
    {
        if (label) label.text = text ?? "";
        if (icon)
        {
            icon.sprite = sprite;
            icon.gameObject.SetActive(sprite != null);
        }
        if (badge)
        {
            badge.text = badgeText ?? "";
            badge.gameObject.SetActive(!string.IsNullOrEmpty(badgeText));
        }
    }
}
```
