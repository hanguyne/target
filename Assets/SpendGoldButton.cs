using UnityEngine;

public class SpendGoldButton : MonoBehaviour
{
    [Header("Cài đặt")]
    [Tooltip("Số lượng vàng sẽ bị trừ khi nhấn nút này")]
    public int amountToSpend = 10; 

    // Hàm này sẽ được gọi khi nhấn Button
    public void OnClickSpend()
    {
        if (GoldManager.Instance != null)
        {
            bool success = GoldManager.Instance.SpendGold(amountToSpend);
            
            if (success)
            {
                // Bạn có thể thêm hiệu ứng âm thanh hoặc VFX trừ tiền tại đây
                Debug.Log("Giao dịch thành công!");
            }
            else
            {
                // Thông báo cho người chơi là "Hết tiền rồi!"
                Debug.Log("Bạn không đủ tiền!");
            }
        }
    }
}