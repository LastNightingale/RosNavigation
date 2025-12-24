using UnityEngine;
using ROSMessages;
using Newtonsoft.Json.Linq;

/// <summary>
///    ROSBridge  SLAM
///       ROS2
/// </summary>
public class HelloRos : MonoBehaviour
{
    [Header("")]
    [SerializeField] private ROSBridgeWebSocket rosBridge;

    [Header(" ")]
    [SerializeField] private string chatterTopic = "/chatter";
    [SerializeField] private string odomTopic = "/odom";
    [SerializeField] private string cmdVelTopic = "/cmd_vel";

    [Header("  ")]
    [SerializeField] private Transform robotTransform;  //    Unity
    [SerializeField] private float publishRate = 10f;   // 

    private float lastPublishTime = 0f;
    private int messageCounter = 0;
    private bool topicsReady = false;  //    

    async void Start()
    {
        if (rosBridge == null)
        {
            rosBridge = FindObjectOfType<ROSBridgeWebSocket>();
            if (rosBridge == null)
            {
                Debug.LogError("ROSBridgeWebSocket  !    .");
                return;
            }
        }

        if (robotTransform == null)
        {
            robotTransform = transform;
        }

        while (!rosBridge.IsConnected())
        {
            await System.Threading.Tasks.Task.Delay(100);
        }

        Debug.Log("ROSBridge !  ...");

        await rosBridge.Advertise(chatterTopic, "std_msgs/String");
        await rosBridge.Advertise(odomTopic, "nav_msgs/Odometry");

        Debug.Log("  ...");
        await System.Threading.Tasks.Task.Delay(500);

        await rosBridge.Subscribe(cmdVelTopic, "geometry_msgs/Twist");

        rosBridge.OnMessageReceived += OnROSMessageReceived;

        topicsReady = true;  //    
        Debug.Log("   !");
    }

    void Update()
    {
        if (!rosBridge.IsConnected() || !topicsReady)
            return;

        if (Time.time - lastPublishTime >= 1f / publishRate)
        {
            PublishOdometry();
            lastPublishTime = Time.time;
        }

        if (Input.GetKeyDown(KeyCode.Space))
        {
            PublishTestMessage();
        }
    }

    /// <summary>
    ///   
    ///  SLAM   !
    /// </summary>
    async void PublishOdometry()
    {
        if (robotTransform == null) return;

        try
        {
            var odom = new Odometry("odom", "base_link");

            odom.pose.pose = new ROSMessages.Pose(robotTransform.position, robotTransform.rotation);

            Rigidbody rb = robotTransform.GetComponent<Rigidbody>();
            if (rb != null)
            {
                odom.twist.twist.linear.x = rb.linearVelocity.z;  // Forward  ROS
                odom.twist.twist.linear.y = -rb.linearVelocity.x; // Left  ROS
                odom.twist.twist.linear.z = rb.linearVelocity.y;  // Up  ROS

                odom.twist.twist.angular.z = rb.angularVelocity.y; // Yaw
            }

            await rosBridge.Publish(odomTopic, "nav_msgs/Odometry", odom);
        }
        catch (System.Exception e)
        {
            Debug.LogError($"  odom: {e.Message}");
        }
    }

    /// <summary>
    ///   ( )
    /// </summary>
    async void PublishTestMessage()
    {
        messageCounter++;
        var msg = new StringMsg($"Hello from Unity! Message #{messageCounter} at {Time.time:F2}s");

        await rosBridge.Publish(chatterTopic, "std_msgs/String", msg);
        Debug.Log($" : {msg.data}");
    }

    /// <summary>
    ///    ROS
    /// </summary>
    void OnROSMessageReceived(string topic, JObject message)
    {
        if (topic == cmdVelTopic)
        {
            HandleCmdVel(message);
        }
        else
        {
        }
    }

    /// <summary>
    ///    (cmd_vel)
    /// </summary>
    void HandleCmdVel(JObject message)
    {
        try
        {
            double linearX = message["linear"]?["x"]?.Value<double>() ?? 0;
            double angularZ = message["angular"]?["z"]?.Value<double>() ?? 0;

            Debug.Log($"  : linear={linearX:F2}, angular={angularZ:F2}");

        }
        catch (System.Exception e)
        {
            Debug.LogError($"  cmd_vel: {e.Message}");
        }
    }

    void OnDestroy()
    {
        if (rosBridge != null)
        {
            rosBridge.OnMessageReceived -= OnROSMessageReceived;
        }
    }




}
