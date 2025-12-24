using UnityEngine;

/// <summary>
/// Debugger  OccupancyGridMapper -     
/// </summary>
public class MapDebugger : MonoBehaviour
{
    [Header("Settings")]
    [SerializeField] private float scanHeight = 0.5f;
    [SerializeField] private float checkRadius = 0.02f;
    [SerializeField] private LayerMask obstacleLayer = -1;
    [SerializeField] private Vector3 testPosition = new Vector3(0, 0.5f, 0);

    void OnDrawGizmos()
    {
        Collider[] allColliders = FindObjectsOfType<Collider>();

        int obstacleCount = 0;
        int otherCount = 0;

        foreach (var col in allColliders)
        {
            int layer = col.gameObject.layer;
            bool isInMask = ((1 << layer) & obstacleLayer) != 0;

            if (isInMask)
            {
                Gizmos.color = Color.green;
                obstacleCount++;
            }
            else
            {
                Gizmos.color = Color.red;
                otherCount++;
            }

            Gizmos.DrawWireCube(col.bounds.center, col.bounds.size);

            Vector3 labelPos = col.bounds.center + Vector3.up * (col.bounds.size.y / 2f + 0.2f);

            #if UNITY_EDITOR
            UnityEditor.Handles.Label(labelPos,
                $"Layer: {LayerMask.LayerToName(layer)}\n" +
                $"InMask: {isInMask}\n" +
                $"Tag: {col.gameObject.tag}");
            #endif
        }

        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(testPosition, checkRadius);

        bool hit = Physics.CheckSphere(testPosition, checkRadius, obstacleLayer);
        Gizmos.color = hit ? Color.red : Color.green;
        Gizmos.DrawSphere(testPosition, checkRadius * 0.5f);

        #if UNITY_EDITOR
        UnityEditor.Handles.Label(testPosition + Vector3.up * 0.5f,
            $"TEST CheckSphere:\n" +
            $"Hit: {hit}\n" +
            $"Position: {testPosition}\n" +
            $"Radius: {checkRadius}\n" +
            $"Total Colliders: {allColliders.Length}\n" +
            $"In Mask: {obstacleCount}\n" +
            $"Not in Mask: {otherCount}\n" +
            $"LayerMask value: {obstacleLayer.value}");
        #endif
    }

    void OnGUI()
    {
        GUILayout.BeginArea(new Rect(Screen.width - 320, 10, 310, 300));
        GUI.Box(new Rect(0, 0, 310, 300), "");

        GUILayout.Label("=== MAP DEBUGGER ===");

        Collider[] allColliders = FindObjectsOfType<Collider>();
        int inMask = 0;

        foreach (var col in allColliders)
        {
            if (((1 << col.gameObject.layer) & obstacleLayer) != 0)
                inMask++;
        }

        GUILayout.Label($"Total Colliders: {allColliders.Length}");
        GUILayout.Label($"In ObstacleLayer: {inMask}");
        GUILayout.Label($"Not in Mask: {allColliders.Length - inMask}");
        GUILayout.Space(10);

        GUILayout.Label($"LayerMask: {obstacleLayer.value}");
        GUILayout.Label($"Scan Height: {scanHeight}");
        GUILayout.Label($"Check Radius: {checkRadius}");
        GUILayout.Space(10);

        bool hit = Physics.CheckSphere(testPosition, checkRadius, obstacleLayer);
        GUILayout.Label($"Test CheckSphere: {(hit ? "HIT" : "MISS")}");

        if (GUILayout.Button("List All Layers"))
        {
            for (int i = 0; i < 32; i++)
            {
                string layerName = LayerMask.LayerToName(i);
                if (!string.IsNullOrEmpty(layerName))
                {
                    Debug.Log($"Layer {i}: {layerName}");
                }
            }
        }

        if (GUILayout.Button("List All Colliders"))
        {
            foreach (var col in allColliders)
            {
                int layer = col.gameObject.layer;
                bool isInMask = ((1 << layer) & obstacleLayer) != 0;

                Debug.Log($"Collider: {col.name}, " +
                         $"Layer: {layer} ({LayerMask.LayerToName(layer)}), " +
                         $"InMask: {isInMask}, " +
                         $"Pos: {col.transform.position}");
            }
        }

        GUILayout.EndArea();
    }
}
