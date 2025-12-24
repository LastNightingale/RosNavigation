using UnityEngine;
using System.Collections.Generic;
using Newtonsoft.Json.Linq;

/// <summary>
///    A* (  +  waypoints)
///   /plan   Python
/// </summary>
public class PathVisualizer : MonoBehaviour
{
    [Header("ROS Connection")]
    [SerializeField] private ROSBridgeWebSocket rosBridge;

    [Header("Path Visualization")]
    [SerializeField] private GameObject pathLineObject; // GameObject  LineRenderer
    [SerializeField] private Color pathColor = Color.green;
    [SerializeField] private float pathWidth = 0.1f;

    [Header("Waypoint Visualization")]
    [SerializeField] private bool showWaypoints = true;
    [SerializeField] private GameObject waypointPrefab; // Prefab  waypoint 
    [SerializeField] private Color waypointColor = Color.yellow;
    [SerializeField] private float waypointSize = 0.15f;

    private LineRenderer pathLine;
    private List<GameObject> waypointMarkers = new List<GameObject>();

    async void Start()
    {
        SetupPathLine();

        if (rosBridge != null)
        {
            await rosBridge.Subscribe("/plan", "nav_msgs/Path");
            rosBridge.OnMessageReceived += OnROSMessageReceived;
            Debug.Log(" PathVisualizer:   /plan");
        }
        else
        {
            Debug.LogError(" PathVisualizer: ROSBridge  !");
        }
    }

    void SetupPathLine()
    {
        if (pathLineObject == null)
        {
            pathLineObject = new GameObject("PlannedPathLine");
            pathLineObject.transform.parent = transform;
        }

        pathLine = pathLineObject.GetComponent<LineRenderer>();
        if (pathLine == null)
        {
            pathLine = pathLineObject.AddComponent<LineRenderer>();
        }

        pathLine.startWidth = pathWidth;
        pathLine.endWidth = pathWidth;
        pathLine.startColor = pathColor;
        pathLine.endColor = pathColor;
        pathLine.material = new Material(Shader.Find("Sprites/Default"));
        pathLine.useWorldSpace = true;
        pathLine.positionCount = 0;

        pathLine.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        pathLine.receiveShadows = false;
    }

    void OnROSMessageReceived(string topic, JObject message)
    {
        Debug.Log($" PathVisualizer.OnROSMessageReceived: topic='{topic}'");

        if (topic == "/plan")
        {
            Debug.Log(" topic == /plan,  HandlePathMessage");
            HandlePathMessage(message);
        }
        else
        {
            Debug.LogWarning($" topic != /plan (: '{topic}')");
        }
    }

    void HandlePathMessage(JObject message)
    {
        try
        {
            Debug.Log(" HandlePathMessage ");

            ClearPath();

            JArray poses = message["poses"] as JArray;
            Debug.Log($"  poses: {poses?.Count ?? 0}");

            if (poses == null || poses.Count == 0)
            {
                Debug.LogWarning("   ");
                return;
            }

            List<Vector3> pathPoints = new List<Vector3>();

            foreach (var poseStamped in poses)
            {
                float ros_x = poseStamped["pose"]["position"]["x"].Value<float>();
                float ros_y = poseStamped["pose"]["position"]["y"].Value<float>();
                float ros_z = poseStamped["pose"]["position"]["z"]?.Value<float>() ?? 0f;

                Vector3 unityPos = new Vector3(-ros_y, ros_z + 0.1f, ros_x); // +0.1  
                pathPoints.Add(unityPos);
            }

            Debug.Log($"  {pathPoints.Count} ");
            Debug.Log($"   : {pathPoints[0]}");
            Debug.Log($"   : {pathPoints[pathPoints.Count - 1]}");

            DrawPath(pathPoints);

            Debug.Log($"  : {pathPoints.Count} waypoints");
        }
        catch (System.Exception e)
        {
            Debug.LogError($"   : {e.Message}");
            Debug.LogError($"   Stack trace: {e.StackTrace}");
        }
    }

    void DrawPath(List<Vector3> points)
    {
        if (points.Count < 2)
        {
            Debug.LogWarning("     ");
            return;
        }

        pathLine.positionCount = points.Count;
        pathLine.SetPositions(points.ToArray());

        if (showWaypoints)
        {
            DrawWaypoints(points);
        }
    }

    void DrawWaypoints(List<Vector3> points)
    {
        foreach (Vector3 point in points)
        {
            GameObject waypoint;

            if (waypointPrefab != null)
            {
                waypoint = Instantiate(waypointPrefab, point, Quaternion.identity, transform);
            }
            else
            {
                waypoint = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                waypoint.transform.position = point;
                waypoint.transform.localScale = Vector3.one * waypointSize;
                waypoint.transform.parent = transform;

                var renderer = waypoint.GetComponent<Renderer>();
                renderer.material = new Material(Shader.Find("Standard"));
                renderer.material.color = waypointColor;

                var collider = waypoint.GetComponent<Collider>();
                if (collider != null)
                    Destroy(collider);

                waypoint.name = "Waypoint";
            }

            waypointMarkers.Add(waypoint);
        }
    }

    /// <summary>
    ///   
    /// </summary>
    public void ClearPath()
    {
        if (pathLine != null)
        {
            pathLine.positionCount = 0;
        }

        foreach (var marker in waypointMarkers)
        {
            if (marker != null)
                Destroy(marker);
        }
        waypointMarkers.Clear();
    }

    void OnDestroy()
    {
        ClearPath();
    }
}
