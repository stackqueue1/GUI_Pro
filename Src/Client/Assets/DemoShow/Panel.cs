using System.Collections.Generic;
using UnityEngine;

namespace LayerLab.CasualGame
{
    // Restores backgrounds referenced by the 31 existing popup components.
    public sealed class Panel : MonoBehaviour
    {
        [SerializeField] private List<GameObject> otherPanels = new List<GameObject>();
        private readonly List<GameObject> activatedPanels = new List<GameObject>();

        private void OnEnable()
        {
            if (otherPanels == null) return;
            foreach (var panel in otherPanels)
            {
                if (panel == null || panel == gameObject || panel.activeSelf) continue;
                activatedPanels.Add(panel);
                panel.SetActive(true);
            }
        }

        private void OnDisable()
        {
            foreach (var panel in activatedPanels)
                if (panel != null) panel.SetActive(false);
            activatedPanels.Clear();
        }
    }
}
