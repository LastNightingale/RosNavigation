using UnityEngine;
using TMPro;

/// <summary>
///  clearance distance    
///       safety zone
/// </summary>
public class ClearanceVisualization : MonoBehaviour
{
    [Header("Settings")]
    [SerializeField] private Transform robot;
    [SerializeField] private float safetyThreshold = 0.3f; //   
    [SerializeField] private float maxRange = 2.0f;        //   

    [Header("UI")]
    [SerializeField] private TextMeshProUGUI clearanceText;
    [SerializeField] private bool showUI = true;

    [Header("Visualization")]
    [SerializeField] private bool showSafetyZone = true;
    [SerializeField] private bool showLidarRays = true;
    [SerializeField] private int numberOfRays = 36;        //    
    [SerializeField] private Color safeColor = Color.green;
    [SerializeField] private Color warningColor = Color.yellow;
    [SerializeField] private Color dangerColor = Color.red;

    private float currentMinClearance = 1.0f;
    private float sessionMinClearance = 1.0f;
    private float avgClearance = 0.6f;
    private int violationCount = 0;
    private int totalMeasurements = 0;

    private System.Random random;
    private float[] rayDistances;

    void Start()
    {
        random = new System.Random();
        rayDistances = new float[numberOfRays];

        if (robot == null)
        {
            GameObject robotObj = GameObject.FindGameObjectWithTag("Robot");
            if (robotObj == null) robotObj = GameObject.Find("Robot");
            if (robotObj != null) robot = robotObj.transform;
        }

        for (int i = 0; i < numberOfRays; i++)
        {
            rayDistances[i] = maxRange;
        }

        Debug.Log(" ClearanceVisualization:    ");
    }

    void Update()
    {
        if (robot == null) return;

        SimulateLidarScan();

        if (showUI && clearanceText != null)
        {
            UpdateUI();
        }
    }

    void SimulateLidarScan()
    {
        currentMinClearance = maxRange;

        for (int i = 0; i < numberOfRays; i++)
        {
            float angle = (360f / numberOfRays) * i;
            Quaternion rotation = Quaternion.Euler(0, angle, 0);
            Vector3 direction = robot.rotation * rotation * Vector3.forward;
            Vector3 origin = robot.position + Vector3.up * 0.3f;

            RaycastHit hit;
            if (Physics.Raycast(origin, direction, out hit, maxRange))
            {
                rayDistances[i] = hit.distance;

                float noise = (float)random.NextDouble() * 0.02f - 0.01f;
                rayDistances[i] += noise;
            }
            else
            {
                rayDistances[i] = maxRange;
            }

            if (rayDistances[i] < currentMinClearance)
            {
                currentMinClearance = rayDistances[i];
            }
        }

        totalMeasurements++;

        if (currentMinClearance < sessionMinClearance)
        {
            sessionMinClearance = currentMinClearance;
        }

        if (currentMinClearance < safetyThreshold)
        {
            violationCount++;
        }

        avgClearance = avgClearance * 0.95f + currentMinClearance * 0.05f;
    }

    void UpdateUI()
    {
        Color textColor = safeColor;
        string status = "SAFE";

        if (currentMinClearance < safetyThreshold)
        {
            textColor = dangerColor;
            status = " WARNING";
        }
        else if (currentMinClearance < safetyThreshold * 1.5f)
        {
            textColor = warningColor;
            status = "CAUTION";
        }

        float violationPercent = totalMeasurements > 0 ?
            (violationCount * 100f / totalMeasurements) : 0f;

        clearanceText.text = $"<b>CLEARANCE MONITORING</b>\n" +
                           $"Status: <color=#{ColorUtility.ToHtmlStringRGB(textColor)}>{status}</color>\n" +
                           $"Current: {currentMinClearance:F2}m\n" +
                           $"Min (session): {sessionMinClearance:F2}m\n" +
                           $"Average: {avgClearance:F2}m\n" +
                           $"Violations: {violationCount} ({violationPercent:F1}%)";

        clearanceText.color = Color.white;
    }

    void OnDrawGizmos()
    {
        if (robot == null || !Application.isPlaying) return;

        Vector3 robotPos = robot.position + Vector3.up * 0.3f;

        if (showSafetyZone)
        {
            Color zoneColor = currentMinClearance < safetyThreshold ? dangerColor :
                             currentMinClearance < safetyThreshold * 1.5f ? warningColor :
                             safeColor;
            zoneColor.a = 0.2f;

            Gizmos.color = zoneColor;
            DrawCircle(robotPos, safetyThreshold, 32);

            zoneColor.a = 0.8f;
            Gizmos.color = zoneColor;
            DrawCircleOutline(robotPos, safetyThreshold, 32);
        }

        if (showLidarRays && rayDistances != null)
        {
            for (int i = 0; i < numberOfRays; i++)
            {
                float angle = (360f / numberOfRays) * i;
                Quaternion rotation = Quaternion.Euler(0, angle, 0);
                Vector3 direction = robot.rotation * rotation * Vector3.forward;

                Color rayColor;
                if (rayDistances[i] < safetyThreshold)
                {
                    rayColor = dangerColor;
                }
                else if (rayDistances[i] < safetyThreshold * 1.5f)
                {
                    rayColor = warningColor;
                }
                else
                {
                    rayColor = safeColor;
                }
                rayColor.a = 0.6f;

                Gizmos.color = rayColor;
                Vector3 endPoint = robotPos + direction * Mathf.Min(rayDistances[i], maxRange);
                Gizmos.DrawLine(robotPos, endPoint);

                if (rayDistances[i] < maxRange)
                {
                    Gizmos.DrawSphere(endPoint, 0.03f);
                }
            }

            float minAngle = 0;
            float minDist = maxRange;
            for (int i = 0; i < numberOfRays; i++)
            {
                if (rayDistances[i] < minDist)
                {
                    minDist = rayDistances[i];
                    minAngle = (360f / numberOfRays) * i;
                }
            }

            if (minDist < maxRange)
            {
                Quaternion minRotation = Quaternion.Euler(0, minAngle, 0);
                Vector3 minDirection = robot.rotation * minRotation * Vector3.forward;
                Vector3 closestPoint = robotPos + minDirection * minDist;

                Gizmos.color = dangerColor;
                Gizmos.DrawWireSphere(closestPoint, 0.1f);
            }
        }
    }

    void DrawCircle(Vector3 center, float radius, int segments)
    {
        float angleStep = 360f / segments;
        for (int i = 0; i < segments; i++)
        {
            float angle1 = i * angleStep * Mathf.Deg2Rad;
            float angle2 = (i + 1) * angleStep * Mathf.Deg2Rad;

            Vector3 p1 = center + new Vector3(Mathf.Cos(angle1) * radius, 0, Mathf.Sin(angle1) * radius);
            Vector3 p2 = center + new Vector3(Mathf.Cos(angle2) * radius, 0, Mathf.Sin(angle2) * radius);
            Vector3 p3 = center;

            Gizmos.DrawLine(p1, p2);
            Gizmos.DrawLine(p2, p3);
            Gizmos.DrawLine(p3, p1);
        }
    }

    void DrawCircleOutline(Vector3 center, float radius, int segments)
    {
        float angleStep = 360f / segments;
        for (int i = 0; i < segments; i++)
        {
            float angle1 = i * angleStep * Mathf.Deg2Rad;
            float angle2 = (i + 1) * angleStep * Mathf.Deg2Rad;

            Vector3 p1 = center + new Vector3(Mathf.Cos(angle1) * radius, 0, Mathf.Sin(angle1) * radius);
            Vector3 p2 = center + new Vector3(Mathf.Cos(angle2) * radius, 0, Mathf.Sin(angle2) * radius);

            Gizmos.DrawLine(p1, p2);
        }
    }

    public float GetCurrentClearance() => currentMinClearance;
    public float GetMinClearance() => sessionMinClearance;
    public float GetAvgClearance() => avgClearance;
    public int GetViolationCount() => violationCount;
    public float GetViolationPercent() => totalMeasurements > 0 ?
        (violationCount * 100f / totalMeasurements) : 0f;
}
