using UnityEngine;
using System.Collections.Generic;
using ROSMessages;

/// <summary>
///  TF (Transform)   ROS2
///     
///   SLAM    RViz
/// </summary>
public class TFPublisher : MonoBehaviour
{
    [Header("ROSBridge")]
    [SerializeField] private ROSBridgeWebSocket rosBridge;
    [SerializeField] private string tfTopic = "/tf";

    [Header("Transform Tree")]
    [SerializeField] private Transform baseLink;           //   
    [SerializeField] private Transform laserFrame;         //  LIDAR 

    [Header("Frame Names")]
    [SerializeField] private string odomFrameId = "odom";
    [SerializeField] private string baseLinkFrameId = "base_link";
    [SerializeField] private string laserFrameId = "laser";

    [Header("Settings")]
    [SerializeField] private float publishRate = 50f;      //   TF (Hz) -   Nav2

    private float lastPublishTime = 0f;
    private bool topicReady = false;

    async void Start()
    {
        if (rosBridge == null)
        {
            rosBridge = FindObjectOfType<ROSBridgeWebSocket>();
        }

        if (rosBridge == null)
        {
            Debug.LogError("TFPublisher: ROSBridge  !");
            return;
        }

        if (baseLink == null)
        {
            baseLink = transform;
        }

        while (!rosBridge.IsConnected())
        {
            await System.Threading.Tasks.Task.Delay(100);
        }

        await rosBridge.Advertise(tfTopic, "tf2_msgs/TFMessage");
        Debug.Log("TFPublisher:   /tf");

        await System.Threading.Tasks.Task.Delay(500);
        topicReady = true;

        Debug.Log(" TF Publisher !");
    }

    void Update()
    {
        if (!topicReady || rosBridge == null || !rosBridge.IsConnected())
            return;

        if (Time.time - lastPublishTime >= 1f / publishRate)
        {
            PublishTransforms();
            lastPublishTime = Time.time;
        }
    }

    /// <summary>
    ///   
    /// </summary>
    async void PublishTransforms()
    {
        var transforms = new List<object>();

        transforms.Add(CreateTransformStamped(
            odomFrameId,
            baseLinkFrameId,
            baseLink.position,
            baseLink.rotation
        ));

        if (laserFrame != null)
        {
            Vector3 localPos = baseLink.InverseTransformPoint(laserFrame.position);
            UnityEngine.Quaternion localRot = UnityEngine.Quaternion.Inverse(baseLink.rotation) * laserFrame.rotation;

            UnityEngine.Quaternion correction = UnityEngine.Quaternion.Euler(0, 0, 90);
            localRot = localRot * correction;

            transforms.Add(CreateTransformStamped(
                baseLinkFrameId,
                laserFrameId,
                localPos,
                localRot
            ));
        }

        var tfMessage = new { transforms = transforms.ToArray() };

        try
        {
            await rosBridge.Publish(tfTopic, "tf2_msgs/TFMessage", tfMessage);
        }
        catch (System.Exception e)
        {
            Debug.LogError($"TFPublisher:  : {e.Message}");
        }
    }

    /// <summary>
    ///  TransformStamped 
    /// </summary>
    object CreateTransformStamped(string parentFrame, string childFrame, Vector3 position, UnityEngine.Quaternion rotation)
    {

        var rosPosition = new
        {
            x = (double)position.z,      // Unity Z -> ROS X
            y = (double)-position.x,     // Unity -X -> ROS Y
            z = (double)position.y       // Unity Y -> ROS Z
        };


        var coordTransform = UnityEngine.Quaternion.Euler(-90, 0, 0);
        var transformedRot = coordTransform * rotation * UnityEngine.Quaternion.Inverse(coordTransform);

        var rosRotation = new
        {
            x = (double)transformedRot.z,
            y = (double)-transformedRot.x,
            z = (double)transformedRot.y,
            w = (double)transformedRot.w
        };

        var rosStamp = ROSMessages.Header.Stamp.Now();
        var stamp = new
        {
            sec = rosStamp.sec,
            nanosec = rosStamp.nanosec
        };

        var header = new
        {
            stamp = stamp,
            frame_id = parentFrame
        };

        var transform = new
        {
            translation = rosPosition,
            rotation = rosRotation
        };

        return new
        {
            header = header,
            child_frame_id = childFrame,
            transform = transform
        };
    }


}
