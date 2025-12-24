using UnityEngine;

/// <summary>
/// Automatic robot movement for testing SLAM
/// </summary>
public class AutoMove : MonoBehaviour
{
    [SerializeField] private bool enableAutoMove = false;
    [SerializeField] private float moveSpeed = 1.0f;
    [SerializeField] private float turnSpeed = 30f;
    [SerializeField] private KeyCode toggleKey = KeyCode.T;
    [SerializeField] private MovementPattern pattern = MovementPattern.Circle;

    private Rigidbody rb;

    public enum MovementPattern
    {
        Circle,        //   
        Square,        //  
        Forward        //  
    }

    void Start()
    {
        rb = GetComponent<Rigidbody>();
        if (rb == null)
        {
            Debug.LogError("AutoMove: Rigidbody  !");
        }
    }

    void Update()
    {
        if (Input.GetKeyDown(toggleKey))
        {
            enableAutoMove = !enableAutoMove;
            Debug.Log($"AutoMove: {(enableAutoMove ? "" : "")}");
        }
    }

    void FixedUpdate()
    {
        if (!enableAutoMove || rb == null) return;

        switch (pattern)
        {
            case MovementPattern.Circle:
                MoveCircle();
                break;
            case MovementPattern.Square:
                MoveSquare();
                break;
            case MovementPattern.Forward:
                MoveForward();
                break;
        }
    }

    void MoveCircle()
    {
        Vector3 forward = transform.forward * moveSpeed;
        rb.linearVelocity = new Vector3(forward.x, rb.linearVelocity.y, forward.z);
        rb.angularVelocity = new Vector3(0, turnSpeed * Mathf.Deg2Rad, 0);
    }

    void MoveSquare()
    {
        Vector3 forward = transform.forward * moveSpeed;
        rb.linearVelocity = new Vector3(forward.x, rb.linearVelocity.y, forward.z);

        if (Time.time % 8f < 2f)
            rb.angularVelocity = new Vector3(0, turnSpeed * Mathf.Deg2Rad, 0);
        else
            rb.angularVelocity = Vector3.zero;
    }

    void MoveForward()
    {
        Vector3 forward = transform.forward * moveSpeed;
        rb.linearVelocity = new Vector3(forward.x, rb.linearVelocity.y, forward.z);
        rb.angularVelocity = Vector3.zero;
    }



}
