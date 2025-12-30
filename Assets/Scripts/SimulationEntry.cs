using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using TMPro;
public class SimulationEntry : MonoBehaviour
{
    [SerializeField] TMP_Text nameText;
    [SerializeField] TMP_Text descriptionText;
    [SerializeField] Button startButton;
    [SerializeField] string sceneName;

    void Start()
    {
        startButton.onClick.AddListener(LoadSimulation);
    }

    void LoadSimulation()
    {
        SceneManager.LoadScene(sceneName);
    }
    
    public void SetupEntry(string name, string description, string scene)
    {
        nameText.text = name;
        descriptionText.text = description;
        sceneName = scene;
    }
}