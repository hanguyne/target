using UnityEngine;
using UnityEngine.Splines;
using System.Collections.Generic;
using System.Linq;
using Unity.Mathematics;

[ExecuteAlways] 
public class TrackManager : MonoBehaviour
{
    public SplineContainer splineContainer;

    [Header("Cấu hình Track")]
    public int itemsPerRow = 4; 
    public float approximateItemWidth = 1.5f; 
    public float safetyGap = 0.2f;

    [Header("Debug Info")]
    public float info_TrackLength;
    public int info_MaxRows;
    public int info_TotalItemsLimit;

    [Header("Điểm Xuất Phát")]
    [Range(0f, 1f)] public float spawnPointPercent = 0f; 
    public Transform spawnMarkerVisual; 
    public float markerHeightOffset = 0.06f; 

    [Header("Vận hành")]
    public bool isReversed = false;
    public bool enablePortalEffect = true; 
    
    public float baseTrackSpeed = 5f; 
    
    [Tooltip("Tốc độ đẩy nhau khi va chạm. Để cao (50-100) để phản ứng tức thì.")]
    public float insertionSmoothSpeed = 50.0f; // TĂNG LÊN CAO (Cũ là 5.0)
    
    [Range(0f, 1f)] public float speedMultiplierWhenFull = 0.0f; // Khi đầy thì dừng hẳn hoặc trôi chậm

    // Info Read-only
    public float itemSizePercent;             
    public bool isTrackFull = false;
    public float CurrentGlobalSpeed { get; private set; }

    public List<GameItem> itemsOnTrack = new List<GameItem>();
    public int incomingCount = 0; 

    private void OnEnable() { Spline.Changed += OnSplineChanged; RecalculateTrackData(); }
    private void OnDisable() { Spline.Changed -= OnSplineChanged; }
    private void OnValidate() { RecalculateTrackData(); UpdateSpawnMarkerPosition(); }

    private void OnSplineChanged(Spline spline, int knotIndex, SplineModification modificationType)
    {
        if (splineContainer != null && splineContainer.Splines.Contains(spline)) RecalculateTrackData();
    }

    private void Start()
    {
        if(splineContainer == null) splineContainer = GetComponent<SplineContainer>();
        RecalculateTrackData();
        if (Application.isPlaying) CurrentGlobalSpeed = baseTrackSpeed;
    }

    public void RecalculateTrackData()
    {
        if (splineContainer == null) splineContainer = GetComponent<SplineContainer>();
        if (splineContainer == null) return;

        info_TrackLength = splineContainer.CalculateLength();

        if (info_TrackLength > 0)
        {
            float rowDepth = approximateItemWidth + safetyGap; 
            if (rowDepth <= 0) rowDepth = 0.1f; 

            itemSizePercent = rowDepth / info_TrackLength;
            info_MaxRows = Mathf.FloorToInt(info_TrackLength / rowDepth);
            info_TotalItemsLimit = info_MaxRows * itemsPerRow;
        }
        UpdateSpawnMarkerPosition();
    }

    public void UpdateSpawnMarkerPosition()
    {
        if (!spawnMarkerVisual || !splineContainer) return;
        Spline spline = splineContainer.Spline;
        if (spline == null) return;

        float3 localPos = spline.EvaluatePosition(spawnPointPercent);
        float3 localTangent = spline.EvaluateTangent(spawnPointPercent);
        float3 localUp = spline.EvaluateUpVector(spawnPointPercent);

        Vector3 worldPos = splineContainer.transform.TransformPoint(localPos);
        Vector3 worldTangent = splineContainer.transform.TransformDirection(localTangent);
        Vector3 worldUp = splineContainer.transform.TransformDirection(localUp);

        worldPos += worldUp * markerHeightOffset; 
        spawnMarkerVisual.position = worldPos;

        if (worldTangent != Vector3.zero && worldUp != Vector3.zero)
             spawnMarkerVisual.rotation = Quaternion.LookRotation(worldTangent, worldUp);
    }

    private void Update()
    {
        if (!Application.isPlaying) return;

        int totalLoad = itemsOnTrack.Count + incomingCount;
        isTrackFull = totalLoad >= info_TotalItemsLimit;

        // Nếu đầy thì giảm tốc hoặc dừng
        float targetSpeed = isTrackFull ? (baseTrackSpeed * speedMultiplierWhenFull) : baseTrackSpeed;
        CurrentGlobalSpeed = Mathf.Lerp(CurrentGlobalSpeed, targetSpeed, 10f * Time.deltaTime);

        if (itemsOnTrack.Count > 1)
        {
            ResolveOverlapsAdvanced();
        }
    }

    // --- LOGIC XỬ LÝ VA CHẠM MỚI (CHIA THEO LÀN) ---
    void ResolveOverlapsAdvanced()
    {
        // 1. Nhóm các item theo Làn (Lane Offset)
        // Dùng Mathf.RoundToInt để tránh lỗi so sánh số thực (float)
        // Nhân 100 để giữ độ chính xác 2 số thập phân
        var lanes = itemsOnTrack.GroupBy(x => Mathf.RoundToInt(x.laneOffset * 100));

        foreach (var laneGroup in lanes)
        {
            // 2. Sắp xếp item TRONG TỪNG LÀN
            var laneList = laneGroup.OrderBy(x => x.splineProgress).ToList();
            int count = laneList.Count;
            if (count <= 1) continue;

            // 3. Xử lý va chạm lan truyền (Chain Reaction)
            // Duyệt từ 0 đến hết. Nếu 0 đẩy 1, 1 sẽ bị đẩy lên. 
            // Ở vòng lặp tiếp theo, 1 sẽ đẩy 2. Như vậy lực đẩy truyền đi tức thì trong 1 frame.
            for (int i = 0; i < count; i++)
            {
                // Logic vòng lặp (Circular): Item cuối cùng (index count-1) sẽ so với Item đầu tiên (index 0)
                GameItem current = laneList[i];
                GameItem next = laneList[(i + 1) % count];

                // Bỏ qua nếu là item cuối so với đầu mà khoảng cách còn xa (chưa hết vòng)
                // Trừ khi track quá đầy thì mới check vòng
                if (i == count - 1 && !isTrackFull) continue; 

                float dist = GetForwardDistance(current.splineProgress, next.splineProgress);

                // Nếu khoảng cách nhỏ hơn kích thước item (Bị chồng lấn)
                if (dist < itemSizePercent)
                {
                    // Tính vị trí mục tiêu mà 'next' cần phải nhảy tới
                    float targetProgress = current.splineProgress + itemSizePercent;
                    if (targetProgress >= 1f) targetProgress -= 1f;

                    // Tính lượng cần đẩy
                    float requiredMove = itemSizePercent - dist;
                    
                    // Tính lượng đẩy thực tế trong frame này
                    // Dùng insertionSmoothSpeed cao để đẩy dứt khoát
                    float pushAmount = Mathf.Min(requiredMove, insertionSmoothSpeed * Time.deltaTime);

                    // Đẩy 'next' đi
                    next.splineProgress += pushAmount;
                    if(next.splineProgress >= 1f) next.splineProgress -= 1f;
                    
                    // Cập nhật ngay lập tức vị trí 3D để không bị lag hình
                    next.ForceUpdateTransform();
                }
            }
        }
    }
    
    // Giữ nguyên các hàm phụ trợ
    public void NotifyIncoming() { incomingCount++; }
    public void RegisterItem(GameItem item) { 
        if (incomingCount > 0) incomingCount--; 
        if (!itemsOnTrack.Contains(item)) itemsOnTrack.Add(item); 
    }
    public void UnregisterItem(GameItem item) { if(itemsOnTrack.Contains(item)) itemsOnTrack.Remove(item); }
    
    // Hàm tính khoảng cách hướng tới (theo chiều kim đồng hồ 0->1)
    float GetForwardDistance(float posA, float posB) {
        if (posB >= posA) return posB - posA;
        return (1f - posA) + posB; 
    }
}