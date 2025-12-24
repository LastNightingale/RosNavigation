using UnityEngine;
using System.Threading.Tasks;
using Newtonsoft.Json.Linq;
using System.Collections.Generic;

/// <summary>
///  2D Occupancy Grid  Unity   Nav2
///     /map
/// </summary>
public class OccupancyGridMapper : MonoBehaviour
{
    [Header("ROS Connection")]
    [SerializeField] private ROSBridgeWebSocket rosBridge;
    [SerializeField] private string mapTopic = "/map";
    [SerializeField] private string mapMetadataTopic = "/map_metadata";

    [Header("Map Parameters")]
    [Tooltip("   ()")]
    [SerializeField] private float resolution = 0.05f; // 5cm per cell

    [Tooltip("  ()")]
    [SerializeField] private float mapWidth = 20f;
    [SerializeField] private float mapHeight = 20f;

    [Tooltip("   Unity ")]
    [SerializeField] private Vector3 mapCenter = Vector3.zero;

    [Tooltip("  (Y coordinate  Unity)")]
    [SerializeField] private float scanHeight = 0.5f;

    [Header("Scan Settings")]
    [SerializeField] private LayerMask obstacleLayer = -1;
    [SerializeField] private bool updateDynamic = false; //   ?
    [SerializeField] private float updateRate = 1f; // Hz ( dynamic)
    [SerializeField] private bool republishStatic = true; //    
    [SerializeField] private float republishRate = 0.5f; // Hz   

    [Header("Visualization")]
    [SerializeField] private bool showGizmos = true;
    [SerializeField] private bool showDebugRays = false;
    [SerializeField] private bool debugLogOccupied = false; //  occupied 

    private int gridWidth;  //    X
    private int gridHeight; //    Z
    private sbyte[] mapData; // Occupancy grid: -1=unknown, 0=free, 100=occupied
    private bool mapReady = false;
    private float lastUpdateTime = 0f;

    async void Start()
    {
        if (rosBridge == null)
        {
            rosBridge = FindObjectOfType<ROSBridgeWebSocket>();
            if (rosBridge == null)
            {
                Debug.LogError(" OccupancyGridMapper: ROSBridge  !");
                return;
            }
        }

        while (!rosBridge.IsConnected())
        {
            await Task.Delay(100);
        }

        Debug.Log(" OccupancyGridMapper:  ...");

        await rosBridge.Advertise(mapTopic, "nav_msgs/OccupancyGrid");
        await rosBridge.Advertise(mapMetadataTopic, "nav_msgs/MapMetaData");
        await Task.Delay(500);

        BuildMap();

        PublishMap();
        PublishMapMetadata();

        mapReady = true;
        Debug.Log($" OccupancyGridMapper:   ({gridWidth}x{gridHeight} )");
    }

    void Update()
    {
        if (!mapReady) return;

        if (updateDynamic && Time.time - lastUpdateTime >= 1f / updateRate)
        {
            BuildMap();
            PublishMap();
            lastUpdateTime = Time.time;
        }
        else if (republishStatic && Time.time - lastUpdateTime >= 1f / republishRate)
        {
            PublishMap();
            PublishMapMetadata();
            lastUpdateTime = Time.time;
        }
    }

    /// <summary>
    ///  occupancy grid  Unity 
    /// </summary>
    void BuildMap()
    {
        gridWidth = Mathf.CeilToInt(mapWidth / resolution);
        gridHeight = Mathf.CeilToInt(mapHeight / resolution);
        mapData = new sbyte[gridWidth * gridHeight];

        Vector3 startPos = mapCenter - new Vector3(mapWidth / 2f, 0, mapHeight / 2f);

        for (int y = 0; y < gridHeight; y++)
        {
            for (int x = 0; x < gridWidth; x++)
            {
                Vector3 cellCenter = startPos + new Vector3(
                    x * resolution + resolution / 2f,
                    scanHeight,
                    y * resolution + resolution / 2f
                );

                bool occupied = IsOccupied(cellCenter);

                int index = y * gridWidth + x;
                mapData[index] = occupied ? (sbyte)100 : (sbyte)0;

                if (showDebugRays)
                {
                    Debug.DrawRay(cellCenter, Vector3.up * 0.1f, occupied ? Color.red : Color.green, 1f);
                }
            }
        }

        DebugPrintOccupiedCells();
    }

    /// <summary>
    /// DEBUG:   occupied     Python
    /// </summary>
    void DebugPrintOccupiedCells(int maxCells = 50)
    {
        if (mapData == null) return;

        Debug.Log("\n DEBUG: Occupied cells (Unity perspective):");
        Debug.Log($"Map size: {gridWidth}x{gridHeight}, resolution={resolution}m");
        Debug.Log($"Map center (Unity): ({mapCenter.x:F2}, {mapCenter.z:F2})");

        float origin_ros_x = mapCenter.z - mapHeight / 2f;
        float origin_ros_y = -(mapCenter.x - mapWidth / 2f);  //  
        Debug.Log($"Origin (ROS): ({origin_ros_x:F2}, {origin_ros_y:F2})");

        var occupiedCells = new System.Collections.Generic.List<string>();
        Vector3 startPos = mapCenter - new Vector3(mapWidth / 2f, 0, mapHeight / 2f);

        for (int y = 0; y < gridHeight; y++)
        {
            for (int x = 0; x < gridWidth; x++)
            {
                int index = y * gridWidth + x;
                if (mapData[index] >= 50) // Occupied threshold
                {
                    Vector3 cellCenter = startPos + new Vector3(
                        x * resolution + resolution / 2f,
                        scanHeight,
                        y * resolution + resolution / 2f
                    );
                    float unity_x = cellCenter.x;
                    float unity_z = cellCenter.z;

                    float ros_x = origin_ros_x + (y + 0.5f) * resolution;  //  Unity Z   ROS X 
                    float ros_y = origin_ros_y - (x + 0.5f) * resolution;  //  Unity X   ROS Y !

                    float ros_x_direct = unity_z;   // ROS X = Unity Z
                    float ros_y_direct = -unity_x;  // ROS Y = -Unity X

                    float check_unity_x = -ros_y;
                    float check_unity_z = ros_x;

                    occupiedCells.Add($"Grid({x:D3},{y:D3}) Unity({unity_x:F2},{unity_z:F2}) " +
                                      $"ROS({ros_x:F2},{ros_y:F2}) Direct({ros_x_direct:F2},{ros_y_direct:F2}) " +
                                      $"Check({check_unity_x:F2},{check_unity_z:F2})");
                }
            }
        }

        Debug.Log($"Total occupied cells: {occupiedCells.Count}");
        Debug.Log($"\nFirst {Mathf.Min(maxCells, occupiedCells.Count)} occupied cells:");
        for (int i = 0; i < Mathf.Min(maxCells, occupiedCells.Count); i++)
        {
            Debug.Log(occupiedCells[i]);
        }
        if (occupiedCells.Count > maxCells)
        {
            Debug.Log($"... and {occupiedCells.Count - maxCells} more");
        }
    }

    /// <summary>
    ///     
    /// </summary>
    bool IsOccupied(Vector3 position)
    {
        float checkRadius = resolution * 0.6f; //     (3  resolution=5)

        bool hit = Physics.CheckSphere(position, checkRadius, obstacleLayer);

        if (debugLogOccupied && hit)
        {
            Debug.Log($"Occupied at Unity({position.x:F2}, {position.z:F2}), radius={checkRadius:F3}m");
        }

        return hit;
    }

    /// <summary>
    ///    ROS
    /// </summary>
    void PublishMap()
    {
        if (mapData == null || !rosBridge.IsConnected()) return;

        var stamp = ROSMessages.Header.Stamp.Now();

        var message = new
        {
            header = new
            {
                stamp = new { sec = stamp.sec, nanosec = stamp.nanosec },
                frame_id = "map"
            },
            info = new
            {
                map_load_time = new { sec = stamp.sec, nanosec = stamp.nanosec },
                resolution = (double)resolution,
                width = (uint)gridWidth,
                height = (uint)gridHeight,
                origin = new
                {
                    position = new
                    {
                        x = (double)(mapCenter.z - mapHeight / 2f),  // ROS X = Unity Z ( )
                        y = (double)-(mapCenter.x - mapWidth / 2f),  // ROS Y = -Unity X ( )  
                        z = 0.0
                    },
                    orientation = new
                    {
                        x = 0.0,
                        y = 0.0,
                        z = 0.0,
                        w = 1.0
                    }
                }
            },
            data = mapData
        };

        rosBridge.Publish(mapTopic, "nav_msgs/OccupancyGrid", JObject.FromObject(message));
    }

    /// <summary>
    ///   
    /// </summary>
    void PublishMapMetadata()
    {
        if (mapData == null || !rosBridge.IsConnected()) return;

        var stamp = ROSMessages.Header.Stamp.Now();

        var message = new
        {
            map_load_time = new { sec = stamp.sec, nanosec = stamp.nanosec },
            resolution = (double)resolution,
            width = (uint)gridWidth,
            height = (uint)gridHeight,
            origin = new
            {
                position = new
                {
                    x = (double)(mapCenter.z - mapHeight / 2f),
                    y = (double)-(mapCenter.x - mapWidth / 2f),  //  : -  +
                    z = 0.0
                },
                orientation = new
                {
                    x = 0.0,
                    y = 0.0,
                    z = 0.0,
                    w = 1.0
                }
            }
        };

        rosBridge.Publish(mapMetadataTopic, "nav_msgs/MapMetaData", JObject.FromObject(message));
    }

    /// <summary>
    /// Gizmos     Scene view
    /// </summary>
    void OnDrawGizmosSelected()
    {
        if (!showGizmos) return;

        Gizmos.color = Color.yellow;
        Vector3 center = mapCenter + Vector3.up * scanHeight;
        Gizmos.DrawWireCube(center, new Vector3(mapWidth, 0.1f, mapHeight));

        if (mapData != null && Application.isPlaying)
        {
            Vector3 startPos = mapCenter - new Vector3(mapWidth / 2f, 0, mapHeight / 2f);

            for (int y = 0; y < gridHeight; y += 5) //  5   
            {
                for (int x = 0; x < gridWidth; x += 5)
                {
                    int index = y * gridWidth + x;
                    if (mapData[index] == 100) // Occupied
                    {
                        Vector3 pos = startPos + new Vector3(
                            x * resolution,
                            scanHeight,
                            y * resolution
                        );
                        Gizmos.color = Color.red;
                        Gizmos.DrawCube(pos, Vector3.one * resolution);
                    }
                }
            }
        }
    }

    public void RebuildMap()
    {
        if (mapReady)
        {
            BuildMap();
            PublishMap();
            Debug.Log(" OccupancyGridMapper:  ");
        }
    }

    public void SetMapCenter(Vector3 newCenter)
    {
        mapCenter = newCenter;
        RebuildMap();
    }
}
