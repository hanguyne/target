using UnityEngine;
using System.Collections.Generic;
using System.Collections;

public class QueueManager : MonoBehaviour
{
    // --- QUẢN LÝ INSTANCE CHO HELPER ---
    public static List<QueueManager> AllInstances = new List<QueueManager>();

    void OnEnable() { AllInstances.Add(this); }
    void OnDisable() { AllInstances.Remove(this); }

    [System.Serializable]
    public class ItemPackage
    {
        public string packageName = "Gói Hàng";
        public GameObject itemPrefab;
        public int quantityRows = 20; 
    }

    [Header("Cấu hình Hiển thị (Visual Limit)")]
    public int maxVisibleRows = 15;    
    
    [Header("Cấu hình Hàng Chờ")]
    public Transform queueOrigin; 
    public int itemsPerRow = 4;        
    public float laneSpacing = 1.0f;   
    public float rowSpacing = 1.5f;    
    
    [Header("Kho Hàng (Inventory)")]
    public List<ItemPackage> itemPackages = new List<ItemPackage>();
    private Queue<GameObject> pendingItemsFromJSON = new Queue<GameObject>();

    [Header("Vị trí & Hướng")]
    public float verticalOffset = 0.5f; 
    public Vector3 queueDirection = new Vector3(0, 0, -1); 

    [Header("Kết nối Track")]
    public TrackManager targetTrack;
    public float launchDuration = 0.8f; 
    public LayerMask clickLayer; 

    private List<GameItem> itemsInQueue = new List<GameItem>();

    void Awake()
    {
        if (targetTrack == null)
        {
            targetTrack = GameObject.FindObjectOfType<TrackManager>();
        }
    }

    void Update()
    {
        HandleInputMobile();
        LerpQueuePositions(); 
    }

    // --- CÁC HÀM BỔ TRỢ CHO HELPER ---
    public int GetItemsCount() => itemsInQueue.Count;

    public GameItem GetItemAt(int index)
    {
        if (index >= 0 && index < itemsInQueue.Count) return itemsInQueue[index];
        return null;
    }

    public void RemoveItemImmediate(GameItem item)
    {
        if (itemsInQueue.Contains(item))
        {
            itemsInQueue.Remove(item);
            if (item.gameObject != null) Destroy(item.gameObject);
            
            // Tự động lấp đầy chỗ trống sau khi Helper rút đồ
            CheckAndFillQueue();
        }
    }

    // --- LOGIC GỐC ---
    void HandleInputMobile()
    {
        if (Input.GetMouseButtonDown(0))
        {
            Ray ray = Camera.main.ScreenPointToRay(Input.mousePosition);
            RaycastHit hit;

            if (Physics.Raycast(ray, out hit, 100f)) 
            {
                GameObject hitObj = hit.collider.gameObject;
                if (hitObj.transform.IsChildOf(this.transform) || hitObj == gameObject)
                {
                    LaunchFirstRow();
                }
            }
        }
    }

    public void SetupFromQueueData(QueueSpawnData data, LevelResourceSO resources)
    {
        StopAllCoroutines();
        pendingItemsFromJSON.Clear();
        foreach(var item in itemsInQueue) { if(item != null) Destroy(item.gameObject); }
        itemsInQueue.Clear();

        foreach (var batch in data.spawnBatches)
        {
            GameObject prefab = resources.GetPrefabByKey(batch.prefabKey);
            if (prefab != null)
            {
                for (int i = 0; i < batch.quantity; i++)
                {
                    pendingItemsFromJSON.Enqueue(prefab);
                }
            }
        }
        CheckAndFillQueue();
    }

    void LaunchFirstRow()
    {
        if (targetTrack == null || targetTrack.isTrackFull || itemsInQueue.Count == 0) return;

        int countToLaunch = Mathf.Min(itemsInQueue.Count, itemsPerRow);
        List<GameItem> itemsToLaunch = new List<GameItem>();
        for (int i = 0; i < countToLaunch; i++)
        {
            itemsToLaunch.Add(itemsInQueue[i]);
        }

        for (int i = 0; i < itemsToLaunch.Count; i++)
        {
            GameItem item = itemsToLaunch[i];
            item.laneOffset = CalculateTrackLaneOffset(i);
            
            var spline = targetTrack.GetComponent<UnityEngine.Splines.SplineContainer>();
            if(spline != null) item.targetTrack = spline;
            
            item.LaunchToTrack(launchDuration);
            itemsInQueue.Remove(item);
        }

        CheckAndFillQueue();
    }

    void CheckAndFillQueue()
    {
        int currentItemsOnField = itemsInQueue.Count;
        int maxItemsVisible = maxVisibleRows * itemsPerRow;
        int itemsNeeded = maxItemsVisible - currentItemsOnField;

        while (itemsNeeded > 0 && pendingItemsFromJSON.Count > 0)
        {
            GameObject nextPrefab = pendingItemsFromJSON.Dequeue();
            SpawnSingleItem(nextPrefab);
            itemsNeeded--;
        }
    }

    void SpawnSingleItem(GameObject prefab)
    {
        GameObject newObj = Instantiate(prefab, transform); 
        newObj.transform.localScale = prefab.transform.localScale;
        newObj.transform.localPosition = GetSlotPosition(itemsInQueue.Count);
        newObj.transform.localRotation = Quaternion.identity;

        GameItem itemScript = newObj.GetComponent<GameItem>() ?? newObj.AddComponent<GameItem>();
        itemScript.currentState = GameItem.ItemState.InQueue;
        itemsInQueue.Add(itemScript);
    }

    Vector3 GetSlotPosition(int index)
    {
        if (queueOrigin == null) return Vector3.zero;

        int row = index / itemsPerRow;       
        int col = index % itemsPerRow;       

        float xOffset = (col - (itemsPerRow - 1) * 0.5f) * laneSpacing;
        float zOffset = row * rowSpacing;

        Vector3 localPos = queueOrigin.localPosition;
        localPos += queueDirection.normalized * zOffset;
        
        Vector3 localRight = Vector3.Cross(Vector3.up, queueDirection).normalized;
        localPos += localRight * xOffset;
        localPos.y += verticalOffset;

        return localPos;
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
            
            Vector3 targetLocalPos = GetSlotPosition(i);
            itemsInQueue[i].transform.localPosition = Vector3.Lerp(
                itemsInQueue[i].transform.localPosition, 
                targetLocalPos, 
                10f * Time.deltaTime
            );
        }
    }
}