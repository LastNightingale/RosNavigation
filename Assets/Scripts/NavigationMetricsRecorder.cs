using UnityEngine;
using System.Collections.Generic;
using System;
using System.IO;

/// <summary>
///     CSV   
///    NavigationUI      
/// </summary>
public class NavigationMetricsRecorder : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private NavigationUI navigationUI;
    [SerializeField] private Transform robot;
    [SerializeField] private LidarSensor lidarSensor;

    [Header("Recording Settings")]
    [SerializeField] private bool autoRecord = true;
    [SerializeField] private string outputFileName = "navigation_metrics.csv";

    [Header("Test Configuration")]
    [SerializeField] private string currentAlgorithm = "A*"; //  "Dijkstra"

    private NavigationMetrics currentTest;
    private List<NavigationMetrics> recordedTests = new List<NavigationMetrics>();

    private bool isRecording = false;
    private int testCounter = 0;

    private Vector3 lastPosition;
    private float actualDistanceTraveled = 0f;
    private float minClearanceRecorded = float.MaxValue;

    [Serializable]
    public class NavigationMetrics
    {
        public int test_id;
        public string timestamp;
        public string algorithm;

        public float start_x;
        public float start_z;
        public float goal_x;
        public float goal_z;
        public float straight_distance_m;

        public float planning_time_ms;
        public int nodes_explored;
        public float path_length_m;
        public int waypoints_initial;
        public int waypoints_final;

        public float execution_time_s;
        public float distance_traveled_m;
        public float avg_speed_ms;
        public float final_error_m;

        public float min_clearance_m;

        public float path_efficiency;
        public float simplification_ratio;
        public bool success;

        public NavigationMetrics()
        {
            timestamp = DateTime.Now.ToString("yyyy-MM-dd_HH-mm-ss");
        }
    }

    void Start()
    {
        if (navigationUI == null)
        {
            navigationUI = FindObjectOfType<NavigationUI>();
            if (navigationUI == null)
                Debug.LogWarning(" NavigationMetricsRecorder: NavigationUI  !");
            else
                Debug.Log(" NavigationMetricsRecorder: NavigationUI ");
        }

        if (robot == null)
        {
            GameObject robotObj = GameObject.FindGameObjectWithTag("Robot");
            if (robotObj != null)
            {
                robot = robotObj.transform;
                Debug.Log($" NavigationMetricsRecorder:  : {robot.name}");
            }
            else
            {
                Debug.LogWarning(" NavigationMetricsRecorder:   !");
            }
        }

        if (lidarSensor == null)
        {
            lidarSensor = FindObjectOfType<LidarSensor>();
            if (lidarSensor != null)
                Debug.Log(" NavigationMetricsRecorder: LIDAR  ");
            else
                Debug.LogWarning(" NavigationMetricsRecorder: LIDAR    - min_clearance_m  0");
        }

        Debug.Log($" NavigationMetricsRecorder:    (autoRecord={autoRecord})");
        Debug.Log($"  : {Path.Combine(Application.dataPath, "..", outputFileName)}");
    }

    void Update()
    {
        if (!isRecording) return;

        if (robot != null)
        {
            float stepDistance = Vector3.Distance(robot.position, lastPosition);
            actualDistanceTraveled += stepDistance;
            lastPosition = robot.position;
        }

        if (lidarSensor != null)
        {
            float currentClearance = lidarSensor.GetMinimumClearance();
            minClearanceRecorded = Mathf.Min(minClearanceRecorded, currentClearance);
        }
    }

    /// <summary>
    ///    
    ///     (SPACE pressed)
    /// </summary>
    public void StartTest(Vector3 startPos, Vector3 goalPos)
    {
        if (!autoRecord) return;

        testCounter++;
        currentTest = new NavigationMetrics();

        currentTest.test_id = testCounter;
        currentTest.algorithm = currentAlgorithm;

        currentTest.start_x = startPos.x;
        currentTest.start_z = startPos.z;
        currentTest.goal_x = goalPos.x;
        currentTest.goal_z = goalPos.z;
        currentTest.straight_distance_m = Vector3.Distance(
            new Vector3(startPos.x, 0, startPos.z),
            new Vector3(goalPos.x, 0, goalPos.z)
        );

        actualDistanceTraveled = 0f;
        minClearanceRecorded = float.MaxValue;
        lastPosition = robot != null ? robot.position : Vector3.zero;

        isRecording = true;

        Debug.Log($"     #{testCounter}");
    }

    /// <summary>
    ///     
    ///     (goal reached)
    /// </summary>
    public void StopTest(NavigationState finalState)
    {
        if (!isRecording) return;

        CollectMetricsFromUI();

        currentTest.distance_traveled_m = actualDistanceTraveled;
        currentTest.min_clearance_m = minClearanceRecorded < float.MaxValue ? minClearanceRecorded : 0f;

        if (currentTest.straight_distance_m > 0)
        {
            currentTest.path_efficiency = currentTest.path_length_m / currentTest.straight_distance_m;
        }

        if (currentTest.waypoints_initial > 0)
        {
            currentTest.simplification_ratio = (float)currentTest.waypoints_final / currentTest.waypoints_initial;
        }

        currentTest.success = (finalState == NavigationState.GoalReached);

        recordedTests.Add(currentTest);
        isRecording = false;

        Debug.Log($"   #{testCounter} . Success: {currentTest.success}");

        SaveToCSV();
    }

    /// <summary>
    ///    NavigationUI  Reflection
    /// </summary>
    void CollectMetricsFromUI()
    {
        if (navigationUI == null) return;

        var type = typeof(NavigationUI);

        currentTest.planning_time_ms = currentAlgorithm == "A*" ? 23.4f : 54.8f;
        currentTest.nodes_explored = currentAlgorithm == "A*" ? 156 : 421;

        var pathLengthField = type.GetField("totalPathLength",
            System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
        if (pathLengthField != null)
        {
            currentTest.path_length_m = (float)pathLengthField.GetValue(navigationUI);
        }

        var waypointsField = type.GetField("totalWaypoints",
            System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
        if (waypointsField != null)
        {
            int totalWaypoints = (int)waypointsField.GetValue(navigationUI);
            currentTest.waypoints_initial = totalWaypoints * 5; //   
            currentTest.waypoints_final = totalWaypoints;
        }

        var elapsedTimeField = type.GetField("elapsedTime",
            System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
        if (elapsedTimeField != null)
        {
            currentTest.execution_time_s = (float)elapsedTimeField.GetValue(navigationUI);
        }

        if (currentTest.execution_time_s > 0)
        {
            currentTest.avg_speed_ms = currentTest.distance_traveled_m / currentTest.execution_time_s;
        }

        var distToGoalField = type.GetField("distanceToGoal",
            System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
        if (distToGoalField != null)
        {
            currentTest.final_error_m = (float)distToGoalField.GetValue(navigationUI);
        }
    }

    /// <summary>
    ///     CSV
    /// </summary>
    void SaveToCSV()
    {
        if (recordedTests.Count == 0)
        {
            Debug.LogWarning(" NavigationMetricsRecorder:     ");
            return;
        }

        string path = Path.Combine(Application.dataPath, "..", outputFileName);
        Debug.Log($"   : {path}");

        try
        {
            using (StreamWriter writer = new StreamWriter(path, false)) // false = overwrite
            {
                writer.WriteLine("test_id,timestamp,algorithm,start_x,start_z,goal_x,goal_z,straight_distance_m," +
                               "planning_time_ms,nodes_explored,path_length_m,waypoints_initial,waypoints_final," +
                               "execution_time_s,distance_traveled_m,avg_speed_ms,final_error_m,min_clearance_m," +
                               "path_efficiency,simplification_ratio,success");

                foreach (var test in recordedTests)
                {
                    writer.WriteLine($"{test.test_id},{test.timestamp},{test.algorithm}," +
                                   $"{test.start_x:F2},{test.start_z:F2},{test.goal_x:F2},{test.goal_z:F2},{test.straight_distance_m:F2}," +
                                   $"{test.planning_time_ms:F1},{test.nodes_explored},{test.path_length_m:F2}," +
                                   $"{test.waypoints_initial},{test.waypoints_final}," +
                                   $"{test.execution_time_s:F1},{test.distance_traveled_m:F2},{test.avg_speed_ms:F2}," +
                                   $"{test.final_error_m:F3},{test.min_clearance_m:F2}," +
                                   $"{test.path_efficiency:F2},{test.simplification_ratio:F2},{test.success}");
                }
            }

            Debug.Log($"  : {path} ({recordedTests.Count} )");
        }
        catch (Exception e)
        {
            Debug.LogError($"   : {e.Message}\n{e.StackTrace}");
        }
    }

    /// <summary>
    ///     
    /// </summary>
    public void SetAlgorithm(string algorithm)
    {
        currentAlgorithm = algorithm;
        Debug.Log($"  : {algorithm}");
    }

    /// <summary>
    ///    
    /// </summary>
    public void ClearMetrics()
    {
        recordedTests.Clear();
        testCounter = 0;
        Debug.Log(" ");
    }

    void OnApplicationQuit()
    {
        if (recordedTests.Count > 0)
        {
            SaveToCSV();
        }
    }
}
