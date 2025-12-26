using UnityEngine;
using System.Collections; // Cần thiết cho Coroutine
using System.Collections.Generic;
using TMPro;

public class GateCapture : MonoBehaviour
{
    [Header("UI References")]
    [Tooltip("Text Component hiển thị số lượng Item cần hút")]
    public TextMeshProUGUI requiredAmountText; // Sử dụng TextMeshProUGUI
    [Header("Core Settings")]
    public GateManager manager;              // Tham chiếu đến Manager
    public int requiredAmount;          // Số lượng Item cần hút
    public string targetItemTag = "Red";     // Tag của Item cần hút
    public Transform gateCenter;             // Vị trí Item sẽ nhảy vào
    
    [Header("Timing and Suction")]
    public float suctionDuration = 0.5f;     // Thời gian Item nhảy (đã tăng để làm chậm)
    public float gateSwitchDelay = 0.5f;     // Thời gian chờ trước khi Gate mới xuất hiện
    // Trong GateCapture.cs



    // Trong GateCapture.cs

    void Start()
    {
        // Nếu bạn quên gán trong Inspector, code sẽ tự tìm kiếm trong các con
        if (requiredAmountText == null)
        {
            requiredAmountText = GetComponentInChildren<TextMeshProUGUI>(); 
            if (requiredAmountText == null)
            {
                Debug.LogError("Không tìm thấy TextMeshProUGUI trong Prefab Gate.");
            }
        }
    }
    // Trong GateCapture.cs

    public void UpdateRequiredAmountUI()
    {
        if (requiredAmountText != null)
        {
            requiredAmountText.text = requiredAmount.ToString();
        }
    }

    // Hàm này được gọi từ GateManager để thiết lập thông số Level
    public void InitializeGate(int initialRequiredAmount)
    {
        this.requiredAmount = initialRequiredAmount;
        
        // Đảm bảo Text được hiển thị đúng ngay khi Gate xuất hiện
        UpdateRequiredAmountUI(); 
    }
    // ====================================================================
    // 1. LOGIC VA CHẠM (ENTRY POINT)
    // ====================================================================

    private void OnTriggerEnter(Collider other)
    {
        // Kiểm tra Tag và điều kiện còn Item cần hút
        if (other.CompareTag(targetItemTag) && requiredAmount > 0)
        {
            // Ra lệnh cho Item tự di chuyển (Jump/Fall)
            StartConsumption(other.gameObject); 
            
            // Giảm số lượng yêu cầu
            requiredAmount--;
            UpdateRequiredAmountUI();
            if (GoldManager.Instance != null) GoldManager.Instance.AddGold(1);
            // Kiểm tra điều kiện hoàn thành
            if (requiredAmount <= 0)
            {
                Debug.Log("Gate đã hút đủ! Kích hoạt sự kiện biến mất.");
                ActivateGateCompletionEvent();
            }
        }
    }

    // ====================================================================
    // 2. LOGIC RA LỆNH HÚT (CHUYỂN GIAO TRÁCH NHIỆM)
    // ====================================================================

    void StartConsumption(GameObject item)
    {
        // Lấy hoặc Thêm Component chịu trách nhiệm di chuyển Item
        ItemSuctionMover itemMover = item.GetComponent<ItemSuctionMover>();

        if (itemMover == null)
        {
            itemMover = item.AddComponent<ItemSuctionMover>(); 
        }
        
        // Ra lệnh cho Item tự di chuyển (Jump/Fall) và tự hủy sau khi hoàn tất.
        itemMover.StartSuctionMovement(gateCenter.position, suctionDuration);
    }

    // ====================================================================
    // 3. LOGIC HOÀN THÀNH GATE (DELAYED SEQUENCE)
    // ====================================================================

    // Hàm được gọi khi requiredAmount về 0
    void ActivateGateCompletionEvent()
    {
        // Luôn luôn gọi Coroutine để có Delay và tránh lỗi Race Condition
        StartCoroutine(CompletionSequenceCoroutine(transform.parent));
    }

    // Coroutine xử lý chuỗi sự kiện hoàn thành có độ trễ
    IEnumerator CompletionSequenceCoroutine(Transform gateRoot)
    {
        // 1. Phát hiệu ứng (VFX/SFX) có thể đặt tại đây
        
        // --- DELAY: Chờ Item cuối cùng kịp nhảy vào Gate ---
        yield return new WaitForSeconds(gateSwitchDelay); 
        
        if (gateRoot == null) yield break; 
        if (GoldManager.Instance != null) GoldManager.Instance.AddGold(50);

        // Lấy vị trí và góc xoay TRƯỚC KHI phá hủy
        Vector3 nextSpawnPosition = gateRoot.position;
        Quaternion nextSpawnRotation = gateRoot.rotation;

        // 2. Kích hoạt Gate tiếp theo (Gọi Manager)
        if (manager != null)
        {
            manager.ActivateNextGate(nextSpawnPosition, nextSpawnRotation);
        }

        // 3. Phá hủy Gate hiện tại
        Destroy(gateRoot.gameObject);
    }
}