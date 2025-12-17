using UnityEngine;
using System.Collections.Generic;
using System.Collections;
using TMPro;

[System.Serializable]
public struct GateConfiguration
{
    [Tooltip("Prefab của Gate (Gate_Red, Gate_Yellow,...)")]
    public GameObject gatePrefab;
    
    [Tooltip("Số lượng Item cần thu thập cho Gate này")]
    public int requiredAmount;
}
public class GateManager : MonoBehaviour
{
    // Trong GateManager.cs
    [Header("Preview Settings")]
    [Tooltip("Danh sách Prefab Preview (MỜ/TRONG SUỐT) theo cùng thứ tự.")]
    public List<GameObject> previewGatePrefabsInOrder; 
    
    // BIẾN BẠN CẦN: Lưu trữ tham chiếu đến Preview hiện tại đang được hiển thị
    private GameObject currentActivePreview = null;
    [Header("Next Gate Preview Settings")]
    [Tooltip("Khoảng cách lùi về sau của Next Preview so với Gate Active")]                                                 
    public Vector3 nextPreviewLocalOffset = new Vector3(0, 0, -10f); // Giá trị mặc định: lùi 10 đơn vị theo trục Z Local.

// ... (Giữ nguyên: currentActivePreview, previewGatePrefabsInOrder) ...
    [Header("Level Configuration")]
    [Tooltip("Cấu hình Level (Prefab + Required Amount)")]
    public List<GateConfiguration> gateConfigsInOrder; // <<< Dùng Struct mới này
    
    // Đặt tên biến thành Index của Gate hiện tại đang được xử lý
    private int currentGateIndex = 0; 
    [Tooltip("Tham chiếu đến Gate đang hoạt động và thu thập Item")]
    public GameObject currentActiveGate = null;
    // Vị trí cố định nơi Gate đầu tiên sẽ xuất hiện
    public Transform spawnPoint; 
    [Header("UI Display Settings")]
    [Tooltip("Text Component trên Canvas dùng để hiển thị số lượng Gate")]
    public TextMeshProUGUI gateCounterText; 
    
    [Tooltip("Offset (độ lệch) để căn chỉnh vị trí Text so với Gate (Screen Space)")]
    public Vector3 positionOffset3D = new Vector3(0f, 1f, -1.5f); 

    // --- Logic Quản lý Gate ---

    [Header("Gate Sequence Management")]
    [Tooltip("Transform của Gate đang hoạt động hiện tại (đối tượng 3D trong scene)")]
    public Transform currentActiveGateTransform; 

    private int _gatesRemaining = 0;

    // Trong GateManager.cs

    [Header("Transition Settings")]
    [Tooltip("Thời gian Preview di chuyển từ vị trí lùi về vị trí Gate Active cũ")]
    public float previewMoveDuration = 0.2f; // Ví dụ: 0.2 giây                                                                                     

    void Start()
    {
        // Khởi tạo Gate đầu tiên (Index 0)
        InitializeLevel(); 
    }

    void InitializeLevel()
    {
        // Sinh Gate Index 0
        SpawnGate(currentGateIndex, spawnPoint.position, spawnPoint.rotation);
        _gatesRemaining = gateConfigsInOrder.Count; // Lấy tổng số Gate từ cấu hình
        UpdateGateCounterUI();
    }
    
    // Hàm chung để sinh ra một Gate cụ thể tại một vị trí
    // Trong GateManager.cs

// Sửa đổi tham số đầu vào
    void SpawnGate(int index, Vector3 spawnPosition, Quaternion spawnRotation)
    {
        if (index < gateConfigsInOrder.Count)
        {
            // 1. LẤY THÔNG TIN TỪ STRUCT
            GateConfiguration config = gateConfigsInOrder[index]; 
            
            // 2. SINH GATE CHÍNH
            GameObject newGate = Instantiate(config.gatePrefab, spawnPosition, spawnRotation);
            
            // 3. THIẾT LẬP MANAGER VÀ REQUIRED AMOUNT
            GateCapture gateCapture = newGate.GetComponentInChildren<GateCapture>();
            if (gateCapture != null)
            {
                gateCapture.manager = this;
                // DÒNG QUAN TRỌNG: Gán requiredAmount từ Manager vào GateCapture
                gateCapture.InitializeGate(config.requiredAmount); 
            }

            currentActiveGate = newGate;
            currentActiveGateTransform = newGate.transform; // <--- THÊM DÒNG NÀY
            Debug.Log($"Gate Index {index} (ACTIVE) ĐÃ XUẤT HIỆN. Required: {config.requiredAmount}");
            
            // 4. Sinh Preview của Gate tiếp theo (Giữ nguyên)
            SpawnNextGatePreview(spawnPosition, spawnRotation); 
        }
        else
        {
            Debug.Log("LEVEL HOÀN THÀNH!");
        }
    }
    // HÀM MỚI: Sinh Preview Gate (Index + 1)
    private void SpawnNextGatePreview(Vector3 currentGatePosition, Quaternion currentGateRotation)
    {
        // Index của Gate sẽ xuất hiện sau Gate Active hiện tại
        int nextPreviewIndex = currentGateIndex + 1; 

        // Hủy Preview cũ nếu có (chỉ cần nếu lỗi)
        if (currentActivePreview != null)
        {
            Destroy(currentActivePreview);
            currentActivePreview = null;
        }

        if (nextPreviewIndex < previewGatePrefabsInOrder.Count)
        {
            GameObject nextPreviewPrefab = previewGatePrefabsInOrder[nextPreviewIndex];
            
            
            
            // 2. Tính toán Vị trí Preview
            Vector3 previewPosition = currentGatePosition + (currentGateRotation * nextPreviewLocalOffset);            
            // TẠO PREVIEW
            currentActivePreview = Instantiate(
                nextPreviewPrefab, 
                previewPosition, 
                currentGateRotation
            );
            
            Debug.Log($"Preview Gate Index {nextPreviewIndex} (NEXT) ĐÃ XUẤT HIỆN.");
        }
    }

    // HÀM ĐƯỢC GỌI TỪ GateCapture (khi Gate cũ hoàn thành)
    // Trong GateManager.cs

// Trong GateManager.cs
// Trong GateManager.cs

    IEnumerator MovePreviewToActiveGate(Vector3 targetPosition, Quaternion targetRotation)
    {
        // Kiểm tra an toàn trước khi chạy
        if (currentActivePreview == null)
        {
            // Nếu Preview bị hủy giữa chừng, gọi SpawnGate ngay lập tức
            SpawnGate(currentGateIndex, targetPosition, targetRotation);
            yield break; 
        }

        float timer = 0f;
        Vector3 startPosition = currentActivePreview.transform.position;
        
        // THAY ĐỔI: Tắt tất cả các script và Collider trên Preview trong khi di chuyển 
        // để đảm bảo Item không bị hút nhầm
        // (Tùy chọn, nếu cần)

        while (timer < previewMoveDuration)
        {
            if (currentActivePreview == null) yield break; 
            
            float t = timer / previewMoveDuration; 
            
            // Dùng Ease Out để chuyển động mượt mà hơn
            t = 1 - Mathf.Pow(1 - t, 2); 
            
            // Di chuyển và Xoay Preview bằng Lerp
            currentActivePreview.transform.position = Vector3.Lerp(startPosition, targetPosition, t);
            currentActivePreview.transform.rotation = Quaternion.Lerp(currentActivePreview.transform.rotation, targetRotation, t);
            
            timer += Time.deltaTime;
            yield return null; 
        }

        // 1. KẾT THÚC: Đảm bảo Preview ở đúng vị trí cuối cùng
        if (currentActivePreview != null)
        {
            currentActivePreview.transform.position = targetPosition;
            currentActivePreview.transform.rotation = targetRotation;
            
            // 2. PHÁ HỦY PREVIEW (Đã hoàn thành nhiệm vụ làm vật di chuyển)
            Destroy(currentActivePreview);
            currentActivePreview = null;
        }
        
        // 3. SINH GATE ACTIVE MỚI TẠI ĐÓ
        // Sử dụng currentGateIndex (đã được tăng lên 1 trong ActivateNextGate)
        SpawnGate(currentGateIndex, targetPosition, targetRotation);
    }
public void ActivateNextGate(Vector3 gateOldPosition, Quaternion gateOldRotation)
{
    DecreaseGateCount(); // <--- ĐẶT Ở ĐÂY
    // 1. Tăng Index để chuyển sang Gate tiếp theo
    currentGateIndex++; 
    
    // 2. Hủy Preview hiện tại (cái đang đứng ở vị trí lùi)
    if (currentActivePreview != null)
    {
        // Hủy Preview, KHÔNG sử dụng vị trí của nó nữa
        StartCoroutine(MovePreviewToActiveGate(gateOldPosition, gateOldRotation));
    }

    // 3. Vị trí và Góc xoay để sinh Gate Active MỚI
    // Luôn ưu tiên vị trí của Gate Active VỪA hoàn thành (gateOldPosition)
    Vector3 finalSpawnPosition = gateOldPosition; 
    Quaternion finalSpawnRotation = gateOldRotation;
    
    // 4. Sinh Gate Chính (Gate Index Mới)
    // Gate Active MỚI sẽ xuất hiện chính xác tại vị trí mà Gate Active CŨ vừa biến mất.
    SpawnGate(currentGateIndex, finalSpawnPosition, finalSpawnRotation);
}
public void InitializeGateSequence(int totalGates)
    {
        _gatesRemaining = totalGates;
        UpdateGateCounterUI();
        
        // (Bạn có thể thêm logic để xác định currentActiveGateTransform ban đầu ở đây)
    }

    // --- Cập nhật Số lượng Gate ---

    // Gọi phương thức này mỗi khi một Gate thuộc sự quản lý của Manager này bị phá hủy/biến mất
    public void DecreaseGateCount()
    {
        _gatesRemaining--;
        UpdateGateCounterUI();

        // 💡 Lưu ý: Cần thêm logic để cập nhật 'currentActiveGateTransform' sang Gate tiếp theo.
        // Ví dụ: currentActiveGateTransform = nextGate.transform;
    }

    private void UpdateGateCounterUI()
    {
        if (gateCounterText != null)
        {
            gateCounterText.text = _gatesRemaining.ToString();
            
            // Nếu không còn Gate nào, có thể ẩn Text đi
            if (_gatesRemaining <= 0)
            {
                gateCounterText.gameObject.SetActive(false);
            }
            else
            {
                gateCounterText.gameObject.SetActive(true);
            }
        }
    }
    void Update()
    {
        // Cập nhật vị trí UI mỗi frame để nó đi theo Gate
        if (currentActiveGateTransform != null && gateCounterText != null && Camera.main != null)
        {
            // ... Logic chuyển đổi tọa độ và áp dụng positionOffset ...
            Vector3 gatePos = currentActiveGateTransform.position;
            Vector3 targetPos = gatePos + positionOffset3D;
            gateCounterText.rectTransform.position = targetPos;
            
            
        }
    }
}