using UnityEngine;
using TMPro;
using UnityEngine.UI;
using Newtonsoft.Json.Linq;
using System.Threading.Tasks;
using System.Collections.Generic;

/// <summary>
///   
/// </summary>
public enum NavigationState
{
    Idle,
    Planning,
    Navigating,
    GoalReached,
    Error
}

/// <summary>
///  UI        
///   ROS topics    
/// </summary>
public class NavigationUI : MonoBehaviour
{
    [Header("ROS Connection")]
    [SerializeField] private ROSBridgeWebSocket rosBridge;

    [Header("ROS Topics")]
    [SerializeField] private string odomTopic = "/odom";
    [SerializeField] private string cmdVelTopic = "/cmd_vel";
    [SerializeField] private string pathTopic = "/plan";
    [SerializeField] private string goalTopic = "/goal_pose";
    [SerializeField] private string waypointIndexTopic = "/current_waypoint_index";

    [Header("UI Elements")]
    public TextMeshProUGUI statusText;
    public TextMeshProUGUI positionText;
    public TextMeshProUGUI velocityText;
    public TextMeshProUGUI pathInfoText;
    public TextMeshProUGUI navigationMetricsText;
    public Image statusBackground;

    [Header("Visualization")]
    public Transform robot;
    public Transform goalMarker;

    [Header("Colors")]
    public Color colorIdle = new Color(0.5f, 0.5f, 0.5f, 0.8f);      // 
    public Color colorPlanning = new Color(0.2f, 0.6f, 1f, 0.8f);    // 
    public Color colorNavigating = new Color(0.2f, 0.8f, 0.3f, 0.8f); // 
    public Color colorReached = new Color(0.3f, 1f, 0.3f, 0.8f);      // -
    public Color colorError = new Color(1f, 0.3f, 0.3f, 0.8f);        // 

    public NavigationState currentState = NavigationState.Idle;

    private Vector3 robotPosition = Vector3.zero;
    private float robotYaw = 0f;
    private float linearVelocity = 0f;
    private float angularVelocity = 0f;
    private Vector3 goalPosition = Vector3.zero;
    private bool hasGoal = false;
    private List<Vector3> currentPath = new List<Vector3>();

    private float distanceToGoal = 0f;
    private float navigationStartTime = 0f;
    private float elapsedTime = 0f;
    private int totalWaypoints = 0;
    private int currentWaypoint = 0;
    private float totalPathLength = 0f;

    private volatile bool updateUIFlag = false;

    async void Start()
    {
        if (rosBridge == null)
        {
            rosBridge = FindObjectOfType<ROSBridgeWebSocket>();
            if (rosBridge == null)
            {
                Debug.LogError(" NavigationUI: ROSBridge  !");
                UpdateStatus(NavigationState.Error, "ROSBridge  ");
                return;
            }
        }

        if (robot == null)
        {
            GameObject robotObj = GameObject.FindGameObjectWithTag("Robot");
            if (robotObj != null)
                robot = robotObj.transform;
        }


        while (!rosBridge.IsConnected())
        {
            await Task.Delay(100);
        }

        Debug.Log(" NavigationUI:   ROS topics...");

        await SubscribeToTopics();

        UpdateStatus(NavigationState.Idle, "  ");

        Debug.Log(" NavigationUI:   !");
    }

    async Task SubscribeToTopics()
    {
        await rosBridge.Subscribe(odomTopic, "nav_msgs/Odometry");

        await rosBridge.Subscribe(cmdVelTopic, "geometry_msgs/Twist");

        await rosBridge.Subscribe(pathTopic, "nav_msgs/Path");

        await rosBridge.Subscribe(goalTopic, "geometry_msgs/PoseStamped");

        await rosBridge.Subscribe(waypointIndexTopic, "std_msgs/Int32");

        rosBridge.OnMessageReceived += OnROSMessageReceived;
    }

    void OnROSMessageReceived(string topic, JObject message)
    {
        try
        {
            if (topic == odomTopic)
            {
                HandleOdometry(message);
            }
            else if (topic == cmdVelTopic)
            {
                HandleCmdVel(message);
            }
            else if (topic == pathTopic)
            {
                HandlePath(message);
            }
            else if (topic == goalTopic)
            {
                HandleGoal(message);
            }
            else if (topic == waypointIndexTopic)
            {
                HandleWaypointIndex(message);
            }
        }
        catch (System.Exception e)
        {
            Debug.LogWarning($"NavigationUI:   {topic}: {e.Message}");
        }
    }

    void HandleOdometry(JObject message)
    {
        var pose = message["pose"]?["pose"];
        if (pose != null)
        {
            float x = pose["position"]?["x"]?.Value<float>() ?? 0f;
            float y = pose["position"]?["y"]?.Value<float>() ?? 0f;

            robotPosition = new Vector3(-y, 0f, x);

            float qz = pose["orientation"]?["z"]?.Value<float>() ?? 0f;
            float qw = pose["orientation"]?["w"]?.Value<float>() ?? 1f;
            robotYaw = Mathf.Atan2(2f * qz * qw, 1f - 2f * qz * qz) * Mathf.Rad2Deg;

            updateUIFlag = true;
        }
    }

    void HandleCmdVel(JObject message)
    {
        linearVelocity = message["linear"]?["x"]?.Value<float>() ?? 0f;
        angularVelocity = message["angular"]?["z"]?.Value<float>() ?? 0f;

        if (hasGoal && Mathf.Abs(linearVelocity) > 0.01f)
        {
            if (currentState != NavigationState.Navigating)
            {
                UpdateStatus(NavigationState.Navigating, "  ");
                navigationStartTime = Time.time;
            }
        }

        updateUIFlag = true;
    }

    void HandlePath(JObject message)
    {
        var poses = message["poses"];
        if (poses != null && poses.Type == JTokenType.Array)
        {
            currentPath.Clear();
            currentWaypoint = 0; //  waypoint   
            totalPathLength = 0f;

            Vector3 prevPoint = Vector3.zero;
            bool first = true;

            foreach (var poseStamped in poses)
            {
                var pose = poseStamped["pose"];
                if (pose != null)
                {
                    float x = pose["position"]?["x"]?.Value<float>() ?? 0f;
                    float y = pose["position"]?["y"]?.Value<float>() ?? 0f;

                    Vector3 point = new Vector3(-y, 0.1f, x); // 0.1f   
                    currentPath.Add(point);

                    if (!first)
                    {
                        totalPathLength += Vector3.Distance(prevPoint, point);
                    }
                    prevPoint = point;
                    first = false;
                }
            }

            totalWaypoints = currentPath.Count;

            UpdatePathVisualization();

            if (totalWaypoints > 0)
            {
                UpdateStatus(NavigationState.Planning, " ");
            }

            updateUIFlag = true;
        }
    }

    void HandleGoal(JObject message)
    {
        var pose = message["pose"];
        if (pose != null)
        {
            float x = pose["position"]?["x"]?.Value<float>() ?? 0f;
            float y = pose["position"]?["y"]?.Value<float>() ?? 0f;

            goalPosition = new Vector3(-y, 0f, x);
            hasGoal = true;

            currentWaypoint = 0;

            if (goalMarker != null)
            {
                goalMarker.position = new Vector3(goalPosition.x, 0.3f, goalPosition.z);
                goalMarker.gameObject.SetActive(true);
            }

            UpdateStatus(NavigationState.Planning, "  ");
            updateUIFlag = true;
        }
    }

    void HandleWaypointIndex(JObject message)
    {
        int index = message["data"]?.Value<int>() ?? 0;

        currentWaypoint = index;

        UpdatePathVisualization();

        updateUIFlag = true;
    }

    void Update()
    {

        if (hasGoal)
        {
            distanceToGoal = CalculateRemainingPathDistance();

            if (distanceToGoal < 0.15f && currentState == NavigationState.Navigating)
            {
                UpdateStatus(NavigationState.GoalReached, " !");
            }

            if (currentState == NavigationState.Navigating || currentState == NavigationState.Planning)
            {
                elapsedTime = Time.time - navigationStartTime;
            }
        }


        UpdateUIDisplay();
    }

    void UpdateUIDisplay()
    {
        if (statusText != null)
        {
            string statusStr = currentState switch
            {
                NavigationState.Idle => "",
                NavigationState.Planning => "",
                NavigationState.Navigating => "",
                NavigationState.GoalReached => "  ",
                NavigationState.Error => " ",
                _ => ""
            };
            statusText.text = $"<b>{statusStr}</b>";
        }

        if (positionText != null)
        {
            positionText.text =
                $"<b>:</b>\n" +
                $"X: {robotPosition.x:F2} \n" +
                $"Z: {robotPosition.z:F2} \n" +
                $"Yaw: {robotYaw:F1}";
        }

        if (velocityText != null)
        {
            velocityText.text =
                $"<b>:</b>\n" +
                $": {linearVelocity:F2} /\n" +
                $": {angularVelocity:F2} /";
        }

        if (pathInfoText != null && hasGoal)
        {
            pathInfoText.text =
                $"<b>:</b>\n" +
                $"Waypoints: {currentWaypoint}/{totalWaypoints}\n" +
                $": {totalPathLength:F2} \n" +
                $" : {distanceToGoal:F2} ";
        }

        if (navigationMetricsText != null && hasGoal && totalPathLength > 0f)
        {
            float traveledDistance = totalPathLength - distanceToGoal;
            float avgSpeed = elapsedTime > 0 ? traveledDistance / elapsedTime : 0f;
            float progress = Mathf.Clamp01(traveledDistance / totalPathLength) * 100f;

            navigationMetricsText.text =
                $"<b>:</b>\n" +
                $": {elapsedTime:F1} \n" +
                $": {traveledDistance:F2} \n" +
                $" : {avgSpeed:F2} /\n" +
                $": {progress:F0}%";
        }
        else if (navigationMetricsText != null)
        {
            navigationMetricsText.text = "";
        }
    }

    void UpdatePathVisualization()
    {


        // // :  () ->  ()


    }

    /// <summary>
    ///           waypoints
    /// </summary>
    float CalculateRemainingPathDistance()
    {
        if (currentPath.Count == 0)
        {
            return Vector3.Distance(
                new Vector3(robotPosition.x, 0f, robotPosition.z),
                goalPosition
            );
        }

        float remaining = 0f;

        int targetWaypoint = currentWaypoint + 1;

        if (targetWaypoint < currentPath.Count)
        {
            remaining = Vector3.Distance(
                new Vector3(robotPosition.x, 0f, robotPosition.z),
                new Vector3(currentPath[targetWaypoint].x, 0f, currentPath[targetWaypoint].z)
            );

            for (int i = targetWaypoint; i < currentPath.Count - 1; i++)
            {
                remaining += Vector3.Distance(
                    new Vector3(currentPath[i].x, 0f, currentPath[i].z),
                    new Vector3(currentPath[i + 1].x, 0f, currentPath[i + 1].z)
                );
            }
        }
        else
        {
            remaining = Vector3.Distance(
                new Vector3(robotPosition.x, 0f, robotPosition.z),
                new Vector3(currentPath[currentPath.Count - 1].x, 0f, currentPath[currentPath.Count - 1].z)
            );
        }

        return remaining;
    }

    void UpdateStatus(NavigationState newState, string message)
    {
        currentState = newState;

        if (statusBackground != null)
        {
            statusBackground.color = currentState switch
            {
                NavigationState.Idle => colorIdle,
                NavigationState.Planning => colorPlanning,
                NavigationState.Navigating => colorNavigating,
                NavigationState.GoalReached => colorReached,
                NavigationState.Error => colorError,
                _ => colorIdle
            };
        }

        Debug.Log($"NavigationUI: {newState} - {message}");
    }

    void OnDestroy()
    {
        if (rosBridge != null)
        {
            rosBridge.OnMessageReceived -= OnROSMessageReceived;
        }
    }
}
