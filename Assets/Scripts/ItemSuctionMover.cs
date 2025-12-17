using UnityEngine;
using System.Collections; 

public class ItemSuctionMover : MonoBehaviour
{
    [Tooltip("Độ cao tối đa Item sẽ nhảy lên khỏi mặt đất (tại điểm giữa)")]
    public float arcHeight = 1.5f; 
    // LƯU Ý: Không cần định nghĩa suctionDuration ở đây, vì nó được truyền từ GateCapture
    
    // Hàm này được gọi từ GateCapture để bắt đầu quá trình hút
    public void StartSuctionMovement(Vector3 targetPosition, float duration) 
    {
        // 1. NGẮT KẾT NỐI SPLINE (BẮT BUỘC)
        var splineMover = GetComponent<AutoTrackGenerator>(); // <-- KIỂM TRA TÊN SCRIPT SPLINE CỦA BẠN
        if (splineMover != null)
        {
            splineMover.enabled = false; 
        }
        
        // [TÙY CHỌN] TẮT Kinematic
        Rigidbody rb = GetComponent<Rigidbody>();
        if (rb != null)
        {
            rb.isKinematic = false;
            rb.linearVelocity = Vector3.zero;
        }

        // 2. Bắt đầu Coroutine Jump-and-Fall trên chính Item
        StartCoroutine(JumpAndFallCoroutine(targetPosition, duration)); 
    }

    // COROUTINE MỚI: Xử lý chuyển động nhảy lên và rơi xuống (Arc/Parabolic)
    IEnumerator JumpAndFallCoroutine(Vector3 targetPosition, float duration)
    {
        float timer = 0f;
        Vector3 startPosition = transform.position;

        while (timer < duration)
        {
            if (this == null) yield break; 

            float t = timer / duration; // t chạy từ 0 đến 1

            // 1. Chuyển động Ngang (Đường thẳng từ A đến B)
            Vector3 currentPos = Vector3.Lerp(startPosition, targetPosition, t);

            // 2. Chuyển động Dọc (Parabola)
            // Tính toán độ cong Parabol (cao nhất tại t=0.5)
            float yOffset = 4 * arcHeight * t * (1 - t); 
            
            // 3. Áp dụng vị trí mới (Thêm độ cao yOffset vào vị trí hiện tại)
            transform.position = currentPos + new Vector3(0, yOffset, 0);

            timer += Time.deltaTime;
            yield return null; 
        }

        // Kết thúc: Đảm bảo item ở đúng vị trí cuối cùng và TỰ HỦY
        if (this != null)
        {
            transform.position = targetPosition;
            Destroy(gameObject);
        }
    }
}