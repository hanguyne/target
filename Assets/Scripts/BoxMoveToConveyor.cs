using UnityEngine;

[RequireComponent(typeof(Rigidbody2D))]
[RequireComponent(typeof(Collider2D))]
public class BoxMoveToConveyor : MonoBehaviour
{
    [Header("Move straight to conveyor")]
    public float moveSpeed = 3f;
    public Vector2 approachDirection = Vector2.up;

    Rigidbody2D rb;

    bool movingToConveyor = false;
    bool snappedToConveyor = false;

    // gate sẽ dùng flag này
    public bool CapturedByGate { get; private set; }

    void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        rb.bodyType = RigidbodyType2D.Dynamic;
        rb.gravityScale = 0f;
        rb.interpolation = RigidbodyInterpolation2D.Interpolate;
    }

    void Update()
    {
        if (Input.GetMouseButtonDown(0))
        {
            movingToConveyor = true;
        }
    }

    void FixedUpdate()
    {
        // Nếu đã bị gate giữ thì KHÔNG tự điều khiển nữa
        if (CapturedByGate)
            return;

        // Nếu đã lên conveyor thì để conveyor điều khiển
        if (snappedToConveyor)
            return;

        if (movingToConveyor)
        {
            Vector2 dir = approachDirection.normalized;
            rb.linearVelocity = dir * moveSpeed;
        }
        else
        {
            rb.linearVelocity = Vector2.zero;
        }
    }

    public void SnapToConveyor()
    {
        snappedToConveyor = true;
        movingToConveyor = false;
    }

    // Gate gọi hàm này khi bắt được
    public void CaptureByGate()
    {
        CapturedByGate = true;
        snappedToConveyor = false;
        movingToConveyor = false;
        rb.linearVelocity = Vector2.zero;
    }
}
