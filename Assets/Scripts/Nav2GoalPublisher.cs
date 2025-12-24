using UnityEngine;
using System.Threading.Tasks;
using Newtonsoft.Json.Linq;
using System;

/// <summary>
///  navigation goals  Nav2
///      
/// </summary>
public class Nav2GoalPublisher : MonoBehaviour
{
    [Header("ROS Connection")]
    [SerializeField] private ROSBridgeWebSocket rosBridge;
    [SerializeField] private string goalTopic = "/goal_pose";

    [Header("Goal Settings")]
    [Tooltip("  (Unity coordinates)")]
    [SerializeField] private Vector3 goalPosition = new Vector3(5, 0, 0);
    [SerializeField] private float goalOrientation = 0f; // Degrees

    [Header("Control")]
    [SerializeField] private KeyCode publishGoalKey = KeyCode.G;
    [SerializeField] private bool visualizeGoal = true;

    [Header("Test Goals")]
    [SerializeField]
    private Vector3[] testGoals = new Vector3[]
    {
        new Vector3(5, 0, 0),
        new Vector3(5, 0, 5),
        new Vector3(0, 0, 5),
        new Vector3(-5, 0, 0)
    };
    [SerializeField] private int currentTestGoalIndex = 0;
    [SerializeField] private KeyCode nextTestGoalKey = KeyCode.N;

    private bool isReady = false;

    async void Start()
    {
        if (rosBridge == null)
        {
            rosBridge = FindObjectOfType<ROSBridgeWebSocket>();
            if (rosBridge == null)
            {
                Debug.LogError(" Nav2GoalPublisher: ROSBridge  !");
                return;
            }
        }

        while (!rosBridge.IsConnected())
        {
            await Task.Delay(100);
        }

        await rosBridge.Advertise(goalTopic, "geometry_msgs/PoseStamped");
        await Task.Delay(500);

        isReady = true;
        Debug.Log($" Nav2GoalPublisher !  '{publishGoalKey}'   ");
    }

    void Update()
    {
        if (!isReady) return;

        if (Input.GetKeyDown(publishGoalKey))
        {
            PublishGoal(goalPosition, goalOrientation);
        }

        if (Input.GetKeyDown(nextTestGoalKey))
        {
            currentTestGoalIndex = (currentTestGoalIndex + 1) % testGoals.Length;
            goalPosition = testGoals[currentTestGoalIndex];
            Debug.Log($"   : {goalPosition}");
        }
    }

    /// <summary>
    ///  goal pose  Nav2
    /// </summary>
    public void PublishGoal(Vector3 unityPosition, float orientationDegrees = 0f)
    {
        if (!isReady)
        {
            Debug.LogWarning("Nav2GoalPublisher   !");
            return;
        }

        var rosPosition = new
        {
            x = (double)unityPosition.z,      // Unity Z -> ROS X
            y = (double)-unityPosition.x,     // Unity -X -> ROS Y
            z = 0.0                            // 2D navigation
        };

        float yawRad = orientationDegrees * Mathf.Deg2Rad;
        var rosOrientation = new
        {
            x = 0.0,
            y = 0.0,
            z = Math.Sin(yawRad / 2.0),
            w = Math.Cos(yawRad / 2.0)
        };

        var stamp = ROSMessages.Header.Stamp.Now();

        var message = new
        {
            header = new
            {
                stamp = new { sec = stamp.sec, nanosec = stamp.nanosec },
                frame_id = "map"
            },
            pose = new
            {
                position = rosPosition,
                orientation = rosOrientation
            }
        };

        rosBridge.Publish(goalTopic, "geometry_msgs/PoseStamped", JObject.FromObject(message));

        Debug.Log($"  : Unity{unityPosition} -> ROS({rosPosition.x:F2}, {rosPosition.y:F2})");
    }

    /// <summary>
    ///    
    /// </summary>
    public void SetGoal(Vector3 position, float orientation = 0f)
    {
        goalPosition = position;
        goalOrientation = orientation;
        PublishGoal(position, orientation);
    }

    /// <summary>
    ///    GameObject 
    /// </summary>
    public void SetGoalFromGameObject(GameObject target)
    {
        if (target != null)
        {
            goalPosition = target.transform.position;
            goalOrientation = target.transform.eulerAngles.y;
            PublishGoal(goalPosition, goalOrientation);
        }
    }


    //     //   

    //     //  

    //     //    

    //         //    




}
