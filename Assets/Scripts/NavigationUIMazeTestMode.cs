using UnityEngine;

/// <summary>
///      NavigationUI
///       
/// </summary>
public class NavigationUIMazeTestMode : MonoBehaviour
{
    [Header("Test Mode Settings")]
    [SerializeField] private bool enableTestMode = true;
    [SerializeField] private NavigationUI navigationUI;
    [SerializeField] private NavigationMetricsRecorder metricsRecorder;
    [SerializeField] private Transform robotTransform;

    [Header("Maze Type")]
    [SerializeField] private MazeType mazeType = MazeType.SimpleMaze;

    public enum MazeType
    {
        SCurve,        // S- 
        SimpleMaze,    //   (2-3 )
        ComplexMaze,   //   ( )
        ZigZag,        // 
        Spiral         // 
    }

    [Header("Simulation Speed")]
    [SerializeField] private float simulationSpeed = 1.0f;

    [Header("Motion Error Simulation")]
    [SerializeField] private bool addMotionError = true;
    [SerializeField] private float positionErrorSigma = 0.03f;
    [SerializeField] private float rotationErrorSigma = 2.0f;

    [Header("Hotkeys")]
    public bool useHotkeys = true;

    private Vector3 simulatedRobotPos;
    private Vector3 simulatedGoalPos;
    private float simulatedYaw = 0f;
    private float simulatedLinearVel = 0f;
    private float simulatedAngularVel = 0f;

    private Vector3[] currentMazePath;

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
                Debug.LogWarning(" MazeTestMode: NavigationMetricsRecorder  !");
            else
                Debug.Log(" MazeTestMode: NavigationMetricsRecorder ");
        }

        if (robotTransform == null)
        {
            GameObject robot = GameObject.FindGameObjectWithTag("Robot");
            if (robot == null) robot = GameObject.Find("Robot");
            if (robot == null)
            {
                robot = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                robot.name = "MazeTestRobot";
                robot.transform.localScale = new Vector3(0.5f, 0.3f, 0.5f);
                robot.GetComponent<Renderer>().material.color = Color.cyan;
            }
            robotTransform = robot.transform;
        }

        GenerateMazePath();

        if (!enableTestMode)
        {
            this.enabled = false;
            return;
        }

        Debug.Log($" Maze Test Mode: {mazeType}");
        Debug.Log("  SPACE - / ");
        Debug.Log("  R -   ");
    }

    void Update()
    {
        if (!enableTestMode || !useHotkeys) return;

        if (Input.GetKeyDown(KeyCode.Space))
        {
            ToggleAutoSimulation();
        }

        if (Input.GetKeyDown(KeyCode.R))
        {
            CycleMazeType();
        }

        if (isSimulating)
        {
            UpdateAutoSimulation();
        }
    }

    void CycleMazeType()
    {
        int nextType = ((int)mazeType + 1) % System.Enum.GetValues(typeof(MazeType)).Length;
        mazeType = (MazeType)nextType;

        Debug.Log($" Maze Type: {mazeType}");

        GenerateMazePath();

        if (isSimulating)
        {
            isSimulating = false;
            ToggleAutoSimulation();
        }
    }

    void GenerateMazePath()
    {
        currentMazePath = mazeType switch
        {
            MazeType.SCurve => GenerateSCurve(),
            MazeType.SimpleMaze => GenerateSimpleMaze(),
            MazeType.ComplexMaze => GenerateComplexMaze(),
            MazeType.ZigZag => GenerateZigZag(),
            MazeType.Spiral => GenerateSpiral(),
            _ => GenerateSimpleMaze()
        };

        if (currentMazePath.Length > 0)
        {
            simulatedRobotPos = currentMazePath[0];
            simulatedGoalPos = currentMazePath[currentMazePath.Length - 1];

            if (robotTransform != null)
            {
                robotTransform.position = new Vector3(simulatedRobotPos.x, 0.3f, simulatedRobotPos.z);
            }
        }
    }


    Vector3[] GenerateSCurve()
    {
        return new Vector3[]
        {
            new Vector3(-2.0f, 0.1f, -2.0f),   // Start
            new Vector3(-1.5f, 0.1f, -1.5f),
            new Vector3(-1.0f, 0.1f, -0.8f),
            new Vector3(-0.3f, 0.1f, -0.3f),
            new Vector3(0.0f, 0.1f, 0.0f),     // 
            new Vector3(0.3f, 0.1f, 0.3f),
            new Vector3(1.0f, 0.1f, 0.8f),
            new Vector3(1.5f, 0.1f, 1.5f),
            new Vector3(2.0f, 0.1f, 2.0f)      // Goal
        };
    }

    Vector3[] GenerateSimpleMaze()
    {
        return new Vector3[]
        {
            new Vector3(-2.0f, 0.1f, -2.0f),   // Start
            new Vector3(-2.0f, 0.1f, -1.0f),   // 
            new Vector3(-2.0f, 0.1f, 0.0f),
            new Vector3(-1.0f, 0.1f, 0.0f),    //  
            new Vector3(0.0f, 0.1f, 0.0f),     // 
            new Vector3(0.0f, 0.1f, 1.0f),     //  
            new Vector3(0.0f, 0.1f, 2.0f),
            new Vector3(1.0f, 0.1f, 2.0f),     //  
            new Vector3(2.0f, 0.1f, 2.0f)      // Goal
        };
    }

    Vector3[] GenerateComplexMaze()
    {
        return new Vector3[]
        {
            new Vector3(-2.0f, 0.1f, -2.0f),   // Start
            new Vector3(-2.0f, 0.1f, -1.5f),
            new Vector3(-1.5f, 0.1f, -1.5f),   //  1
            new Vector3(-1.5f, 0.1f, -0.5f),
            new Vector3(-0.5f, 0.1f, -0.5f),   //  2
            new Vector3(-0.5f, 0.1f, 0.0f),
            new Vector3(0.0f, 0.1f, 0.0f),     // 
            new Vector3(0.0f, 0.1f, 0.5f),
            new Vector3(0.5f, 0.1f, 0.5f),     //  3
            new Vector3(0.5f, 0.1f, 1.5f),
            new Vector3(1.5f, 0.1f, 1.5f),     //  4
            new Vector3(1.5f, 0.1f, 2.0f),
            new Vector3(2.0f, 0.1f, 2.0f)      // Goal
        };
    }

    Vector3[] GenerateZigZag()
    {
        return new Vector3[]
        {
            new Vector3(-2.0f, 0.1f, -2.0f),   // Start
            new Vector3(-1.5f, 0.1f, -1.5f),
            new Vector3(-1.8f, 0.1f, -1.0f),   //  
            new Vector3(-1.2f, 0.1f, -0.5f),   //  
            new Vector3(-1.5f, 0.1f, 0.0f),    //  
            new Vector3(-0.5f, 0.1f, 0.5f),    //  
            new Vector3(0.0f, 0.1f, 1.0f),
            new Vector3(0.5f, 0.1f, 1.3f),
            new Vector3(1.0f, 0.1f, 1.5f),
            new Vector3(1.5f, 0.1f, 1.7f),
            new Vector3(2.0f, 0.1f, 2.0f)      // Goal
        };
    }

    Vector3[] GenerateSpiral()
    {
        return new Vector3[]
        {
            new Vector3(-2.0f, 0.1f, -2.0f),   // Start
            new Vector3(-2.0f, 0.1f, 2.0f),    // 
            new Vector3(2.0f, 0.1f, 2.0f),     // 
            new Vector3(2.0f, 0.1f, -1.5f),    // 
            new Vector3(-1.5f, 0.1f, -1.5f),   // 
            new Vector3(-1.5f, 0.1f, 1.5f),    //  ( )
            new Vector3(1.5f, 0.1f, 1.5f),     // 
            new Vector3(1.5f, 0.1f, -1.0f),    // 
            new Vector3(-1.0f, 0.1f, -1.0f),   // 
            new Vector3(-1.0f, 0.1f, 1.0f),    // 
            new Vector3(1.0f, 0.1f, 1.0f),     // 
            new Vector3(1.0f, 0.1f, 0.0f),     //  
            new Vector3(0.0f, 0.1f, 0.0f)      // Goal  
        };
    }


    void ToggleAutoSimulation()
    {
        isSimulating = !isSimulating;

        if (isSimulating)
        {
            Debug.Log($" Maze  : {mazeType}");
            simulationTime = 0f;
            currentWaypoint = 0;
            simulatedRobotPos = currentMazePath[0];
            simulatedGoalPos = currentMazePath[currentMazePath.Length - 1];

            accumulatedPositionError = Vector3.zero;
            accumulatedRotationError = 0f;

            var type = typeof(NavigationUI);
            SetPrivateField(type, "navigationStartTime", Time.time);
            SetPrivateField(type, "elapsedTime", 0f);

            InjectFakeData(hasGoal: true, hasPath: true);

            if (metricsRecorder != null)
            {
                Debug.Log($"   : {simulatedRobotPos}  {simulatedGoalPos}");
                metricsRecorder.StartTest(simulatedRobotPos, simulatedGoalPos);
            }
        }
        else
        {
            Debug.Log(" Maze  ");
        }
    }

    void UpdateAutoSimulation()
    {
        simulationTime += Time.deltaTime * simulationSpeed;

        if (currentWaypoint < currentMazePath.Length - 1)
        {
            Vector3 start = currentMazePath[currentWaypoint];
            Vector3 end = currentMazePath[currentWaypoint + 1];
            float distance = Vector3.Distance(start, end);
            float speed = 0.5f;
            float duration = distance / speed;

            float t = (simulationTime % duration) / duration;

            simulatedRobotPos = Vector3.Lerp(start, end, t);
            simulatedRobotPos.y = 0f;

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

                    float maxError = positionErrorSigma * 3f;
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

                if (currentWaypoint >= currentMazePath.Length - 2)
                {
                    simulatedLinearVel = 0.15f;
                }
            }
        }
        else
        {
            simulatedRobotPos = currentMazePath[currentMazePath.Length - 1];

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

            Debug.Log($" Maze  ! ({mazeType})");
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
                navigationUI.goalMarker.position = new Vector3(simulatedGoalPos.x, 0.3f, simulatedGoalPos.z);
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
            var pathList = new System.Collections.Generic.List<Vector3>(currentMazePath);
            SetPrivateField(type, "currentPath", pathList);
            SetPrivateField(type, "totalWaypoints", currentMazePath.Length);
            SetPrivateField(type, "currentWaypoint", currentWaypoint);

            float pathLength = 0f;
            for (int i = 0; i < currentMazePath.Length - 1; i++)
            {
                pathLength += Vector3.Distance(currentMazePath[i], currentMazePath[i + 1]);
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
    }


    void OnDrawGizmos()
    {
        if (!enableTestMode || navigationUI == null || currentMazePath == null) return;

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
            Gizmos.color = Color.cyan;
            Gizmos.DrawWireSphere(robotTransform.position, 0.2f);
        }
    }


    float SampleGaussian(float mean, float stdDev)
    {
        float u1 = 1.0f - (float)random.NextDouble();
        float u2 = 1.0f - (float)random.NextDouble();
        float randStdNormal = Mathf.Sqrt(-2.0f * Mathf.Log(u1)) * Mathf.Sin(2.0f * Mathf.PI * u2);
        return mean + stdDev * randStdNormal;
    }
}
