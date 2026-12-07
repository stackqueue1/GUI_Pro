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
