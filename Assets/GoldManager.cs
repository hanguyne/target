using UnityEngine;
using TMPro;

public class GoldManager : MonoBehaviour
{
    public static GoldManager Instance;

    [Header("UI Reference")]
    public TextMeshProUGUI totalGoldText; 
    private int _currentGold = 0;

    // Thuộc tính để các script khác có thể xem số vàng hiện tại
    public int CurrentGold => _currentGold;

    void Awake()
    {
        Instance = this;
    }

    // Hàm cộng vàng (giữ nguyên)
    public void AddGold(int amount)
    {
        _currentGold += amount;
        UpdateUI();
        Debug.Log($"<color=yellow>GOLD: +{amount} | Tổng: {_currentGold}</color>");
    }

    // --- HÀM MỚI: TRỪ VÀNG ---
    public bool SpendGold(int amount)
    {
        if (_currentGold >= amount)
        {
            _currentGold -= amount;
            UpdateUI();
            Debug.Log($"<color=red>GOLD: -{amount} | Còn lại: {_currentGold}</color>");
            return true; // Trừ tiền thành công
        }
        else
        {
            Debug.LogWarning("Không đủ vàng để thực hiện giao dịch!");
            return false; // Không đủ tiền
        }
    }

    void UpdateUI()
    {
        if (totalGoldText != null)
        {
            totalGoldText.text = "Gold: " + _currentGold.ToString();
        }
    }
}