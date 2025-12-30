using UnityEngine;

public enum ZoneType
{
    Red,
    Orange,
    Green,
    Outside
}

public class ZoneScript : MonoBehaviour
{
    [Header("Zone Distances (from center)")]
    [SerializeField] float redZoneDistance = 5f;
    [SerializeField] float orangeZoneDistance = 10f;
    [SerializeField] float greenZoneDistance = 20f;
    [SerializeField] float zoneHeight = 5f;
    [SerializeField] float wallThickness = 0.1f; // Thickness of zone walls

    [Header("Visualization")]
    [SerializeField] bool showZones = true;
    [SerializeField] Color redColor = new Color(1f, 0f, 0f, 0.3f);
    [SerializeField] Color orangeColor = new Color(1f, 0.5f, 0f, 0.3f);
    [SerializeField] Color greenColor = new Color(0f, 1f, 0f, 0.3f);
    [SerializeField] int visualizationLayer = 0; // Layer for zone visuals (set to ignore from specific cameras)

    private GameObject redZone, orangeZone, greenZone;

    void Start()
    {
        if (showZones)
        {
            CreateZoneVisualization();
        }
    }

    void CreateZoneVisualization()
    {
        // Red zone is a solid cube
        redZone = CreateSolidZone("RedZone", redZoneDistance, redColor);
        
        // Orange zone is a hollow shell between red and orange boundaries
        orangeZone = CreateHollowShell("OrangeZone", redZoneDistance, orangeZoneDistance, orangeColor);
        
        // Green zone is a hollow shell between orange and green boundaries
        greenZone = CreateHollowShell("GreenZone", orangeZoneDistance, greenZoneDistance, greenColor);
    }

    GameObject CreateSolidZone(string name, float size, Color color)
    {
        GameObject zone = GameObject.CreatePrimitive(PrimitiveType.Cube);
        zone.name = name;
        zone.transform.position = transform.position;
        zone.transform.localScale = new Vector3(size * 2f, zoneHeight, size * 2f);
        zone.transform.SetParent(transform);
        zone.layer = visualizationLayer; // Apply layer
        
        Destroy(zone.GetComponent<Collider>());
        
        Material mat = CreateTransparentMaterial(color);
        zone.GetComponent<Renderer>().material = mat;
        
        return zone;
    }

    GameObject CreateHollowShell(string name, float innerSize, float outerSize, Color color)
    {
        GameObject shell = new GameObject(name);
        shell.transform.position = transform.position;
        shell.transform.SetParent(transform);
        shell.layer = visualizationLayer; // Apply layer

        float halfHeight = zoneHeight * 0.5f;
        float outerHalf = outerSize;
        float innerHalf = innerSize;
        float frameThickness = outerSize - innerSize;

        // Top frame (4 strips)
        CreateWall(shell, "TopFront", new Vector3(0, halfHeight, outerHalf - frameThickness/2f), 
            new Vector3(outerSize * 2f, wallThickness, frameThickness), color);
        CreateWall(shell, "TopBack", new Vector3(0, halfHeight, -outerHalf + frameThickness/2f), 
            new Vector3(outerSize * 2f, wallThickness, frameThickness), color);
        CreateWall(shell, "TopRight", new Vector3(outerHalf - frameThickness/2f, halfHeight, 0), 
            new Vector3(frameThickness, wallThickness, (innerSize * 2f)), color);
        CreateWall(shell, "TopLeft", new Vector3(-outerHalf + frameThickness/2f, halfHeight, 0), 
            new Vector3(frameThickness, wallThickness, (innerSize * 2f)), color);

        // Bottom frame (same as top, just at -halfHeight)
        CreateWall(shell, "BottomFront", new Vector3(0, -halfHeight, outerHalf - frameThickness/2f), 
            new Vector3(outerSize * 2f, wallThickness, frameThickness), color);
        CreateWall(shell, "BottomBack", new Vector3(0, -halfHeight, -outerHalf + frameThickness/2f), 
            new Vector3(outerSize * 2f, wallThickness, frameThickness), color);
        CreateWall(shell, "BottomRight", new Vector3(outerHalf - frameThickness/2f, -halfHeight, 0), 
            new Vector3(frameThickness, wallThickness, (innerSize * 2f)), color);
        CreateWall(shell, "BottomLeft", new Vector3(-outerHalf + frameThickness/2f, -halfHeight, 0), 
            new Vector3(frameThickness, wallThickness, (innerSize * 2f)), color);

        // Side walls
        CreateWall(shell, "Front", new Vector3(0, 0, outerHalf), new Vector3(outerSize * 2f, zoneHeight, wallThickness), color);
        CreateWall(shell, "Back", new Vector3(0, 0, -outerHalf), new Vector3(outerSize * 2f, zoneHeight, wallThickness), color);
        CreateWall(shell, "Right", new Vector3(outerHalf, 0, 0), new Vector3(wallThickness, zoneHeight, outerSize * 2f), color);
        CreateWall(shell, "Left", new Vector3(-outerHalf, 0, 0), new Vector3(wallThickness, zoneHeight, outerSize * 2f), color);

        return shell;
    }

    void CreateWall(GameObject parent, string name, Vector3 localPos, Vector3 scale, Color color)
    {
        GameObject wall = GameObject.CreatePrimitive(PrimitiveType.Cube);
        wall.name = name;
        wall.transform.SetParent(parent.transform);
        wall.transform.localPosition = localPos;
        wall.transform.localScale = scale;
        wall.layer = visualizationLayer; // Apply layer
        
        Destroy(wall.GetComponent<Collider>());
        
        Material mat = CreateTransparentMaterial(color);
        wall.GetComponent<Renderer>().material = mat;
    }

    Material CreateTransparentMaterial(Color color)
    {
        Material mat = new Material(Shader.Find("Standard"));
        mat.SetFloat("_Mode", 3); // Transparent mode
        mat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
        mat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
        mat.SetInt("_ZWrite", 0);
        mat.DisableKeyword("_ALPHATEST_ON");
        mat.EnableKeyword("_ALPHABLEND_ON");
        mat.DisableKeyword("_ALPHAPREMULTIPLY_ON");
        mat.renderQueue = 3000;
        mat.SetColor("_Color", color);
        
        return mat;
    }

    public ZoneType GetZoneByPosition(Vector3 position)
    {
        float distance = Vector3.Distance(transform.position, position);

        if (distance <= redZoneDistance)
            return ZoneType.Red;
        else if (distance <= orangeZoneDistance)
            return ZoneType.Orange;
        else if (distance <= greenZoneDistance)
            return ZoneType.Green;
        else
            return ZoneType.Outside;
    }

    public Vector3 GetRandomPositionInZone(ZoneType zoneType)
    {
        float minRadius = 0f;
        float maxRadius = 0f;

        switch (zoneType)
        {
            case ZoneType.Red:
                maxRadius = redZoneDistance;
                break;
            case ZoneType.Orange:
                minRadius = redZoneDistance;
                maxRadius = orangeZoneDistance;
                break;
            case ZoneType.Green:
                minRadius = orangeZoneDistance;
                maxRadius = greenZoneDistance;
                break;
        }

        Vector2 randomCircle = Random.insideUnitCircle.normalized * Random.Range(minRadius, maxRadius);
        return transform.position + new Vector3(randomCircle.x, 0f, randomCircle.y);
    }

    public bool IsInZone(Vector3 position, ZoneType zoneType)
    {
        return GetZoneByPosition(position) == zoneType;
    }

    public float GetZoneRadius(ZoneType zoneType)
    {
        switch (zoneType)
        {
            case ZoneType.Red:
                return redZoneDistance;
            case ZoneType.Orange:
                return orangeZoneDistance;
            case ZoneType.Green:
                return greenZoneDistance;
            default:
                return 0f;
        }
    }

    void OnDestroy()
    {
        if (redZone != null) Destroy(redZone);
        if (orangeZone != null) Destroy(orangeZone);
        if (greenZone != null) Destroy(greenZone);
    }
}
