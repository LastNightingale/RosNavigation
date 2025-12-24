using UnityEngine;

/// <summary>
///    NavigationUI -  ROS   ROSBridge
///     UI    
/// </summary>
public class NavigationUITestMode : MonoBehaviour
{
    [Header("Test Mode Settings")]
    [SerializeField] private bool enableTestMode = true;
    [SerializeField] private NavigationUI navigationUI;
    [SerializeField] private NavigationMetricsRecorder metricsRecorder;
    [SerializeField] private Transform robotTransform; //    

    [Header("Simulation Speed")]
    [SerializeField] private float simulationSpeed = 1.0f;

    [Header("Path Type")]
    [SerializeField] private PathType pathType = PathType.Maze;
    [Tooltip(" R   ")]
    public bool allowPathRegeneration = true;

    public enum PathType
    {
        Straight,      //  
        SCurve,        // S- 
        SimpleMaze,    //   (2-3 )
        Maze,          //  ( )
        Complex        //    
    }

    [Header("Motion Error Simulation")]
    [SerializeField] private bool addMotionError = true;
    [Tooltip("    ( )")]
    [SerializeField] private float positionErrorSigma = 0.03f; // 3 
    [Tooltip("   ")]
    [SerializeField] private float rotationErrorSigma = 2.0f;  // 2

    [Header("Test Scenarios")]
    [Tooltip(" 1-4   ")]
    public bool useHotkeys = true;

    private Vector3 simulatedRobotPos = new Vector3(-2f, 0f, -2f);
    private Vector3 simulatedGoalPos = new Vector3(2f, 0f, 2f);
    private float simulatedYaw = 45f;
    private float simulatedLinearVel = 0f;
    private float simulatedAngularVel = 0f;

    private Vector3[] testPath = new Vector3[]
    {
        new Vector3(-2.0f, 0.1f, -2.0f),   // Start
        new Vector3(-1.5f, 0.1f, -1.5f),
        new Vector3(-1.0f, 0.1f, -1.0f),
        new Vector3(-0.5f, 0.1f, -0.5f),
        new Vector3(0.0f, 0.1f, 0.0f),     // 
        new Vector3(0.5f, 0.1f, 0.5f),
        new Vector3(1.0f, 0.1f, 1.0f),
        new Vector3(1.5f, 0.1f, 1.5f),
        new Vector3(2.0f, 0.1f, 2.0f)      // Goal
    };

    private bool isSimulating = false;
    private int currentWaypoint = 0;
    private float simulationTime = 0f;

    private Vector3 accumulatedPositionError = Vector3.zero;
    private float accumulatedRotationError = 0f;
    private System.Random random;

    void Start()
    {
        random = new System.Random();

        if (navigationUI == null)
        {
            navigationUI = GetComponent<NavigationUI>();
        }

        if (metricsRecorder == null)
        {
            metricsRecorder = GetComponent<NavigationMetricsRecorder>();
            if (metricsRecorder == null)
                Debug.LogWarning(" TestMode: NavigationMetricsRecorder  !");
            else
                Debug.Log(" TestMode: NavigationMetricsRecorder ");
        }

        if (robotTransform == null)
        {
            GameObject robot = GameObject.FindGameObjectWithTag("Robot");
            if (robot == null)
            {
                robot = GameObject.Find("Robot");
            }
            if (robot == null)
            {
                Debug.LogWarning("   ,  ...");
                robot = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                robot.name = "TestRobot";
                robot.transform.localScale = new Vector3(0.5f, 0.3f, 0.5f);

                var renderer = robot.GetComponent<Renderer>();
                renderer.material.color = Color.blue;
            }
            robotTransform = robot.transform;
        }

        if (robotTransform != null)
        {
            robotTransform.position = new Vector3(-2f, 0.3f, -2f);
        }

        if (!enableTestMode)
        {
            this.enabled = false;
            return;
        }

        Debug.Log(" NavigationUI Test Mode: ");
        Debug.Log($"  : {robotTransform.name}");
        Debug.Log("  :");
        Debug.Log("  1 - : Idle");
        Debug.Log("  2 - : Planning");
        Debug.Log("  3 - : Navigating");
        Debug.Log("  4 - : Goal Reached");
        Debug.Log("  SPACE - / -");
    }

    void Update()
    {
        if (!enableTestMode || !useHotkeys) return;

        if (Input.GetKeyDown(KeyCode.Alpha1))
        {
            SimulateScenario_Idle();
        }
        else if (Input.GetKeyDown(KeyCode.Alpha2))
        {
            SimulateScenario_Planning();
        }
        else if (Input.GetKeyDown(KeyCode.Alpha3))
        {
            SimulateScenario_Navigating();
        }
        else if (Input.GetKeyDown(KeyCode.Alpha4))
        {
            SimulateScenario_GoalReached();
        }
        else if (Input.GetKeyDown(KeyCode.Space))
        {
            ToggleAutoSimulation();
        }

        if (isSimulating)
        {
            UpdateAutoSimulation();
        }
    }


    public void SimulateScenario_Idle()
    {
        Debug.Log("=== TEST: Idle Scenario ===");
        isSimulating = false;

        simulatedRobotPos = new Vector3(-2f, 0f, -2f);
        simulatedYaw = 45f;
        simulatedLinearVel = 0f;
        simulatedAngularVel = 0f;

        InjectFakeData(hasGoal: false, hasPath: false);
    }

    public void SimulateScenario_Planning()
    {
        Debug.Log("=== TEST: Planning Scenario ===");
        isSimulating = false;

        simulatedRobotPos = new Vector3(-2f, 0f, -2f);
        simulatedYaw = 45f;
        simulatedLinearVel = 0f;
        simulatedAngularVel = 0f;

        simulatedGoalPos = new Vector3(2f, 0f, 2f);
        InjectFakeData(hasGoal: true, hasPath: true);
    }

    public void SimulateScenario_Navigating()
    {
        Debug.Log("=== TEST: Navigating Scenario ===");
        isSimulating = false;

        simulatedRobotPos = new Vector3(0.23f, 0f, 0.15f);
        simulatedYaw = 45f;
        simulatedLinearVel = 0.5f;
        simulatedAngularVel = 0.1f;

        simulatedGoalPos = new Vector3(2f, 0f, 2f);
        currentWaypoint = 4; //  
        InjectFakeData(hasGoal: true, hasPath: true);
    }

    public void SimulateScenario_GoalReached()
    {
        Debug.Log("=== TEST: Goal Reached Scenario ===");
        isSimulating = false;

        simulatedRobotPos = new Vector3(2.0f, 0f, 2.0f);
        simulatedYaw = 45f;
        simulatedLinearVel = 0f;
        simulatedAngularVel = 0f;

        simulatedGoalPos = new Vector3(2f, 0f, 2f);
        currentWaypoint = testPath.Length - 1;
        InjectFakeData(hasGoal: true, hasPath: true);
    }


    void ToggleAutoSimulation()
    {
        isSimulating = !isSimulating;

        if (isSimulating)
        {
            Debug.Log(" -  ");
            simulationTime = 0f;
            currentWaypoint = 0;
            simulatedRobotPos = testPath[0];
            simulatedGoalPos = testPath[testPath.Length - 1];

            accumulatedPositionError = Vector3.zero;
            accumulatedRotationError = 0f;

            var type = typeof(NavigationUI);
            SetPrivateField(type, "navigationStartTime", Time.time);
            SetPrivateField(type, "elapsedTime", 0f);

            InjectFakeData(hasGoal: true, hasPath: true);

            Debug.Log($" TestMode: metricsRecorder = {(metricsRecorder != null ? "OK" : "NULL")}");
            if (metricsRecorder != null)
            {
                Debug.Log($"  StartTest({simulatedRobotPos}, {simulatedGoalPos})");
                metricsRecorder.StartTest(simulatedRobotPos, simulatedGoalPos);
            }
            else
            {
                Debug.LogError(" TestMode: metricsRecorder is NULL,    !");
            }
        }
        else
        {
            Debug.Log(" - ");
        }
    }

    void UpdateAutoSimulation()
    {
        simulationTime += Time.deltaTime * simulationSpeed;

        if (currentWaypoint < testPath.Length - 1)
        {
            Vector3 start = testPath[currentWaypoint];
            Vector3 end = testPath[currentWaypoint + 1];
            float distance = Vector3.Distance(start, end);
            float speed = 0.5f; // /
            float duration = distance / speed;

            float t = (simulationTime % duration) / duration;

            simulatedRobotPos = Vector3.Lerp(start, end, t);
            simulatedRobotPos.y = 0f; //    

            if (robotTransform != null)
            {
                Vector3 visualPos = new Vector3(simulatedRobotPos.x, 0.3f, simulatedRobotPos.z);

                if (addMotionError)
                {
                    accumulatedPositionError += new Vector3(
                        SampleGaussian(0f, positionErrorSigma * 0.1f),
                        0f,
                        SampleGaussian(0f, positionErrorSigma * 0.1f)
                    );

                    float maxError = positionErrorSigma * 3f; // 3 sigma
                    accumulatedPositionError = Vector3.ClampMagnitude(accumulatedPositionError, maxError);

                    accumulatedRotationError += SampleGaussian(0f, rotationErrorSigma * 0.1f);
                    accumulatedRotationError = Mathf.Clamp(accumulatedRotationError, -rotationErrorSigma * 3f, rotationErrorSigma * 3f);

                    visualPos += accumulatedPositionError;
                }

                robotTransform.position = visualPos;

                Vector3 direction = (end - start).normalized;
                if (direction.magnitude > 0.01f)
                {
                    Quaternion targetRotation = Quaternion.LookRotation(new Vector3(direction.x, 0, direction.z));

                    if (addMotionError)
                    {
                        targetRotation *= Quaternion.Euler(0, accumulatedRotationError, 0);
                    }

                    robotTransform.rotation = Quaternion.Slerp(robotTransform.rotation, targetRotation, Time.deltaTime * 5f);
                }
            }

            Vector3 dir = (end - start).normalized;
            simulatedLinearVel = speed;
            simulatedAngularVel = 0.1f;

            if (dir.magnitude > 0.01f)
            {
                simulatedYaw = Mathf.Atan2(dir.x, dir.z) * Mathf.Rad2Deg;
            }

            if (t > 0.95f)
            {
                currentWaypoint++;
                simulationTime = 0f;

                if (currentWaypoint >= testPath.Length - 2)
                {
                    simulatedLinearVel = 0.15f;
                }
            }
        }
        else
        {
            simulatedRobotPos = testPath[testPath.Length - 1];

            if (robotTransform != null)
            {
                robotTransform.position = new Vector3(simulatedRobotPos.x, 0.3f, simulatedRobotPos.z);
            }

            simulatedLinearVel = 0f;
            simulatedAngularVel = 0f;
            isSimulating = false;

            if (metricsRecorder != null)
            {
                metricsRecorder.StopTest(NavigationState.GoalReached);
            }

            Debug.Log(" - !");
        }

        InjectFakeData(hasGoal: true, hasPath: true);
    }


    void InjectFakeData(bool hasGoal, bool hasPath)
    {
        if (navigationUI == null) return;

        var type = typeof(NavigationUI);

        SetPrivateField(type, "robotPosition", simulatedRobotPos);
        SetPrivateField(type, "robotYaw", simulatedYaw);

        SetPrivateField(type, "linearVelocity", simulatedLinearVel);
        SetPrivateField(type, "angularVelocity", simulatedAngularVel);

        if (hasGoal)
        {
            SetPrivateField(type, "goalPosition", simulatedGoalPos);
            SetPrivateField(type, "hasGoal", true);

            if (navigationUI.goalMarker != null)
            {
                navigationUI.goalMarker.position = new Vector3(
                    simulatedGoalPos.x,
                    0.3f,
                    simulatedGoalPos.z
                );
                navigationUI.goalMarker.gameObject.SetActive(true);
            }

            float distance = Vector3.Distance(
                new Vector3(simulatedRobotPos.x, 0f, simulatedRobotPos.z),
                simulatedGoalPos
            );
            SetPrivateField(type, "distanceToGoal", distance);
        }
        else
        {
            SetPrivateField(type, "hasGoal", false);
            if (navigationUI.goalMarker != null)
            {
                navigationUI.goalMarker.gameObject.SetActive(false);
            }
        }

        if (hasPath)
        {
            var pathList = new System.Collections.Generic.List<Vector3>(testPath);
            SetPrivateField(type, "currentPath", pathList);
            SetPrivateField(type, "totalWaypoints", testPath.Length);
            SetPrivateField(type, "currentWaypoint", currentWaypoint);

            float pathLength = 0f;
            for (int i = 0; i < testPath.Length - 1; i++)
            {
                pathLength += Vector3.Distance(testPath[i], testPath[i + 1]);
            }
            SetPrivateField(type, "totalPathLength", pathLength);

        }

        SetPrivateField(type, "elapsedTime", simulationTime);

        SetPrivateField(type, "updateUIFlag", true);
    }

    void SetPrivateField(System.Type type, string fieldName, object value)
    {
        var field = type.GetField(fieldName,
            System.Reflection.BindingFlags.NonPublic |
            System.Reflection.BindingFlags.Instance);

        if (field != null)
        {
            field.SetValue(navigationUI, value);
        }
        else
        {
            Debug.LogWarning($"Field '{fieldName}' not found in NavigationUI");
        }
    }










    void OnDrawGizmos()
    {
        if (!enableTestMode || navigationUI == null) return;

        var type = typeof(NavigationUI);
        var pathField = type.GetField("currentPath",
            System.Reflection.BindingFlags.NonPublic |
            System.Reflection.BindingFlags.Instance);

        if (pathField != null)
        {
            var currentPath = pathField.GetValue(navigationUI) as System.Collections.Generic.List<Vector3>;

            if (currentPath != null && currentPath.Count > 0)
            {
                Gizmos.color = Color.yellow;
                for (int i = 0; i < currentPath.Count; i++)
                {
                    Gizmos.DrawWireSphere(currentPath[i], 0.1f);
                }

                Gizmos.color = Color.yellow;
                Gizmos.DrawWireSphere(currentPath[0], 0.2f);

                Gizmos.color = new Color(0.55f, 0f, 1f);
                Gizmos.DrawWireSphere(currentPath[currentPath.Count - 1], 0.25f);
            }
        }

        if (robotTransform != null)
        {
            Gizmos.color = Color.red;
            Gizmos.DrawWireSphere(robotTransform.position, 0.2f);
        }
    }


    /// <summary>
    ///       (Box-Muller transform)
    /// </summary>
    float SampleGaussian(float mean, float stdDev)
    {
        float u1 = 1.0f - (float)random.NextDouble(); // (0,1]
        float u2 = 1.0f - (float)random.NextDouble();
        float randStdNormal = Mathf.Sqrt(-2.0f * Mathf.Log(u1)) * Mathf.Sin(2.0f * Mathf.PI * u2);
        return mean + stdDev * randStdNormal;
    }
}
