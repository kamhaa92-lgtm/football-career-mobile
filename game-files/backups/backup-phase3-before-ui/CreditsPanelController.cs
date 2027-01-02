using UnityEngine;

namespace FootballCareer.Unity
{
    /// <summary>Toggles the credits panel (CC BY attributions for Sketchfab models).</summary>
    public class CreditsPanelController : MonoBehaviour
    {
        [SerializeField] private GameObject panel;

        public void Toggle()
        {
            if (panel != null) panel.SetActive(!panel.activeSelf);
        }
    }
}
