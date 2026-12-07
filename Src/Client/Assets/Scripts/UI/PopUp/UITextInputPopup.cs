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
