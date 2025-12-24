using UnityEngine;
using System.Collections.Generic;
using System;
using Newtonsoft.Json.Linq;

/// <summary>
///  Ground Truth ( )     SLAM 
///     SLAM 
/// </summary>
public class GroundTruthRecorder : MonoBehaviour
{
    [Header("ROSBridge")]
    [SerializeField] private ROSBridgeWebSocket rosBridge;

    [Header("Robot Transform")]
    [SerializeField] private Transform robotTransform;

    [Header("ROS Topics")]
    [SerializeField] private string odomTopic = "/odom";           //   Unity
    [SerializeField] private string slamPoseTopic = "/amcl_pose";  // SLAM   (SimulatedSLAM)

    [Header("Recording Settings")]
    [SerializeField] private float recordRate = 10f;               //   (Hz)
    [SerializeField] private bool autoStart = true;                //  
    [SerializeField] private bool recordToFile = true;             //   

    [Header("Metrics Display")]
    [SerializeField] private bool showMetrics = true;              //    

    private List<PoseData> groundTruthTrajectory = new List<PoseData>();
    private List<PoseData> slamTrajectory = new List<PoseData>();

    private Vector3 currentSlamPosition = Vector3.zero;
    private Quaternion currentSlamRotation = Quaternion.identity;
    private bool hasSlamData = false;

    private float currentError = 0f;
    private float totalError = 0f;
    private float maxError = 0f;
    private int errorSamples = 0;

    private bool isRecording = false;
    private float lastRecordTime = 0f;
    private float recordingStartTime = 0f;

    /// <summary>
    ///     
    /// </summary>
    [Serializable]
    public class PoseData
    {
        public float timestamp;
        public Vector3 position;
        public Quaternion rotation;
        public float error;  //   ground truth (  SLAM)

        public PoseData(float time, Vector3 pos, Quaternion rot, float err = 0f)
        {
            timestamp = time;
            position = pos;
            rotation = rot;
            error = err;
        }
    }

    async void Start()
    {
        if (rosBridge == null)
            rosBridge = FindObjectOfType<ROSBridgeWebSocket>();

        if (robotTransform == null)
            robotTransform = transform;

        if (rosBridge == null)
        {
            Debug.LogError("GroundTruth: ROSBridge  !");
            return;
        }

        while (!rosBridge.IsConnected())
        {
            await System.Threading.Tasks.Task.Delay(100);
        }

        await rosBridge.Subscribe(slamPoseTopic, "geometry_msgs/PoseWithCovarianceStamped");

        rosBridge.OnMessageReceived += OnROSMessageReceived;

        Debug.Log(" Ground Truth Recorder !");

        if (autoStart)
        {
            StartRecording();
        }
    }

    void Update()
    {
        if (!isRecording)
            return;

        if (Time.time - lastRecordTime >= 1f / recordRate)
        {
            RecordGroundTruth();
            lastRecordTime = Time.time;
        }

        if (hasSlamData)
        {
            UpdateMetrics();
        }
    }

    /// <summary>
    ///   Ground Truth 
    /// </summary>
    void RecordGroundTruth()
    {
        float timestamp = Time.time - recordingStartTime;

        var gtData = new PoseData(
            timestamp,
            robotTransform.position,
            robotTransform.rotation
        );

        groundTruthTrajectory.Add(gtData);
    }

    /// <summary>
    ///    ROS
    /// </summary>
    void OnROSMessageReceived(string topic, JObject message)
    {
        if (topic == slamPoseTopic)
        {
            HandleSlamPose(message);
        }
    }

    /// <summary>
    ///  SLAM pose 
    /// </summary>
    void HandleSlamPose(JObject message)
    {
        try
        {
            var poseWithCovariance = message["pose"];
            var pose = poseWithCovariance["pose"];
            var position = pose["position"];
            var orientation = pose["orientation"];

            float rosX = position["x"].Value<float>();
            float rosY = position["y"].Value<float>();
            float rosZ = position["z"].Value<float>();

            currentSlamPosition = new Vector3(
                -rosY,  // ROS Y -> Unity -X
                rosZ,   // ROS Z -> Unity Y
                rosX    // ROS X -> Unity Z
            );

            float qx = orientation["x"].Value<float>();
            float qy = orientation["y"].Value<float>();
            float qz = orientation["z"].Value<float>();
            float qw = orientation["w"].Value<float>();

            currentSlamRotation = new Quaternion(
                -qy,  // ROS Y -> Unity -X
                qz,   // ROS Z -> Unity Y
                qx,   // ROS X -> Unity Z
                qw
            );

            hasSlamData = true;

            if (isRecording)
            {
                float timestamp = Time.time - recordingStartTime;
                float error = Vector3.Distance(robotTransform.position, currentSlamPosition);

                var slamData = new PoseData(
                    timestamp,
                    currentSlamPosition,
                    currentSlamRotation,
                    error
                );

                slamTrajectory.Add(slamData);
            }
        }
        catch (Exception e)
        {
            Debug.LogError($"GroundTruth:   SLAM pose: {e.Message}");
        }
    }

    /// <summary>
    ///   
    /// </summary>
    void UpdateMetrics()
    {
        currentError = Vector3.Distance(robotTransform.position, currentSlamPosition);

        totalError += currentError;
        errorSamples++;

        if (currentError > maxError)
            maxError = currentError;
    }

    /// <summary>
    ///  
    /// </summary>
    public void StartRecording()
    {
        isRecording = true;
        recordingStartTime = Time.time;
        groundTruthTrajectory.Clear();
        slamTrajectory.Clear();

        currentError = 0f;
        totalError = 0f;
        maxError = 0f;
        errorSamples = 0;

        Debug.Log("Ground Truth:  ");
    }

    /// <summary>
    ///  
    /// </summary>
    public void StopRecording()
    {
        isRecording = false;
        Debug.Log($"Ground Truth:  .  {groundTruthTrajectory.Count} ");

        if (recordToFile)
        {
            SaveToFile();
        }
    }

    /// <summary>
    ///    
    /// </summary>
    void SaveToFile()
    {
        string timestamp = DateTime.Now.ToString("yyyy-MM-dd_HH-mm-ss");
        string filename = $"slam_test_{timestamp}";

        SaveTrajectoryCSV($"{filename}_ground_truth.csv", groundTruthTrajectory);
        SaveTrajectoryCSV($"{filename}_slam.csv", slamTrajectory);

        SaveMetricsCSV($"{filename}_metrics.csv");

        Debug.Log($"Ground Truth:    {Application.dataPath}/../{filename}_*.csv");
    }

    /// <summary>
    ///    CSV
    /// </summary>
    void SaveTrajectoryCSV(string filename, List<PoseData> trajectory)
    {
        string path = System.IO.Path.Combine(Application.dataPath, "..", filename);

        using (var writer = new System.IO.StreamWriter(path))
        {
            writer.WriteLine("timestamp,pos_x,pos_y,pos_z,rot_x,rot_y,rot_z,rot_w,error");

            foreach (var pose in trajectory)
            {
                writer.WriteLine($"{pose.timestamp:F3},{pose.position.x:F4},{pose.position.y:F4},{pose.position.z:F4}," +
                               $"{pose.rotation.x:F4},{pose.rotation.y:F4},{pose.rotation.z:F4},{pose.rotation.w:F4}," +
                               $"{pose.error:F4}");
            }
        }
    }

    /// <summary>
    ///    CSV
    /// </summary>
    void SaveMetricsCSV(string filename)
    {
        string path = System.IO.Path.Combine(Application.dataPath, "..", filename);

        float avgError = errorSamples > 0 ? totalError / errorSamples : 0f;
        float rmse = CalculateRMSE();

        using (var writer = new System.IO.StreamWriter(path))
        {
            writer.WriteLine("metric,value");
            writer.WriteLine($"samples,{errorSamples}");
            writer.WriteLine($"avg_error,{avgError:F4}");
            writer.WriteLine($"max_error,{maxError:F4}");
            writer.WriteLine($"rmse,{rmse:F4}");
            writer.WriteLine($"duration,{Time.time - recordingStartTime:F2}");
        }
    }

    /// <summary>
    ///  RMSE (Root Mean Square Error)
    /// </summary>
    float CalculateRMSE()
    {
        if (slamTrajectory.Count == 0)
            return 0f;

        float sumSquaredErrors = 0f;

        foreach (var slamPose in slamTrajectory)
        {
            sumSquaredErrors += slamPose.error * slamPose.error;
        }

        return Mathf.Sqrt(sumSquaredErrors / slamTrajectory.Count);
    }

    /// <summary>
    ///   
    /// </summary>
    public string GetMetricsString()
    {
        float avgError = errorSamples > 0 ? totalError / errorSamples : 0f;
        float rmse = CalculateRMSE();

        return $"Current: {currentError:F3}m | Avg: {avgError:F3}m | Max: {maxError:F3}m | RMSE: {rmse:F3}m";
    }






    void OnDestroy()
    {
        if (rosBridge != null)
        {
            rosBridge.OnMessageReceived -= OnROSMessageReceived;
        }

        if (isRecording && recordToFile)
        {
            StopRecording();
        }
    }

    void OnApplicationQuit()
    {
        if (isRecording && recordToFile)
        {
            StopRecording();
        }
    }
}
