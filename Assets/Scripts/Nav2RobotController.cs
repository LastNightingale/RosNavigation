using UnityEngine;
using Newtonsoft.Json.Linq;
using System.Threading.Tasks;

/// <summary>
///    Nav2 -   /cmd_vel   
///      velocity
/// </summary>
[RequireComponent(typeof(Rigidbody))]
public class Nav2RobotController : MonoBehaviour
{
    [Header("ROS Connection")]
    [SerializeField] private ROSBridgeWebSocket rosBridge;
    [SerializeField] private string cmdVelTopic = "/cmd_vel";

    [Header("Robot Settings")]
    [SerializeField] private float maxLinearSpeed = 2.0f;  // /
    [SerializeField] private float maxAngularSpeed = 3.0f; // / (!)
    [SerializeField] private float velocityMultiplier = 1.0f; //   10.0  1.0!
    [SerializeField] private bool enableMovement = true;

    [Header("Status")]
    [SerializeField] private float currentLinearVel = 0f;
    [SerializeField] private float currentAngularVel = 0f;
    [SerializeField] private bool isSubscribed = false;

    private Rigidbody rb;
    private Vector3 targetVelocity;
    private float targetAngularVelocity;

    private volatile float pendingLinearX = 0f;
    private volatile float pendingAngularZ = 0f;
    private volatile bool hasPendingCommand = false;

    async void Start()
    {
        rb = GetComponent<Rigidbody>();

        rb.useGravity = false;  //  gravity    drift!
        rb.constraints = RigidbodyConstraints.FreezeRotationX |
                         RigidbodyConstraints.FreezeRotationZ |
                         RigidbodyConstraints.FreezePositionY;  //  Y ()

        rb.linearDamping = 0.5f;  //    
        rb.angularDamping = 0.5f;

        if (rosBridge == null)
        {
            rosBridge = FindObjectOfType<ROSBridgeWebSocket>();
            if (rosBridge == null)
            {
                Debug.LogError(" Nav2RobotController: ROSBridge  !");
                return;
            }
        }

        while (!rosBridge.IsConnected())
        {
            await Task.Delay(100);
        }

        Debug.Log($" Nav2RobotController:   {cmdVelTopic}...");

        await rosBridge.Subscribe(cmdVelTopic, "geometry_msgs/Twist");

        rosBridge.OnMessageReceived += OnROSMessageReceived;

        await Task.Delay(500);
        isSubscribed = true;

        Debug.Log($" Nav2RobotController:   {cmdVelTopic}.    !");
    }

    void OnROSMessageReceived(string topic, JObject message)
    {
        if (topic == cmdVelTopic)
        {
            HandleCmdVel(message);
        }
    }

    void HandleCmdVel(JObject message)
    {
        if (!enableMovement)
        {
            Debug.LogWarning(" enableMovement = false,  !");
            return;
        }

        try
        {
            float linearX = message["linear"]?["x"]?.Value<float>() ?? 0f;
            float angularZ = message["angular"]?["z"]?.Value<float>() ?? 0f;

            Debug.Log($" /cmd_vel: linear={linearX:F3}, angular={angularZ:F3}");

            linearX = Mathf.Clamp(linearX, -maxLinearSpeed, maxLinearSpeed);
            angularZ = Mathf.Clamp(angularZ, -maxAngularSpeed, maxAngularSpeed);

            pendingLinearX = linearX;
            pendingAngularZ = angularZ;
            hasPendingCommand = true;
        }
        catch (System.Exception e)
        {
            Debug.LogError($" Nav2RobotController:   cmd_vel: {e.Message}");
        }
    }

    void FixedUpdate()
    {
        if (!isSubscribed || !enableMovement) return;

        if (hasPendingCommand)
        {
            currentLinearVel = pendingLinearX;
            currentAngularVel = pendingAngularZ;

            Vector3 localVelocity = new Vector3(0, 0, pendingLinearX * velocityMultiplier);
            targetVelocity = transform.TransformDirection(localVelocity);

            targetAngularVelocity = pendingAngularZ * velocityMultiplier;

            hasPendingCommand = false;

            if (Time.frameCount % 25 == 0)
            {
                Debug.Log($" linear={pendingLinearX:F3}, angular={pendingAngularZ:F3}, " +
                         $"vel={targetVelocity.magnitude:F3}, angVel={targetAngularVelocity:F3}");
            }
        }

        try
        {
            rb.linearVelocity = targetVelocity;
        }
        catch
        {
            rb.linearVelocity = targetVelocity;
        }

        rb.angularVelocity = new Vector3(0, targetAngularVelocity, 0);
    }

    void OnDestroy()
    {
        if (rosBridge != null)
        {
            rosBridge.OnMessageReceived -= OnROSMessageReceived;
        }
    }



    void OnDrawGizmos()
    {
        if (rb == null) return;

        Gizmos.color = Color.red;
        Gizmos.DrawRay(transform.position, transform.forward * 2f);

        Gizmos.color = Color.green;
        Gizmos.DrawRay(transform.position, rb.linearVelocity);
    }
}
