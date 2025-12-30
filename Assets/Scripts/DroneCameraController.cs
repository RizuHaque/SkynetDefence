using System.Collections.Generic;
using UnityEngine;
using TMPro;
using UnityEngine.UI;

public class DroneCameraController : MonoBehaviour
{
    [Header("References")]
    public DroneSpawner droneSpawner;
    public TMP_Text infoText;

    [Header("Camera Settings")]
    public float smoothSpeed = 2.0f;
    [SerializeField] float trackingRadius = 30f;

    [Header("Auto Attack Settings")]
    [SerializeField] float autoAttackRange = 5f;
    [SerializeField] float attackCooldown = 1f;

    [Header("Input Settings")]
    [SerializeField] float inputCooldown = 0.2f;
    [SerializeField] Button disableButton;
    
    [Header("Update Settings")]
    [SerializeField] float droneUpdateInterval = 0.5f;
    [SerializeField] float textUpdateInterval = 0.1f;

    int currentDroneIndex = 0;
    Transform currentDrone = null;
    List<DroneController> trackableDrones = new List<DroneController>();
    float inputTimer = 0f;
    float updateTimer = 0f;
    float textUpdateTimer = 0f;
    float attackTimer = 0f;
    float autoAttackRangeSqr;
    bool spawnerEnabled = true;
    TMP_Text buttonText;

    void Start()
    {
        Application.targetFrameRate = 40;
        
        if (droneSpawner == null)
        {
            droneSpawner = DroneSpawner.Instance;
        }

        autoAttackRangeSqr = autoAttackRange * autoAttackRange;

        if (infoText == null)
        {
            Debug.LogError("Info text TMP_Text is not assigned!");
        }

        if (disableButton != null)
        {
            disableButton.onClick.AddListener(ToggleDisable);
            buttonText = disableButton.GetComponentInChildren<TMP_Text>();
            UpdateButtonText();
        }
    }

    void ToggleDisable()
    {
        spawnerEnabled = !spawnerEnabled;
        
        if (droneSpawner != null)
        {
            droneSpawner.enabled = spawnerEnabled;
        }
        
        UpdateButtonText();
    }

    void UpdateButtonText()
    {
        if (buttonText == null) return;

        if (spawnerEnabled)
        {
            buttonText.text = "Disable Skynet";
            buttonText.color = Color.red;
        }
        else
        {
            buttonText.text = "Activate Skynet";
            buttonText.color = Color.green;
        }
    }

    void Update()
    {
        updateTimer += Time.deltaTime;
        textUpdateTimer += Time.deltaTime;
        attackTimer += Time.deltaTime;
        
        if (updateTimer >= droneUpdateInterval)
        {
            UpdateTrackableDrones();
            updateTimer = 0f;
        }

        if (textUpdateTimer >= textUpdateInterval)
        {
            UpdateInfoText();
            textUpdateTimer = 0f;
        }

        HandleAutoAttack();
        HandleInput();
        UpdateCameraRotation();
    }

    void UpdateTrackableDrones()
    {
        if (droneSpawner == null) return;

        trackableDrones.Clear();

        // Get active drones from spawner's pool
        foreach (var drone in droneSpawner.GetAllDrones())
        {
            if (drone != null && drone.gameObject.activeInHierarchy)
            {
                // Check if drone is within tracking radius using cached distance
                if (drone.DistanceFromCamera > trackingRadius)
                    continue;

                // Only track Attacker drones
                if (drone.droneType != DroneType.Attacker)
                    continue;

                trackableDrones.Add(drone);
            }
        }

        // Validate current drone
        if (currentDrone == null || !currentDrone.gameObject.activeInHierarchy)
        {
            if (trackableDrones.Count > 0)
            {
                currentDroneIndex = 0;
                currentDrone = trackableDrones[currentDroneIndex].transform;
            }
            else
            {
                currentDrone = null;
            }
        }
        else
        {
            int foundIndex = trackableDrones.FindIndex(d => d.transform == currentDrone);
            if (foundIndex >= 0)
            {
                currentDroneIndex = foundIndex;
            }
            else
            {
                if (trackableDrones.Count > 0)
                {
                    currentDroneIndex = 0;
                    currentDrone = trackableDrones[currentDroneIndex].transform;
                }
                else
                {
                    currentDrone = null;
                }
            }
        }
    }

    void HandleAutoAttack()
    {
        if (!spawnerEnabled) return;
        if (attackTimer < attackCooldown) return;
        if (currentDrone == null || trackableDrones.Count == 0) return;

        // Get the currently tracked drone
        DroneController trackedDrone = trackableDrones[currentDroneIndex];
    
        // Only attack if tracked drone is within auto-attack range
        float distanceSqr = trackedDrone.DistanceFromCamera * trackedDrone.DistanceFromCamera;
    
        if (distanceSqr <= autoAttackRangeSqr)
        {
            trackedDrone.Kill();
            attackTimer = 0f;
            Debug.Log($"Auto-killed tracked {trackedDrone.droneType} drone at {trackedDrone.DistanceFromCamera:F2}m");
        }
    }

    void KillCurrentDrone()
    {
        if (currentDrone == null || trackableDrones.Count == 0) return;

        DroneController drone = trackableDrones[currentDroneIndex];
        if (drone != null)
        {
            drone.Kill();
            Debug.Log($"Manually killed {drone.droneType} drone");
        }
    }

    void HandleInput()
    {
        if (trackableDrones.Count == 0) return;

        inputTimer -= Time.deltaTime;

        if (Input.GetKeyDown(KeyCode.RightArrow) && inputTimer <= 0f)
        {
            CycleNextDrone();
            inputTimer = inputCooldown;
        }

        if (Input.GetKeyDown(KeyCode.LeftArrow) && inputTimer <= 0f)
        {
            CyclePreviousDrone();
            inputTimer = inputCooldown;
        }

        if (Input.GetKeyDown(KeyCode.F))
        {
            KillCurrentDrone();
        }
    }

    void CycleNextDrone()
    {
        if (trackableDrones.Count == 0) return;

        currentDroneIndex = (currentDroneIndex + 1) % trackableDrones.Count;
        currentDrone = trackableDrones[currentDroneIndex].transform;
        Debug.Log($"Switched to Drone: {currentDrone.name} ({trackableDrones[currentDroneIndex].droneType})");
    }

    void CyclePreviousDrone()
    {
        if (trackableDrones.Count == 0) return;

        currentDroneIndex--;
        if (currentDroneIndex < 0)
            currentDroneIndex = trackableDrones.Count - 1;

        currentDrone = trackableDrones[currentDroneIndex].transform;
        Debug.Log($"Switched to Drone: {currentDrone.name} ({trackableDrones[currentDroneIndex].droneType})");
    }

    void UpdateCameraRotation()
    {
        if (currentDrone == null) return;

        Vector3 direction = currentDrone.position - transform.position;
        
        if (direction.sqrMagnitude > 0.001f)
        {
            Quaternion targetRotation = Quaternion.LookRotation(direction);
            transform.rotation = Quaternion.Lerp(transform.rotation, targetRotation, Time.deltaTime * smoothSpeed);
        }
    }

    void UpdateInfoText()
    {
        if (infoText == null) return;

        if (currentDrone == null || trackableDrones.Count == 0)
        {
            infoText.text = "No Attacker Drones in Range\n[←/→] Change Target  [F] Kill";
            return;
        }

        DroneController currentDroneController = trackableDrones[currentDroneIndex];
        float distance = currentDroneController.DistanceFromCamera;
        
        string info = $"<color=red>Tracking: {currentDroneController.droneType} Drone</color>\n" +
                      $"Target: {currentDroneIndex + 1}/{trackableDrones.Count}\n" +
                      $"Distance: {distance:F1}m\n" +
                      $"<color=yellow>[←/→] Change  [F] Kill</color>";

        infoText.text = info;
    }

    void OnDrawGizmos()
    {
        // Draw tracking radius around the camera
        Gizmos.color = Color.cyan;
        Gizmos.DrawWireSphere(transform.position, trackingRadius);

        // Draw auto-attack radius
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position, autoAttackRange);

        // Draw wire spheres around trackable drones
        if (trackableDrones == null || trackableDrones.Count == 0) return;

        Gizmos.color = new Color(1f, 0.5f, 0f, 0.5f);
        foreach (var drone in trackableDrones)
        {
            if (drone != null && drone.gameObject.activeInHierarchy)
            {
                Gizmos.DrawWireSphere(drone.transform.position, 1f);
            }
        }

        // Highlight currently focused drone
        if (currentDrone != null)
        {
            Gizmos.color = Color.green;
            Gizmos.DrawWireSphere(currentDrone.position, 1.5f);
            Gizmos.DrawLine(transform.position, currentDrone.position);
        }
    }
}
