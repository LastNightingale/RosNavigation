using UnityEngine;
using ROSMessages;

/// <summary>
///  LIDAR   Unity
///  Physics Raycasts    
///  sensor_msgs/LaserScan  ROS2 SLAM 
/// </summary>
public class LidarSensor : MonoBehaviour
{
    [Header("ROSBridge")]
    [SerializeField] private ROSBridgeWebSocket rosBridge;
    [SerializeField] private string scanTopic = "/scan";

    [Header(" LIDAR")]
    [SerializeField] private int numberOfRays = 360;        //   (360 = 1   )
    [SerializeField] private float scanRange = 10f;         //   ()
    [SerializeField] private float minRange = 0.1f;         //   ()
    [SerializeField] private float scanRate = 10f;          //   ()
    [SerializeField] private float angleMin = -180f;        //   ()
    [SerializeField] private float angleMax = 180f;         //   ()
    [SerializeField] private float heightOffset = 0f;       //  LIDAR   '

    [Header("")]
    [SerializeField] private bool showDebugRays = true;     //    Scene view
    [SerializeField] private bool showGizmos = true;        //  Gizmos
    [SerializeField] private Color hitColor = Color.red;    //    
    [SerializeField] private Color missColor = Color.green; //    

    [Header("")]
    [SerializeField] private LayerMask scanLayers = -1;     //    (  )

    private float lastScanTime = 0f;
    private float[] lastRanges;                             //   
    private bool topicReady = false;

    async void Start()
    {
        if (rosBridge == null)
        {
            rosBridge = FindObjectOfType<ROSBridgeWebSocket>();
        }

        if (rosBridge == null)
        {
            Debug.LogError("ROSBridge  ! LIDAR    .");
            return;
        }

        while (!rosBridge.IsConnected())
        {
            await System.Threading.Tasks.Task.Delay(100);
        }

        await rosBridge.Advertise(scanTopic, "sensor_msgs/LaserScan");
        Debug.Log($"LIDAR:   {scanTopic}");

        await System.Threading.Tasks.Task.Delay(500);

        topicReady = true;
        lastRanges = new float[numberOfRays];

        Debug.Log($" LIDAR ! : {numberOfRays}, : {scanRange}m, : {scanRate}Hz");
    }

    void Update()
    {
        if (!topicReady || rosBridge == null || !rosBridge.IsConnected())
            return;

        if (Time.time - lastScanTime >= 1f / scanRate)
        {
            PerformScan();
            lastScanTime = Time.time;
        }
    }

    /// <summary>
    ///   
    /// </summary>
    void PerformScan()
    {
        var scan = new LaserScan("laser");

        scan.angle_min = angleMax * Mathf.Deg2Rad;        //  !
        scan.angle_max = angleMin * Mathf.Deg2Rad;        //  !
        scan.angle_increment = -(angleMax - angleMin) / numberOfRays * Mathf.Deg2Rad;  //  increment
        scan.time_increment = 0f;                         //   
        scan.scan_time = 1f / scanRate;
        scan.range_min = minRange;
        scan.range_max = scanRange;
        scan.ranges = new float[numberOfRays];
        scan.intensities = new float[0];                  //   

        Vector3 lidarPosition = transform.position + Vector3.up * heightOffset;

        for (int i = 0; i < numberOfRays; i++)
        {
            float angle = angleMin + (angleMax - angleMin) * i / numberOfRays;

            UnityEngine.Quaternion rotation = UnityEngine.Quaternion.Euler(0, angle, 0);
            Vector3 direction = transform.rotation * rotation * Vector3.forward;

            RaycastHit hit;
            if (Physics.Raycast(lidarPosition, direction, out hit, scanRange, scanLayers))
            {
                scan.ranges[i] = hit.distance;
                lastRanges[i] = hit.distance;

                if (showDebugRays)
                {
                    Debug.DrawRay(lidarPosition, direction * hit.distance, hitColor);
                }
            }
            else
            {
                scan.ranges[i] = scanRange;
                lastRanges[i] = scanRange;

                if (showDebugRays)
                {
                    Debug.DrawRay(lidarPosition, direction * scanRange, missColor);
                }
            }
        }

        PublishScan(scan);
    }

    /// <summary>
    ///  LaserScan 
    /// </summary>
    async void PublishScan(LaserScan scan)
    {
        try
        {
            await rosBridge.Publish(scanTopic, "sensor_msgs/LaserScan", scan);
        }
        catch (System.Exception e)
        {
            Debug.LogError($"LIDAR:  : {e.Message}");
        }
    }

    /// <summary>
    ///  LIDAR  Scene view
    /// </summary>
    void OnDrawGizmos()
    {
        if (!showGizmos || lastRanges == null)
            return;

        Vector3 lidarPosition = transform.position + Vector3.up * heightOffset;

        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(lidarPosition, 0.1f);

        Gizmos.color = Color.cyan;

        for (int i = 0; i < lastRanges.Length; i++)
        {
            float angle = angleMin + (angleMax - angleMin) * i / lastRanges.Length;
            UnityEngine.Quaternion rotation = UnityEngine.Quaternion.Euler(0, angle, 0);
            Vector3 direction = transform.rotation * rotation * Vector3.forward;

            if (lastRanges[i] < scanRange)
            {
                Gizmos.color = new Color(1f, 0f, 0f, 0.3f);
                Gizmos.DrawLine(lidarPosition, lidarPosition + direction * lastRanges[i]);
                Gizmos.DrawSphere(lidarPosition + direction * lastRanges[i], 0.05f);
            }
        }

        Gizmos.color = new Color(0f, 1f, 1f, 0.1f);
        Vector3 leftBound = transform.rotation * UnityEngine.Quaternion.Euler(0, angleMin, 0) * Vector3.forward * scanRange;
        Vector3 rightBound = transform.rotation * UnityEngine.Quaternion.Euler(0, angleMax, 0) * Vector3.forward * scanRange;
        Gizmos.DrawLine(lidarPosition, lidarPosition + leftBound);
        Gizmos.DrawLine(lidarPosition, lidarPosition + rightBound);
    }

    /// <summary>
    ///        
    ///       
    /// </summary>
    /// <returns>   ,  scanRange    </returns>
    public float GetMinimumClearance()
    {
        if (lastRanges == null || lastRanges.Length == 0)
            return scanRange;

        float minDistance = scanRange;
        for (int i = 0; i < lastRanges.Length; i++)
        {
            if (lastRanges[i] < minDistance)
            {
                minDistance = lastRanges[i];
            }
        }

        return minDistance;
    }

    /// <summary>
    /// GUI    LIDAR
    /// </summary>



}
