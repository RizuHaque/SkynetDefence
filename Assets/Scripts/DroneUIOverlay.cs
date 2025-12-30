using UnityEngine;
using System.Collections.Generic;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using TMPro;

public class DroneUIOverlay : MonoBehaviour
{
    [Header("References")]
    public Camera mainCamera;
    public DroneLabel labelPrefab;
    public Transform labelParent;
    public Button homeButton;

    [Header("Threat Info UI")]
    public TMP_Text statusText;
    public TMP_Text friendlyText;
    public TMP_Text aggressiveText;
    public TMP_Text wandererText;

    [Header("Tracking Settings")]
    public float maxTrackingDistance = 30f;

    [Header("Label Scale Settings")]
    public float minScale = 0.5f;
    public float maxScale = 1.5f;
    public float minDistance = 5f;

    [Header("Update Settings")]
    public float updateInterval = 0.5f;

    Dictionary<DroneController, DroneLabel> activeDroneLabels = new Dictionary<DroneController, DroneLabel>();
    List<DroneLabel> labelPool = new List<DroneLabel>();
    int friendlyCount;
    int aggressiveCount;
    int wandererCount;
    float updateTimer;

    void Start()
    {
        homeButton.onClick.AddListener(() => SceneManager.LoadScene(0));
        
        // Pre-populate label pool
        for (int i = 0; i < 20; i++)
        {
            CreateLabel();
        }
    }

    DroneLabel CreateLabel()
    {
        var label = Instantiate(labelPrefab, labelParent);
        label.gameObject.SetActive(false);
        labelPool.Add(label);
        return label;
    }

    DroneLabel GetPooledLabel()
    {
        foreach (var label in labelPool)
        {
            if (!label.gameObject.activeInHierarchy)
            {
                return label;
            }
        }
        return CreateLabel();
    }

    void Update()
    {
        updateTimer += Time.deltaTime;

        if (updateTimer >= updateInterval)
        {
            UpdateThreatCounts();
            UpdateThreatInfo();
            updateTimer = 0f;
        }

        // Update label positions every frame
        List<DroneController> toRemove = new List<DroneController>();
        foreach (var kvp in activeDroneLabels)
        {
            if (kvp.Key == null || !kvp.Key.gameObject.activeInHierarchy)
            {
                kvp.Value.gameObject.SetActive(false);
                toRemove.Add(kvp.Key);
            }
            else if (kvp.Key.DistanceFromCamera > maxTrackingDistance)
            {
                kvp.Value.gameObject.SetActive(false);
            }
            else
            {
                UpdateLabelPosition(kvp.Key, kvp.Value);
            }
        }

        foreach (var drone in toRemove)
        {
            activeDroneLabels.Remove(drone);
        }
    }

    void UpdateLabelPosition(DroneController drone, DroneLabel label)
    {
        Vector3 screenPos = mainCamera.WorldToScreenPoint(drone.transform.position);
        bool isVisible = screenPos.z > 0 && 
                        screenPos.x >= 0 && screenPos.x <= Screen.width &&
                        screenPos.y >= 0 && screenPos.y <= Screen.height;

        label.gameObject.SetActive(isVisible);
        if (isVisible)
        {
            label.SetPosition(screenPos);
            
            // Scale label based on distance
            float distance = drone.DistanceFromCamera;
            float normalizedDistance = Mathf.InverseLerp(minDistance, maxTrackingDistance, distance);
            float scale = Mathf.Lerp(maxScale, minScale, normalizedDistance);
            label.transform.localScale = Vector3.one * scale;
        }
    }

    void UpdateDroneLabel(DroneController drone, DroneLabel label)
    {
        int droneID = drone.GetInstanceID();
        string labelText;
        Color labelColor;

        switch (drone.droneType)
        {
            case DroneType.Friendly:
                labelText = $"<color=green>Friendly {droneID}";
                labelColor = Color.green;
                break;
            case DroneType.Attacker:
                labelText = $"<color=red>Attacker {droneID}";
                labelColor = Color.red;
                break;
            case DroneType.Wanderer:
                labelText = $"<color=yellow>Wanderer {droneID}";
                labelColor = Color.yellow;
                break;
            default:
                labelText = $"Drone {droneID}";
                labelColor = Color.white;
                break;
        }

        label.SetLabel(labelText, labelColor);
    }

    void UpdateThreatCounts()
    {
        friendlyCount = 0;
        aggressiveCount = 0;
        wandererCount = 0;

        foreach (var kvp in activeDroneLabels)
        {
            if (kvp.Key != null && kvp.Key.gameObject.activeInHierarchy)
            {
                switch (kvp.Key.droneType)
                {
                    case DroneType.Friendly:
                        friendlyCount++;
                        break;
                    case DroneType.Attacker:
                        aggressiveCount++;
                        break;
                    case DroneType.Wanderer:
                        wandererCount++;
                        break;
                }
            }
        }
    }

    void UpdateThreatInfo()
    {
        bool isDanger = aggressiveCount > friendlyCount;
        
        statusText.text = isDanger ? 
            "Status:\n<color=red>Danger" : 
            "Status:\n<color=green>Normal";
        
        friendlyText.text = $"Friendly:\n<color={(friendlyCount > 0 ? "green" : "white")}>{friendlyCount}";
        aggressiveText.text = $"Aggressive:\n<color={(aggressiveCount > 0 ? "red" : "white")}>{aggressiveCount}";
        
        wandererText.text = $"Wanderer:\n<color={(wandererCount > 0 ? "yellow" : "white")}>{wandererCount}";
    }

    public void RegisterDrone(DroneController drone)
    {
        if (drone == null || activeDroneLabels.ContainsKey(drone))
            return;
        
        var label = GetPooledLabel();
        label.gameObject.SetActive(true);
        activeDroneLabels[drone] = label;
        UpdateDroneLabel(drone, label);
    }

    public void UnregisterDrone(DroneController drone)
    {
        if (activeDroneLabels.TryGetValue(drone, out var label))
        {
            label.gameObject.SetActive(false);
            activeDroneLabels.Remove(drone);
        }
    }
}
