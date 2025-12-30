using UnityEngine;
using System.Collections.Generic;

public enum DroneType
{
    Wanderer,
    Attacker,
    Friendly
}

public class DroneController : MonoBehaviour
{
    [Header("Drone Settings")]
    public DroneType droneType = DroneType.Wanderer;
    public float moveSpeed = 5f;
    public float attackerSpeedMultiplier = 2f;
    public float turnSmoothness = 5f;
    public float directionChangeInterval = 3f;
    
    [Header("Wanderer Settings")]
    public float wanderRadius = 10f;
    
    [Header("Attacker Settings")]
    public float explosionRange = 1f;
    public float buildingDamage = 50f;

    // Cached distance property
    public float DistanceFromCamera { get; private set; }
    
    DroneUIOverlay uiOverlay;
    Transform cameraTransform;
    Vector3 spawnPosition;
    Vector3 currentDirection;
    float directionTimer;
    Vector3 lastPosition;
    ZoneScript zoneScript;
    List<Transform> buildings;
    bool hasExploded = false;
    Transform targetBuilding;
    float explosionRangeSqr;
    float currentMoveSpeed;

    public void Initialize(ZoneScript zones, Vector3 startPos, List<Transform> buildingsList)
    {
        zoneScript = zones;
        buildings = buildingsList;
        spawnPosition = startPos;
        transform.position = startPos;
    
        // Reset all state
        hasExploded = false;
        targetBuilding = null;
        lastPosition = transform.position;
        directionTimer = 0f;
        currentDirection = Vector3.zero; // Clear old direction
        transform.rotation = Quaternion.identity; // Reset rotation
    
        explosionRangeSqr = explosionRange * explosionRange;
    
        // Set speed based on drone type
        currentMoveSpeed = droneType == DroneType.Attacker ? moveSpeed * attackerSpeedMultiplier : moveSpeed;
    
        // Cache camera transform
        if (cameraTransform == null)
            cameraTransform = Camera.main.transform;
    
        PickNewDirection(); // Generate fresh random direction
    
        // Register with UI overlay
        if (uiOverlay == null)
            uiOverlay = FindObjectOfType<DroneUIOverlay>();
    
        uiOverlay?.RegisterDrone(this);
    }

    void Update()
    {
        if (hasExploded) return;
        directionTimer += Time.deltaTime;

        // Update distance from camera
        if (cameraTransform != null)
        {
            DistanceFromCamera = Vector3.Distance(cameraTransform.position, transform.position);
        }

        switch (droneType)
        {
            case DroneType.Wanderer:
                WandererBehavior();
                break;
            case DroneType.Attacker:
                AttackerBehavior();
                break;
            case DroneType.Friendly:
                FriendlyBehavior();
                break;
        }

        // Smooth rotation toward movement direction
        if (currentDirection.sqrMagnitude > 0.001f)
        {
            Quaternion targetRotation = Quaternion.LookRotation(currentDirection);
            transform.rotation = Quaternion.Lerp(transform.rotation, targetRotation, Time.deltaTime * turnSmoothness);
        }

        lastPosition = transform.position;
    }

    void WandererBehavior()
    {
        ZoneType currentZone = zoneScript.GetZoneByPosition(transform.position);
    
        if (currentZone == ZoneType.Red)
        {
            // Urgently steer AWAY from red zone center
            Vector3 awayFromCenter = (transform.position - zoneScript.transform.position).normalized;
            currentDirection = Vector3.Slerp(currentDirection, awayFromCenter, Time.deltaTime * turnSmoothness * 2f);
        }
        else if (currentZone == ZoneType.Orange)
        {
            // Gently steer toward safer areas
            Vector3 awayFromCenter = (transform.position - zoneScript.transform.position).normalized;
            currentDirection = Vector3.Slerp(currentDirection, awayFromCenter, Time.deltaTime * turnSmoothness);
        }

        MoveAndWander(wanderRadius);
    }

    void AttackerBehavior()
    {
        // Find target in red zone if not already assigned
        if (targetBuilding == null)
        {
            targetBuilding = FindNearestBuildingInRedZone();
        }

        if (targetBuilding != null)
        {
            // Check distance to target using squared distance for performance
            float distanceSqr = (targetBuilding.position - transform.position).sqrMagnitude;
            
            if (distanceSqr <= explosionRangeSqr && !hasExploded)
            {
                // Within explosion range - trigger blast
                ExplodeOnBuilding(targetBuilding);
                return;
            }

            // Move toward target with increased speed
            Vector3 toTarget = (targetBuilding.position - transform.position).normalized;
            currentDirection = Vector3.Slerp(currentDirection, toTarget, Time.deltaTime * turnSmoothness * 2f);
            transform.position += currentDirection * (currentMoveSpeed * Time.deltaTime);
        }
        else
        {
            // Wander toward red zone with increased speed
            Vector3 towardCenter = (zoneScript.transform.position - transform.position).normalized;
            currentDirection = Vector3.Slerp(currentDirection, towardCenter, Time.deltaTime * turnSmoothness);
            transform.position += currentDirection * (currentMoveSpeed * Time.deltaTime);
        }
    }

    void FriendlyBehavior()
    {
        ZoneType currentZone = zoneScript.GetZoneByPosition(transform.position);
        
        if (currentZone == ZoneType.Red)
        {
            // Move toward green zone
            Vector3 toGreen = (zoneScript.transform.position - transform.position).normalized;
            Vector3 awayFromCenter = -toGreen;
            currentDirection = Vector3.Slerp(currentDirection, awayFromCenter, Time.deltaTime * turnSmoothness * 2f);
            transform.position += currentDirection * (moveSpeed * 1.5f * Time.deltaTime);
        }
        else if (currentZone == ZoneType.Green)
        {
            // Wander in green, occasionally return to check red
            if (directionTimer >= directionChangeInterval && Random.value > 0.7f)
            {
                Vector3 toCenter = (zoneScript.transform.position - transform.position).normalized;
                currentDirection = toCenter;
                directionTimer = 0f;
            }
            else
            {
                MoveAndWander(wanderRadius);
            }
        }
        else
        {
            MoveAndWander(wanderRadius * 0.7f);
        }
    }

    void MoveAndWander(float radius)
    {
        Vector3 movement = currentDirection * (moveSpeed * Time.deltaTime);
        transform.position += movement;

        if (Vector3.Distance(spawnPosition, transform.position) > radius)
        {
            Vector3 toCenter = (spawnPosition - transform.position).normalized;
            currentDirection = Vector3.Slerp(currentDirection, toCenter, Time.deltaTime * turnSmoothness);
        }

        if (directionTimer >= directionChangeInterval)
        {
            PickNewDirection();
            directionTimer = 0f;
        }
    }

    void PickNewDirection()
    {
        Vector3 randomDirection = Random.insideUnitSphere;
        randomDirection.y = 0f;
        if (randomDirection.sqrMagnitude < 0.1f)
            randomDirection = Vector3.forward;

        currentDirection = randomDirection.normalized;
    }

    Transform FindNearestBuildingInRedZone()
    {
        if (buildings == null || buildings.Count == 0)
            return null;

        Transform nearest = null;
        float minDistanceSqr = Mathf.Infinity;

        foreach (Transform building in buildings)
        {
            if (building == null) continue;
            
            if (zoneScript.GetZoneByPosition(building.position) == ZoneType.Red)
            {
                float distanceSqr = (transform.position - building.position).sqrMagnitude;
                if (distanceSqr < minDistanceSqr)
                {
                    minDistanceSqr = distanceSqr;
                    nearest = building;
                }
            }
        }

        return nearest;
    }

    void ExplodeOnBuilding(Transform building)
    {
        hasExploded = true;

        ExplosionPool.Instance?.PlayFireBlast(transform.position);

        Debug.Log($"Attacker drone exploded on {building.name} for {buildingDamage} damage!");
        ReturnToPool();
    }

    public void Kill()
    {
        ExplosionPool.Instance?.PlayShockBlast(transform.position);
        ReturnToPool();
    }

    void ReturnToPool()
    {
        DroneSpawner.Instance?.ReturnDrone(this);
    }

    public void ResetState()
    {
        // Core state
        hasExploded = false;
        targetBuilding = null;
    
        // Movement state
        currentDirection = Vector3.zero;
        directionTimer = 0f;
        currentMoveSpeed = 0f;
    
        // Cached values
        DistanceFromCamera = 0f;
        lastPosition = Vector3.zero;
    
        // Transform
        transform.rotation = Quaternion.identity;
    
        // Unregister from UI
        uiOverlay?.UnregisterDrone(this);
    }

}
