using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace LayerLab.CasualGame
{
    // Replacement demo controller. Field names preserve the existing scene data.
    public sealed class PanelControl : MonoBehaviour
    {
        [SerializeField] private List<GameObject> defaultPanels = new List<GameObject>();
        [SerializeField] private List<GameObject> otherPanels = new List<GameObject>();
        [SerializeField] private Transform panelTransformDefault;
        [SerializeField] private Transform panelTransformOther;
        [SerializeField] private Button buttonPrev;
        [SerializeField] private Button buttonNext;

        private readonly List<GameObject> pages = new List<GameObject>();
        private TMP_Text title;
        private int currentIndex;

        private void Awake()
        {
            var titleTransform = transform.Find("Text_Title");
            if (titleTransform != null) title = titleTransform.GetComponent<TMP_Text>();
            AddPages(panelTransformDefault, defaultPanels);
            AddPages(panelTransformOther, otherPanels);
        }

        private void AddPages(Transform parent, List<GameObject> fallback)
        {
            if (parent != null)
            {
                // Include inactive children; their hierarchy order is the demo order.
                foreach (Transform child in parent) AddPage(child.gameObject);
            }
            else if (fallback != null)
            {
                foreach (var page in fallback) AddPage(page);
            }
        }

        private void AddPage(GameObject page)
        {
            if (page != null && page != gameObject && !pages.Contains(page)) pages.Add(page);
        }

        private void OnEnable()
        {
            if (buttonPrev != null) buttonPrev.onClick.AddListener(Previous);
            if (buttonNext != null) buttonNext.onClick.AddListener(Next);
            ShowPanel(currentIndex);
        }

        private void OnDisable()
        {
            if (buttonPrev != null) buttonPrev.onClick.RemoveListener(Previous);
            if (buttonNext != null) buttonNext.onClick.RemoveListener(Next);
        }

        public void Previous() { ShowPanel(currentIndex - 1); }
        public void Next() { ShowPanel(currentIndex + 1); }

        public void ShowPanel(int index)
        {
            if (pages.Count == 0)
            {
                if (buttonPrev != null) buttonPrev.gameObject.SetActive(false);
                if (buttonNext != null) buttonNext.gameObject.SetActive(false);
                return;
            }

            currentIndex = Mathf.Clamp(index, 0, pages.Count - 1);
            // Disable the old popup before enabling the next page and its background.
            foreach (var page in pages)
                if (page != null) page.SetActive(false);
            var selected = pages[currentIndex];
            if (selected != null)
            {
                selected.SetActive(true);
                if (title != null) title.text = selected.name.Replace('_', ' ');
            }
            if (buttonPrev != null) buttonPrev.gameObject.SetActive(currentIndex > 0);
            if (buttonNext != null) buttonNext.gameObject.SetActive(currentIndex < pages.Count - 1);
        }
    }
}
