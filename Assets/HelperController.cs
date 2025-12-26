using UnityEngine;
using TMPro; // Bắt buộc phải có để dùng TextMeshPro

public class HelperController : MonoBehaviour
{
    private bool _isChoosingGate = false;
    
    [Header("UI Settings")]
    public TextMeshProUGUI goldText; 

    [Header("Game Data")]
    private static int _totalGold = 0; 

    void Awake()
    {
        // TỰ ĐỘNG TÌM KIẾM NẾU CHƯA GÁN TRONG INSPECTOR
        if (goldText == null)
        {
            // Tìm object nào có tên là "GoldText" hoặc có component TMP
            goldText = GameObject.Find("GoldText")?.GetComponent<TextMeshProUGUI>();
            
            if (goldText == null)
                goldText = FindObjectOfType<TextMeshProUGUI>();
        }
    }

    void Start()
    {
        UpdateGoldUI();
    }

    public void OnClickHelperButton()
    {
        _isChoosingGate = true;
        Debug.Log("Helper đã sẵn sàng. Hãy chạm vào một Gate trên mặt sàn (XZ).");
    }

    void Update()
    {
        if (_isChoosingGate && Input.GetMouseButtonDown(0))
        {
            IdentifyGate();
        }
    }

    void IdentifyGate()
    {
        Ray ray = Camera.main.ScreenPointToRay(Input.mousePosition);
        if (Physics.Raycast(ray, out RaycastHit hit))
        {
            // Kiểm tra Collider của Gate
            GateCapture gate = hit.collider.GetComponentInParent<GateCapture>();
            if (gate != null)
            {
                _isChoosingGate = false;
                ExecuteExtraction(gate);
            }
        }
    }

    void ExecuteExtraction(GateCapture gateCapture)
    {
        var queues = QueueManager.AllInstances;
        if (queues == null || queues.Count == 0) return;

        int remaining = gateCapture.requiredAmount;
        string targetTag = gateCapture.targetItemTag;
        
        // Suy luận tên item dựa trên tên Gate (Ví dụ: Gate_Apple -> Item_Apple)
        string gateName = gateCapture.gameObject.name.Replace("(Clone)", "").Trim();
        string inferredItemKey = gateName.Replace("Gate_", "Item_");

        foreach (var q in queues)
        {
            if (remaining <= 0) break;
            
            for (int i = 0; i < q.GetItemsCount(); i++)
            {
                if (remaining <= 0) break;

                var item = q.GetItemAt(i);
                if (item == null) continue;

                if (IsMatch(item.gameObject, targetTag, inferredItemKey))
                {
                    q.RemoveItemImmediate(item); 
                    
                    // CỘNG 1 VÀNG KHI CÓ 1 ITEM NHẢY VÀO GATE
                    AddGold(1);
                    
                    remaining--;
                    i--; // Giữ index vì danh sách trong Queue bị co lại
                }
            }
        }

        gateCapture.requiredAmount = remaining;
        gateCapture.UpdateRequiredAmountUI();

        if (remaining <= 0)
        {
            // CỘNG 50 VÀNG KHI GATE BIẾN MẤT
            AddGold(50);
            FinishGate(gateCapture);
        }
    }

    void AddGold(int amount)
    {
        _totalGold += amount;
        UpdateGoldUI();
        // In ra Console để kiểm tra chắc chắn code có chạy hay không
        Debug.Log($"<color=yellow>GOLD UPDATED: +{amount} | Tổng: {_totalGold}</color>");
    }

    void UpdateGoldUI()
    {
        if (goldText != null)
        {
            goldText.text = "Gold: " + _totalGold.ToString();
            // Ép UI cập nhật ngay lập tức
            goldText.SetAllDirty();
        }
    }

    bool IsMatch(GameObject item, string tag, string key)
    {
        if (!string.IsNullOrEmpty(tag) && item.CompareTag(tag)) return true;
        return item.name.Replace("(Clone)", "").Trim() == key;
    }

    void FinishGate(GateCapture gate)
    {
        Transform root = gate.transform.parent != null ? gate.transform.parent : gate.transform;
        if (gate.manager != null) gate.manager.ActivateNextGate(root.position, root.rotation);
        Destroy(root.gameObject);
    }
}