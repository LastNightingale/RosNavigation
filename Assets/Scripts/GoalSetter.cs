using UnityEngine;

/// <summary>
///       
///    ROSBridge   /goal_pose
/// </summary>
public class GoalSetter : MonoBehaviour
{
    [Header("")]
    [SerializeField] private LayerMask groundLayer; // Layer   raycast
    [SerializeField] private GameObject goalMarkerPrefab; // Prefab   ()

    [Header("")]
    [SerializeField] private ROSBridgeWebSocket rosBridge;

    private GameObject currentGoalMarker; //   

    void Update()
    {
        if (Input.GetMouseButtonDown(0))
        {
            TrySetGoalFromMouseClick();
        }
    }

    /// <summary>
    ///       
    /// </summary>
    private void TrySetGoalFromMouseClick()
    {
        Ray ray = Camera.main.ScreenPointToRay(Input.mousePosition);
        RaycastHit hit;

        if (Physics.Raycast(ray, out hit, 1000f, groundLayer))
        {
            Vector3 goalUnity = hit.point;

            float goal_ros_x = goalUnity.z;
            float goal_ros_y = -goalUnity.x;

            Debug.Log($" Goal : Unity({goalUnity.x:F2}, {goalUnity.z:F2})  ROS({goal_ros_x:F2}, {goal_ros_y:F2})");

            SendGoalToNavigation(goal_ros_x, goal_ros_y);

            ShowGoalMarker(goalUnity);
        }
    }

    /// <summary>
    ///     ROSBridge
    /// </summary>
    private async void SendGoalToNavigation(float goal_x, float goal_y)
    {
        if (rosBridge == null)
        {
            Debug.LogWarning(" ROSBridge  !");
            return;
        }

        var goalMsg = new
        {
            header = new
            {
                stamp = new { sec = 0, nanosec = 0 },
                frame_id = "map"
            },
            pose = new
            {
                position = new { x = goal_x, y = goal_y, z = 0.0 },
                orientation = new { x = 0.0, y = 0.0, z = 0.0, w = 1.0 }
            }
        };

        await rosBridge.Publish("/goal_pose", "geometry_msgs/PoseStamped", goalMsg);
        Debug.Log($" Goal   /goal_pose: ({goal_x:F2}, {goal_y:F2})");
    }

    /// <summary>
    ///      
    /// </summary>
    private void ShowGoalMarker(Vector3 position)
    {
        if (currentGoalMarker != null)
        {
            Destroy(currentGoalMarker);
        }

        if (goalMarkerPrefab != null)
        {
            currentGoalMarker = Instantiate(goalMarkerPrefab, position, Quaternion.identity);
        }
        else
        {
            currentGoalMarker = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            currentGoalMarker.transform.position = position + Vector3.up * 0.5f; //   
            currentGoalMarker.transform.localScale = Vector3.one * 0.3f;

            var renderer = currentGoalMarker.GetComponent<Renderer>();
            renderer.material.color = Color.red;

            var collider = currentGoalMarker.GetComponent<Collider>();
            if (collider != null)
                Destroy(collider);

            currentGoalMarker.name = "GoalMarker";
        }
    }
}
