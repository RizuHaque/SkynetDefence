using System.Collections.Generic;
using UnityEngine;

public class DroneSpawner : MonoBehaviour
{
    public static DroneSpawner Instance { get; private set; }

    [Header("Pooling Settings")]
    public DroneController dronePrefab;
    public int initialPoolSize = 20;
    public int maxPoolSize = 50;
    
    [Header("Spawn Settings")]
    public float spawnInterval = 2f;
    [SerializeField] int maxWanderers = 5;
    
    [Header("Spawn Points")]
    [Tooltip("Spawn points for Attacker drones")]
    public List<Transform> hostileSpawnPoints = new List<Transform>();
    [Tooltip("Spawn points for Wanderer drones")]
    public List<Transform> wandererSpawnPoints = new List<Transform>();
    
    [Header("References")]
    public ZoneScript zoneScript;
    public List<Transform> buildings = new List<Transform>();

    List<DroneController> dronePool = new List<DroneController>();
    float spawnTimer;
    int lastHostileSpawnIndex = -1;
    int lastWandererSpawnIndex = -1;

    void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
        }
        else
        {
            Destroy(gameObject);
            return;
        }

        InitializePool();
        ValidateSpawnPoints();
    }

    void ValidateSpawnPoints()
    {
        if (hostileSpawnPoints.Count == 0)
        {
            Debug.LogWarning("No hostile spawn points assigned! Attacker drones will spawn at spawner position.");
        }
        
        if (wandererSpawnPoints.Count == 0)
        {
            Debug.LogWarning("No wanderer spawn points assigned! Wanderer drones will spawn at spawner position.");
        }
    }

    void InitializePool()
    {
        for (int i = 0; i < initialPoolSize; i++)
        {
            CreateDrone();
        }
    }

    DroneController CreateDrone()
    {
        DroneController drone = Instantiate(dronePrefab, transform);
        drone.gameObject.SetActive(false);
        dronePool.Add(drone);
        return drone;
    }

    void Update()
    {
        spawnTimer += Time.deltaTime;
        
        if (spawnTimer >= spawnInterval)
        {
            SpawnDroneWave(wanderers: 1, attackers: 2);
            spawnTimer = 0f;
        }
    }

    public void SpawnDrone(DroneType type, Vector3? customPosition = null)
    {
        // Check wanderer limit before spawning
        if (type == DroneType.Wanderer && GetActiveDroneCount(DroneType.Wanderer) >= maxWanderers)
        {
            return;
        }

        DroneController drone = GetPooledDrone();
        if (drone == null) return;

        Vector3 spawnPos;
        
        if (customPosition.HasValue)
        {
            spawnPos = customPosition.Value;
        }
        else
        {
            spawnPos = type == DroneType.Wanderer ? GetWandererSpawnPosition() : GetHostileSpawnPosition();
        }

        drone.droneType = type;
        drone.gameObject.SetActive(true);
        drone.Initialize(zoneScript, spawnPos, buildings);
    }

    public void SpawnDroneWave(int wanderers, int attackers)
    {
        for (int i = 0; i < wanderers; i++)
            SpawnDrone(DroneType.Wanderer);
        
        for (int i = 0; i < attackers; i++)
            SpawnDrone(DroneType.Attacker);
    }

    int GetActiveDroneCount(DroneType type)
    {
        int count = 0;
        
        foreach (DroneController drone in dronePool)
        {
            if (drone.gameObject.activeInHierarchy && drone.droneType == type)
            {
                count++;
            }
        }
        
        return count;
    }

    Vector3 GetHostileSpawnPosition()
    {
        if (hostileSpawnPoints.Count == 0)
            return transform.position;

        int randomIndex;
        
        if (hostileSpawnPoints.Count == 1)
        {
            randomIndex = 0;
        }
        else
        {
            do
            {
                randomIndex = Random.Range(0, hostileSpawnPoints.Count);
            } while (randomIndex == lastHostileSpawnIndex);
        }

        lastHostileSpawnIndex = randomIndex;
        return hostileSpawnPoints[randomIndex].position;
    }

    Vector3 GetWandererSpawnPosition()
    {
        if (wandererSpawnPoints.Count == 0)
            return transform.position;

        int randomIndex;
        
        if (wandererSpawnPoints.Count == 1)
        {
            randomIndex = 0;
        }
        else
        {
            do
            {
                randomIndex = Random.Range(0, wandererSpawnPoints.Count);
            } while (randomIndex == lastWandererSpawnIndex);
        }

        lastWandererSpawnIndex = randomIndex;
        return wandererSpawnPoints[randomIndex].position;
    }

    public DroneController GetPooledDrone()
    {
        foreach (DroneController drone in dronePool)
        {
            if (!drone.gameObject.activeInHierarchy)
            {
                return drone;
            }
        }

        if (dronePool.Count < maxPoolSize)
        {
            return CreateDrone();
        }

        Debug.LogWarning("Drone pool exhausted! Consider increasing max pool size.");
        return null;
    }

    public void ReturnDrone(DroneController drone)
    {
        drone.ResetState();
        drone.gameObject.SetActive(false);
    }
    
    public List<DroneController> GetAllDrones()
    {
        return dronePool;
    }
}
