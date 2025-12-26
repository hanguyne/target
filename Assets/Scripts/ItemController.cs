using UnityEngine;
using UnityEngine.Splines;
using UnityEngine.EventSystems; // Để nhận diện cú chạm

public class ItemController : MonoBehaviour, IPointerDownHandler
{
    [Header("Cấu hình Track")]
    public SplineContainer targetTrack; // Kéo Track vào đây
    public float trackSpeed = 5f;       // Tốc độ chạy trên track
    
    [Header("Cấu hình Bắn lên")]
    public float launchSpeed = 10f;     // Tốc độ bay từ Queue lên Track
    
    // Trạng thái của vật thể
    private enum State { InQueue, MovingToTrack, OnTrack }
    private State currentState = State.InQueue;

    // Biến nội bộ để tính toán Spline
    private float progress = 0f;
    private float splineLength;
    private Vector3 targetJoinPoint; // Điểm bắt đầu trên track

    void Start()
    {
        if (targetTrack != null)
        {
            splineLength = targetTrack.CalculateLength();
            // Tính trước điểm đầu tiên của track (Progress = 0)
            targetJoinPoint = targetTrack.EvaluatePosition(0f);
        }
    }

    // 1. Xử lý sự kiện CHẠM (Input)
    public void OnPointerDown(PointerEventData eventData)
    {
        // Chỉ kích hoạt khi đang nằm ngoan ngoãn trong Queue
        if (currentState == State.InQueue)
        {
            LaunchItem();
        }
    }

    // Hàm kích hoạt bắn item
    void LaunchItem()
    {
        currentState = State.MovingToTrack;
        // Ở đây có thể thêm code play âm thanh "Bắn" hoặc hiệu ứng
    }

    void Update()
    {
        switch (currentState)
        {
            case State.MovingToTrack:
                HandleMoveToTrack();
                break;
            case State.OnTrack:
                HandleMoveOnSpline();
                break;
            default:
                break; // InQueue thì không làm gì cả
        }
    }

    // Logic 1: Di chuyển thẳng từ vị trí hiện tại đến đầu track
    void HandleMoveToTrack()
    {
        // Di chuyển vị trí hiện tại về phía điểm bắt đầu của track
        transform.position = Vector3.MoveTowards(transform.position, targetJoinPoint, launchSpeed * Time.deltaTime);

        // Kiểm tra xem đã đến nơi chưa (khoảng cách cực nhỏ)
        if (Vector3.Distance(transform.position, targetJoinPoint) < 0.01f)
        {
            // Đã đến nơi -> Chuyển sang logic chạy Spline
            currentState = State.OnTrack;
            progress = 0f; // Reset về đầu đường
        }
    }

    // Logic 2: Chạy dọc theo Spline (Code cũ của bạn)
    void HandleMoveOnSpline()
    {
        if (splineLength > 0)
        {
            progress += (trackSpeed * Time.deltaTime) / splineLength;
        }

        if (progress > 1f) progress = 1f; // Hoặc -= 1f nếu muốn lặp lại

        // Cập nhật vị trí bám theo Spline
        Vector3 position = targetTrack.EvaluatePosition(progress);
        Vector3 tangent = targetTrack.EvaluateTangent(progress);
        Vector3 upVector = targetTrack.EvaluateUpVector(progress);

        transform.position = position;

        // Xoay theo hướng đường đi
        if (tangent != Vector3.zero)
        {
            transform.rotation = Quaternion.LookRotation(tangent, upVector);
        }
    }
}