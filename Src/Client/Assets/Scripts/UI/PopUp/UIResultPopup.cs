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
