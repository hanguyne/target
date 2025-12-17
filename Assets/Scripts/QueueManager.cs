using UnityEngine;
using System.Collections.Generic;

public class QueueManager : MonoBehaviour
{
    [System.Serializable]
    public class ItemPackage
    {
        public string packageName = "Gói Hàng";
        public GameObject itemPrefab;
        public int quantityRows = 20; // Số lượng hàng của gói này
    }

    [Header("Cấu hình Hiển thị (Visual Limit)")]
    public int maxVisibleRows = 15;    // Giới hạn số hàng hiển thị trên queue
    
    [Header("Cấu hình Hàng Chờ")]
    public Transform queueOrigin; 
    public int itemsPerRow = 4;        
    public float laneSpacing = 1.0f;   
    public float rowSpacing = 1.5f;    
    
    [Header("Kho Hàng (Inventory)")]
    public List<ItemPackage> itemPackages = new List<ItemPackage>();
    
    // Quản lý gói hàng
    private int currentPackageIndex = 0;       
    private int rowsSpawnedInCurrentPackage = 0; 

    [Header("Vị trí & Hướng")]
    public float verticalOffset = 0.5f; 
    public Vector3 queueDirection = new Vector3(0, 0, -1); 

    [Header("Kết nối Track")]
    public TrackManager targetTrack;
    public float launchDuration = 0.8f; 
    public LayerMask clickLayer; 

    private List<GameItem> itemsInQueue = new List<GameItem>();

    void Start()
    {
        CheckAndFillQueue(); // Khởi đầu game thì lấp đầy hàng chờ
    }

    void Update()
    {
        HandleInputMobile();
        LerpQueuePositions(); 
    }

    // --- LOGIC INPUT (CLICK ĐỂ BẮN) ---
    void HandleInputMobile()
    {
        if (Input.GetMouseButtonDown(0))
        {
            if (Camera.main == null) return;
            Ray ray = Camera.main.ScreenPointToRay(Input.mousePosition);
            RaycastHit hit;

            if (Physics.Raycast(ray, out hit, 100f, clickLayer))
            {
                GameObject hitObj = hit.collider.gameObject;
                GameItem hitItem = hitObj.GetComponent<GameItem>();

                bool isClickOnQueue = (hitItem != null && itemsInQueue.Contains(hitItem)) 
                                   || hitObj == gameObject 
                                   || hitObj.transform.IsChildOf(transform);

                if (isClickOnQueue)
                {
                    LaunchFirstRow(); 
                }
            }
        }
    }

    // --- HÀM BẮN HÀNG (ĐÃ SỬA LỖI DỒN LANE) ---
    void LaunchFirstRow()
    {
        if (targetTrack != null && targetTrack.isTrackFull) return;
        if (itemsInQueue.Count == 0) return;

        // Lấy tối đa 1 hàng (4 items)
        int countToLaunch = Mathf.Min(itemsInQueue.Count, itemsPerRow);
        
        // Tạo danh sách tạm
        List<GameItem> itemsToLaunch = new List<GameItem>();
        for (int i = 0; i < countToLaunch; i++)
        {
            itemsToLaunch.Add(itemsInQueue[i]);
        }

        // Bắn từng item
        for (int i = 0; i < itemsToLaunch.Count; i++)
        {
            GameItem item = itemsToLaunch[i];

            // --- SỬA LỖI TẠI ĐÂY ---
            // Dùng 'i' (0, 1, 2, 3) để ép cứng làn.
            // KHÔNG dùng itemsInQueue.IndexOf(item) vì item sẽ bị xóa làm index thay đổi.
            item.laneOffset = CalculateTrackLaneOffset(i);
            
            item.targetTrack = targetTrack.GetComponent<UnityEngine.Splines.SplineContainer>();
            item.LaunchToTrack(launchDuration);
            
            // Xóa khỏi hàng chờ
            itemsInQueue.Remove(item);
        }

        // Sau khi bắn xong -> Hàng chờ bị hụt -> Gọi hàm lấp đầy ngay
        CheckAndFillQueue();
    }

    // --- LOGIC "DÒNG CHẢY LIÊN TỤC" (FILL QUEUE) ---
    void CheckAndFillQueue()
    {
        // 1. Tính số hàng đang có trên sân
        int currentRowsOnField = Mathf.CeilToInt(itemsInQueue.Count / (float)itemsPerRow);

        // 2. Tính số hàng còn trống cần điền
        int emptyRows = maxVisibleRows - currentRowsOnField;

        // 3. Vòng lặp điền chỗ trống
        while (emptyRows > 0)
        {
            if (currentPackageIndex >= itemPackages.Count) break; // Hết sạch kho

            ItemPackage currentPkg = itemPackages[currentPackageIndex];

            // Nếu gói hiện tại vẫn còn hàng
            if (rowsSpawnedInCurrentPackage < currentPkg.quantityRows)
            {
                SpawnOneRow(currentPkg.itemPrefab);
                rowsSpawnedInCurrentPackage++; 
                emptyRows--; 
            }
            else
            {
                // Gói này hết -> Sang gói sau
                currentPackageIndex++;
                rowsSpawnedInCurrentPackage = 0; 
                // Vòng lặp while sẽ tự chạy tiếp để xử lý gói mới ngay lập tức
            }
        }
    }

    void SpawnOneRow(GameObject prefab)
    {
        for (int i = 0; i < itemsPerRow; i++)
        {
            SpawnSingleItem(prefab);
        }
    }

    void SpawnSingleItem(GameObject prefab)
    {
        if (queueOrigin == null || prefab == null) return;

        // Vị trí sinh ra nằm ở cuối hàng
        Vector3 targetPos = GetSlotPosition(itemsInQueue.Count);
        GameObject newObj = Instantiate(prefab, targetPos, Quaternion.identity);
        
        if (targetTrack != null)
        {
            newObj.transform.LookAt(targetTrack.transform);
            newObj.transform.eulerAngles = new Vector3(0, newObj.transform.eulerAngles.y, 0);
        }

        GameItem itemScript = newObj.GetComponent<GameItem>();
        if (itemScript == null) itemScript = newObj.AddComponent<GameItem>();
        
        itemScript.currentState = GameItem.ItemState.InQueue;
        if(targetTrack != null) itemScript.targetTrack = targetTrack.splineContainer;
        
        // Tính tạm làn (để hiển thị đẹp trên queue)
        itemScript.laneOffset = CalculateTrackLaneOffset(itemsInQueue.Count);

        itemsInQueue.Add(itemScript);
    }

    // --- CÁC HÀM TÍNH TOÁN ---
    Vector3 GetSlotPosition(int index)
    {
        if (queueOrigin == null) return Vector3.zero;
        int row = index / itemsPerRow;       
        int col = index % itemsPerRow;       
        Vector3 worldForward = queueOrigin.TransformDirection(queueDirection.normalized);
        Vector3 worldRight = Vector3.Cross(Vector3.up, worldForward).normalized;
        float xOffset = (col - (itemsPerRow - 1) * 0.5f) * laneSpacing;
        return queueOrigin.position + (worldForward * row * rowSpacing) + (worldRight * xOffset) + Vector3.up * verticalOffset;
    }
    
    float CalculateTrackLaneOffset(int index)
    {
        int col = index % itemsPerRow;
        return (col - (itemsPerRow - 1) * 0.5f) * laneSpacing;
    }

    void LerpQueuePositions()
    {
        for (int i = 0; i < itemsInQueue.Count; i++)
        {
            if (itemsInQueue[i] == null) continue;
            Vector3 targetPos = GetSlotPosition(i);
            itemsInQueue[i].transform.position = Vector3.Lerp(itemsInQueue[i].transform.position, targetPos, 10f * Time.deltaTime);
            itemsInQueue[i].laneOffset = CalculateTrackLaneOffset(i);
        }
    }


}