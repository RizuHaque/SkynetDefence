using UnityEngine;
using UnityEngine.UI;

public class Home : MonoBehaviour
{
    [SerializeField] Button simulationsButton;
    [SerializeField] Button simulationsCloseButton;
    [SerializeField] GameObject simulationsPanel;

    void Start()
    {
        simulationsButton.onClick.AddListener(()=> ToggleSimulationsPanel(true));
        simulationsCloseButton.onClick.AddListener(()=> ToggleSimulationsPanel(false));
        simulationsPanel.SetActive(false);
    }

    void ToggleSimulationsPanel(bool value) => simulationsPanel.SetActive(value);
}