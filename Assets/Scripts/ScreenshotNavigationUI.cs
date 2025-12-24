using UnityEngine;
using TMPro;
using UnityEngine.UI;

/// <summary>
///  UI     
///   UI      
/// </summary>
public class ScreenshotNavigationUI : MonoBehaviour
{
    [Header("References")]
    public Transform robot;
    public LineRenderer pathRenderer;
    public Transform startMarker;
    public Transform goalMarker;

    [Header("UI Elements")]
    public TextMeshProUGUI statusText;
    public TextMeshProUGUI metricsText;
    public TextMeshProUGUI algorithmText;
    public Image statusBackground;

    [Header("Colors")]
    public Color colorPlanning = new Color(0.2f, 0.6f, 1f, 0.8f);  // 
    public Color colorFollowing = new Color(0.2f, 0.8f, 0.3f, 0.8f); // 
    public Color colorSlowdown = new Color(1f, 0.7f, 0.2f, 0.8f);   // 
    public Color colorGoalReached = new Color(0.3f, 1f, 0.3f, 0.8f); // -

    private Vector3[] waypoints = new Vector3[]
    {
        new Vector3(-2.0f, 0.1f, -2.0f),   // Start
        new Vector3(-1.5f, 0.1f, -1.0f),
        new Vector3(-0.5f, 0.1f, 0.0f),
        new Vector3(0.0f, 0.1f, 0.5f),
        new Vector3(0.5f, 0.1f, 1.0f),
        new Vector3(1.0f, 0.1f, 1.3f),
        new Vector3(1.5f, 0.1f, 1.5f),
        new Vector3(2.0f, 0.1f, 2.0f)      // Goal
    };

    void Start()
    {
        SetupPath();
        SetupMarkers();

        Scenario1_Start();
    }

    void Update()
    {
        if (Input.GetKeyDown(KeyCode.Alpha1)) Scenario1_Start();
        if (Input.GetKeyDown(KeyCode.Alpha2)) Scenario2_Midway();
        if (Input.GetKeyDown(KeyCode.Alpha3)) Scenario3_Approach();
        if (Input.GetKeyDown(KeyCode.Alpha4)) Scenario4_GoalReached();

        if (Input.GetKeyDown(KeyCode.F12))
        {
            TakeScreenshot();
        }
    }


    public void Scenario1_Start()
    {
        Debug.Log("=== SCENARIO 1: Start (t=0s) ===");

        robot.position = waypoints[0];
        robot.rotation = Quaternion.Euler(0, 45, 0);

        pathRenderer.startColor = Color.green;
        pathRenderer.endColor = Color.green;
        pathRenderer.positionCount = waypoints.Length;
        pathRenderer.SetPositions(waypoints);

        UpdateUI(
            status: "PLANNING COMPLETE",
            time: 0.0f,
            waypoint: 1,
            totalWaypoints: 13,
            distance: 4.82f,
            speed: 0.00f,
            statusColor: colorPlanning
        );

        algorithmText.text = "<b>Algorithm:</b> A* (Manhattan)\n<b>Planning time:</b> 8.3 ms\n<b>Nodes explored:</b> 187\n<b>Path length:</b> 4.82 m";
    }

    public void Scenario2_Midway()
    {
        Debug.Log("=== SCENARIO 2: Midway (t=4.8s) ===");

        robot.position = new Vector3(0.23f, 0.0f, 0.15f);
        robot.rotation = Quaternion.Euler(0, 45, 0);

        UpdatePathProgress(4); // 4  8 waypoints 

        UpdateUI(
            status: "FOLLOWING PATH",
            time: 4.8f,
            waypoint: 7,
            totalWaypoints: 13,
            distance: 2.41f,
            speed: 0.50f,
            statusColor: colorFollowing
        );

        algorithmText.text = "<b>Algorithm:</b> A* (Manhattan)\n<b>Current waypoint:</b> 7/13\n<b>Progress:</b> 50%\n<b>Avg speed:</b> 0.50 m/s";
    }

    public void Scenario3_Approach()
    {
        Debug.Log("=== SCENARIO 3: Approach (t=8.5s) ===");

        robot.position = new Vector3(1.89f, 0.0f, 1.87f);
        robot.rotation = Quaternion.Euler(0, 45, 0);

        UpdatePathProgress(7);

        UpdateUI(
            status: "SLOWDOWN ACTIVE ",
            time: 8.5f,
            waypoint: 12,
            totalWaypoints: 13,
            distance: 0.18f,
            speed: 0.15f,
            statusColor: colorSlowdown
        );

        algorithmText.text = "<b>Algorithm:</b> A* (Manhattan)\n<b>Current waypoint:</b> 12/13\n<b>Progress:</b> 96%\n<b>Slowdown:</b> 0.50  0.15 m/s";
    }

    public void Scenario4_GoalReached()
    {
        Debug.Log("=== SCENARIO 4: Goal Reached (t=9.6s) ===");

        robot.position = waypoints[waypoints.Length - 1];
        robot.rotation = Quaternion.Euler(0, 45, 0);

        pathRenderer.startColor = Color.blue;
        pathRenderer.endColor = Color.blue;

        UpdateUI(
            status: " GOAL REACHED",
            time: 9.6f,
            waypoint: 13,
            totalWaypoints: 13,
            distance: 0.032f,
            speed: 0.00f,
            statusColor: colorGoalReached
        );

        algorithmText.text = "<b>Navigation:</b> SUCCESS\n<b>Final error:</b> 3.2 cm\n<b>Execution time:</b> 9.6 s\n<b>Success rate:</b> 100%";
    }


    void UpdateUI(string status, float time, int waypoint, int totalWaypoints, float distance, float speed, Color statusColor)
    {
        statusText.text = $"<b>{status}</b>";
        statusBackground.color = statusColor;

        metricsText.text =
            $"<b>Time:</b> {time:F1} s\n" +
            $"<b>Waypoint:</b> {waypoint}/{totalWaypoints}\n" +
            $"<b>Distance to goal:</b> {distance:F2} m\n" +
            $"<b>Current speed:</b> {speed:F2} m/s";
    }

    void UpdatePathProgress(int completedWaypoints)
    {

        Gradient gradient = new Gradient();
        gradient.SetKeys(
            new GradientColorKey[] {
                new GradientColorKey(Color.blue, 0.0f),
                new GradientColorKey(Color.blue, (float)completedWaypoints / waypoints.Length),
                new GradientColorKey(Color.green, (float)completedWaypoints / waypoints.Length + 0.01f),
                new GradientColorKey(Color.green, 1.0f)
            },
            new GradientAlphaKey[] {
                new GradientAlphaKey(1.0f, 0.0f),
                new GradientAlphaKey(1.0f, 1.0f)
            }
        );

        pathRenderer.colorGradient = gradient;
    }

    void SetupPath()
    {
        if (pathRenderer == null)
        {
            GameObject pathObj = new GameObject("NavigationPath");
            pathRenderer = pathObj.AddComponent<LineRenderer>();
        }

        pathRenderer.positionCount = waypoints.Length;
        pathRenderer.SetPositions(waypoints);
        pathRenderer.startWidth = 0.1f;
        pathRenderer.endWidth = 0.1f;
        pathRenderer.material = new Material(Shader.Find("Sprites/Default"));
        pathRenderer.startColor = Color.green;
        pathRenderer.endColor = Color.green;
    }

    void SetupMarkers()
    {
        if (startMarker != null)
        {
            startMarker.position = waypoints[0];
            startMarker.GetComponent<Renderer>().material.color = Color.yellow;
        }

        if (goalMarker != null)
        {
            goalMarker.position = waypoints[waypoints.Length - 1];
            goalMarker.GetComponent<Renderer>().material.color = new Color(0.55f, 0f, 1f); // 
        }
    }

    void TakeScreenshot()
    {
        string filename = $"Screenshot_{System.DateTime.Now:yyyyMMdd_HHmmss}.png";
        ScreenCapture.CaptureScreenshot(filename, 2); // 2x supersize
        Debug.Log($"[SCREENSHOT] Saved: {filename}");
    }
}
