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
