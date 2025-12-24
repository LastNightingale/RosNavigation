using UnityEngine;

/// <summary>
///     ( )
///   
/// </summary>
[RequireComponent(typeof(TrailRenderer))]
public class RobotTrail : MonoBehaviour
{
    [Header("Trail Settings")]
    [SerializeField] private float trailTime = 60f; //    ()
    [SerializeField] private float trailWidth = 0.15f; //  
    [SerializeField] private Color startColor = new Color(0, 0.5f, 1f, 1f); // 
    [SerializeField] private Color endColor = new Color(0, 1f, 0.5f, 1f);   // 

    private TrailRenderer trail;

    void Start()
    {
        SetupTrail();
    }

    void SetupTrail()
    {
        trail = GetComponent<TrailRenderer>();

        trail.time = trailTime;

        trail.startWidth = trailWidth;
        trail.endWidth = trailWidth * 0.5f;

        Gradient gradient = new Gradient();
        gradient.SetKeys(
            new GradientColorKey[] {
                new GradientColorKey(startColor, 0.0f),    //  - 
                new GradientColorKey(endColor, 1.0f)       //  - 
            },
            new GradientAlphaKey[] {
                new GradientAlphaKey(1.0f, 0.0f),
                new GradientAlphaKey(1.0f, 1.0f)
            }
        );
        trail.colorGradient = gradient;

        trail.material = new Material(Shader.Find("Sprites/Default"));
        trail.material.color = Color.white;

        trail.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        trail.receiveShadows = false;


        Debug.Log(" RobotTrail:  !");
    }

    /// <summary>
    ///  
    /// </summary>
    public void ClearTrail()
    {
        if (trail != null)
        {
            trail.Clear();
            Debug.Log(" Trail ");
        }
    }

    /// <summary>
    /// / 
    /// </summary>
    public void SetTrailEnabled(bool enabled)
    {
        if (trail != null)
        {
            trail.emitting = enabled;
        }
    }
}
