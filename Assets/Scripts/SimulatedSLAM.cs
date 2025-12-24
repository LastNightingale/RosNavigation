using UnityEngine;
using System.Threading.Tasks;
using Newtonsoft.Json.Linq;
using System;
using ROSMessages;

/// <summary>
/// Simulated SLAM system for testing different SLAM algorithm accuracies
/// Adds realistic noise to ground truth to simulate various SLAM implementations
/// </summary>
public class SimulatedSLAM : MonoBehaviour
{
    [Header("ROS Connection")]
    [SerializeField] private ROSBridgeWebSocket rosBridge;
    [SerializeField] private string slamPoseTopic = "/amcl_pose";
    [SerializeField] private string tfTopic = "/tf";
    [SerializeField] private float publishRate = 10f; // Hz

    [Header("SLAM Algorithm Simulation")]
    [Tooltip("Different presets simulate different SLAM algorithms")]
    public SLAMAlgorithmPreset algorithmPreset = SLAMAlgorithmPreset.HighAccuracy;

    [Header("Custom Error Parameters")]
    [Tooltip("Position error standard deviation (meters)")]
    [SerializeField] private float positionNoiseSigma = 0.05f;

    [Tooltip("Rotation error standard deviation (degrees)")]
    [SerializeField] private float rotationNoiseSigma = 2.0f;

    [Tooltip("Drift accumulation rate (m/s)")]
    [SerializeField] private float driftRate = 0.01f;

    [Header("Status")]
    [SerializeField] private bool isPublishing = false;
    [SerializeField] private Vector3 currentError = Vector3.zero;
    [SerializeField] private float currentDrift = 0f;

    private float publishInterval;
    private float timeSinceLastPublish = 0f;
    private Vector3 accumulatedDrift = Vector3.zero;
    private System.Random random;

    public enum SLAMAlgorithmPreset
    {
        Perfect,          // _pos=0.00, _rot=0.0  -   
        HighAccuracy,     // _pos=0.02, _rot=1.0  - gmapping  
        MediumAccuracy,   // _pos=0.05, _rot=2.0  - slam_toolbox 
        LowAccuracy,      // _pos=0.10, _rot=5.0  -  
        VeryNoisy,        // _pos=0.20, _rot=10.0 -   
        Custom            //   
    }

    void Start()
    {
        random = new System.Random();
        publishInterval = 1f / publishRate;

        ApplyPreset();
        StartPublishing();

        Debug.Log($" SimulatedSLAM:  '{algorithmPreset}' (_pos={positionNoiseSigma:F3}m, _rot={rotationNoiseSigma:F1})");
    }

    void ApplyPreset()
    {
        switch (algorithmPreset)
        {
            case SLAMAlgorithmPreset.Perfect:
                positionNoiseSigma = 0.00f;
                rotationNoiseSigma = 0.0f;
                driftRate = 0.0f;
                break;

            case SLAMAlgorithmPreset.HighAccuracy:
                positionNoiseSigma = 0.02f;
                rotationNoiseSigma = 1.0f;
                driftRate = 0.005f;
                break;

            case SLAMAlgorithmPreset.MediumAccuracy:
                positionNoiseSigma = 0.05f;
                rotationNoiseSigma = 2.0f;
                driftRate = 0.01f;
                break;

            case SLAMAlgorithmPreset.LowAccuracy:
                positionNoiseSigma = 0.10f;
                rotationNoiseSigma = 5.0f;
                driftRate = 0.02f;
                break;

            case SLAMAlgorithmPreset.VeryNoisy:
                positionNoiseSigma = 0.20f;
                rotationNoiseSigma = 10.0f;
                driftRate = 0.05f;
                break;

            case SLAMAlgorithmPreset.Custom:
                break;
        }
    }

    async void StartPublishing()
    {
        if (rosBridge == null)
        {
            rosBridge = FindObjectOfType<ROSBridgeWebSocket>();
            if (rosBridge == null)
            {
                Debug.LogError(" SimulatedSLAM: ROSBridge  !");
                return;
            }
        }

        while (!rosBridge.IsConnected())
        {
            await Task.Delay(100);
        }

        Debug.Log($" SimulatedSLAM:   {slamPoseTopic}  {tfTopic}...");

        await rosBridge.Advertise(slamPoseTopic, "geometry_msgs/PoseWithCovarianceStamped");
        await rosBridge.Advertise(tfTopic, "tf2_msgs/TFMessage");

        await Task.Delay(500);

        isPublishing = true;

        Debug.Log($" SimulatedSLAM:   {slamPoseTopic}  {tfTopic} (mapodom)");
    }

    void Update()
    {
        if (!isPublishing) return;

        timeSinceLastPublish += Time.deltaTime;

        if (timeSinceLastPublish >= publishInterval)
        {
            PublishSLAMPose();
            timeSinceLastPublish = 0f;
        }
    }

    void PublishSLAMPose()
    {
        Vector3 truePosition = transform.position;
        UnityEngine.Quaternion trueRotation = transform.rotation;

        Vector3 positionNoise = new Vector3(
            GaussianRandom(0, positionNoiseSigma),
            0, // No vertical error (2D SLAM)
            GaussianRandom(0, positionNoiseSigma)
        );

        accumulatedDrift += new Vector3(
            GaussianRandom(0, driftRate * Time.deltaTime),
            0,
            GaussianRandom(0, driftRate * Time.deltaTime)
        );

        Vector3 noisyPosition = truePosition + positionNoise + accumulatedDrift;
        currentError = positionNoise + accumulatedDrift;
        currentDrift = accumulatedDrift.magnitude;

        float rotationNoise = GaussianRandom(0, rotationNoiseSigma);
        UnityEngine.Quaternion noisyRotation = trueRotation *
        UnityEngine.Quaternion.Euler(0, rotationNoise, 0);

        var rosPosition = new
        {
            x = (double)noisyPosition.z,
            y = (double)-noisyPosition.x,
            z = (double)noisyPosition.y
        };

        var rosOrientation = UnityToROSQuaternion(noisyRotation);

        double[] covariance = new double[36];
        double posVar = positionNoiseSigma * positionNoiseSigma;
        double rotVar = (rotationNoiseSigma * Mathf.Deg2Rad) * (rotationNoiseSigma * Mathf.Deg2Rad);

        covariance[0] = posVar;   // x variance
        covariance[7] = posVar;   // y variance
        covariance[14] = 0.0001;  // z variance (very small for 2D)
        covariance[21] = 0.0001;  // roll variance (very small for 2D)
        covariance[28] = 0.0001;  // pitch variance (very small for 2D)
        covariance[35] = rotVar;  // yaw variance

        var stamp = Header.Stamp.Now();
        var message = new
        {
            header = new
            {
                stamp = new { sec = stamp.sec, nanosec = stamp.nanosec },
                frame_id = "map"
            },
            pose = new
            {
                pose = new
                {
                    position = rosPosition,
                    orientation = rosOrientation
                },
                covariance = covariance
            }
        };

        rosBridge.Publish(slamPoseTopic, "geometry_msgs/PoseWithCovarianceStamped", JObject.FromObject(message));

        PublishMapToOdomTransform(rosPosition, rosOrientation, stamp);
    }

    void PublishMapToOdomTransform(object rosPosition, object rosOrientation, Header.Stamp stamp)
    {
        var transformStamped = new
        {
            header = new
            {
                stamp = new { sec = stamp.sec, nanosec = stamp.nanosec },
                frame_id = "map"
            },
            child_frame_id = "odom",
            transform = new
            {
                translation = rosPosition,
                rotation = rosOrientation
            }
        };

        var tfMessage = new
        {
            transforms = new[] { transformStamped }
        };

        rosBridge.Publish(tfTopic, "tf2_msgs/TFMessage", JObject.FromObject(tfMessage));
    }

    private float GaussianRandom(float mean, float stdDev)
    {
        if (stdDev == 0) return mean;

        double u1 = 1.0 - random.NextDouble();
        double u2 = 1.0 - random.NextDouble();
        double randStdNormal = Math.Sqrt(-2.0 * Math.Log(u1)) * Math.Sin(2.0 * Math.PI * u2);
        return mean + stdDev * (float)randStdNormal;
    }

    private object UnityToROSQuaternion(UnityEngine.Quaternion unityQuat)
    {
        return new
        {
            x = (double)unityQuat.z,
            y = (double)-unityQuat.x,
            z = (double)unityQuat.y,
            w = (double)-unityQuat.w
        };
    }

    void OnDrawGizmosSelected()
    {
        if (!Application.isPlaying) return;

        Gizmos.color = Color.red;
        Gizmos.DrawLine(transform.position, transform.position + currentError);

#if UNITY_EDITOR
        UnityEngine.GUIStyle style = new UnityEngine.GUIStyle();
        style.normal.textColor = Color.yellow;
        UnityEditor.Handles.Label(transform.position + Vector3.up * 0.5f,
            $"Error: {currentError.magnitude:F3}m\nDrift: {currentDrift:F3}m", style);
#endif
    }

    public void SetAlgorithm(SLAMAlgorithmPreset preset)
    {
        algorithmPreset = preset;
        ApplyPreset();
        accumulatedDrift = Vector3.zero; // Reset drift
        Debug.Log($" SimulatedSLAM:   '{preset}' (={positionNoiseSigma:F3}m)");
    }

    public float GetCurrentError()
    {
        return currentError.magnitude;
    }

    public void ResetDrift()
    {
        accumulatedDrift = Vector3.zero;
        currentDrift = 0f;
        Debug.Log(" SimulatedSLAM: Drift ");
    }
}
