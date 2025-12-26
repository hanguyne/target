using UnityEngine;
using UnityEngine.Splines;
using Unity.Mathematics;

public class GameItem : MonoBehaviour
{
    // --- Dữ liệu hệ thống nạp vào ---
    [HideInInspector] public SplineContainer targetTrack;
    [HideInInspector] public float laneOffset; // Độ lệch làn (cho chế độ 4 hàng)
    [HideInInspector] public float launchSpeed;
    
    [Header("Cấu hình 3D")]
    [Tooltip("Nâng vật thể lên cao bao nhiêu so với mặt băng? (Tránh bị chìm)")]
    public float verticalOffset = 0.5f; 

    [Header("Cấu hình Visual")]
    public float portalZonePercent = 0.05f; 
    private Vector3 originalScale = Vector3.one; 

    public enum ItemState { InQueue, Launching, OnTrack }
    public ItemState currentState = ItemState.InQueue;

    // Vị trí trên dây (0.0 -> 1.0)
    public float splineProgress = 0f; 

    // Biến nội bộ
    private Vector3 targetPos; 
    private float splineLength;
    private TrackManager trackManager; 
    private Vector3 startLaunchPos;
    private float launchDuration;
    private float launchTimer;

    void Start()
    {
        originalScale = transform.localScale; 
        if (targetTrack != null)
        {
            trackManager = targetTrack.GetComponent<TrackManager>();
        }
    }

    public void LaunchToTrack(float duration)
    {
        if (targetTrack != null)
        {
            // Tính toán điểm đích dựa trên SpawnPoint của Track
            if (trackManager == null) trackManager = targetTrack.GetComponent<TrackManager>();
            
            float startPercent = trackManager != null ? trackManager.spawnPointPercent : 0f;
            targetPos = GetPositionOnSpline(startPercent); 

            splineLength = targetTrack.CalculateLength();
            startLaunchPos = transform.position;
            launchDuration = duration;
            launchTimer = 0f;

            currentState = ItemState.Launching;
        }
    }

    void Update()
    {
        bool usePortal = trackManager != null && trackManager.enablePortalEffect;
        bool reversed = trackManager != null && trackManager.isReversed;

        switch (currentState)
        {
            case ItemState.InQueue:
                // Đứng yên đợi QueueManager điều khiển
                break;

            case ItemState.Launching:
                launchTimer += Time.deltaTime;
                float percent = launchTimer / launchDuration;

                // Bay hình Parabol (Cong lên trục Y)
                Vector3 currentPos = Vector3.Lerp(startLaunchPos, targetPos, percent);
                float heightArc = Mathf.Sin(percent * Mathf.PI) * 2.0f; // Độ cao đường đạn
                currentPos.y += heightArc;
                transform.position = currentPos;
                
                // Xoay hướng về đích
                if (percent < 0.9f)
                {
                     Vector3 flyDir = (targetPos - startLaunchPos).normalized;
                     RotateItem3D(flyDir);
                }

                if (percent >= 1f)
                {
                    // Đáp đất
                    transform.position = targetPos;
                    currentState = ItemState.OnTrack;
                    
                    if (trackManager != null) 
                    {
                        splineProgress = trackManager.spawnPointPercent;
                        trackManager.RegisterItem(this);
                    }
                    transform.localScale = originalScale;
                }
                break;

            case ItemState.OnTrack:
                if (targetTrack == null) return;

                float currentSpeed = trackManager != null ? trackManager.CurrentGlobalSpeed : 5f;
                float moveAmount = (currentSpeed * Time.deltaTime) / splineLength;

                if (reversed)
                {
                    splineProgress -= moveAmount;
                    if (splineProgress < 0f) splineProgress += 1f;
                }
                else
                {
                    splineProgress += moveAmount;
                    if (splineProgress > 1f) splineProgress -= 1f;
                }

                UpdateTransformOnTrack();
                
                // Hiệu ứng Portal thu nhỏ đầu/cuối
                if (usePortal) HandlePortalScaling();
                else transform.localScale = originalScale; 
                break;
        }
    }

    public void ForceUpdateTransform()
    {
        UpdateTransformOnTrack();
    }

    void UpdateTransformOnTrack()
    {
        if (targetTrack == null) return;
        
        Vector3 finalPos = GetPositionOnSpline(splineProgress);
        transform.position = finalPos;
        
        Vector3 tangent = ((Vector3)targetTrack.EvaluateTangent(splineProgress)).normalized;
        if (trackManager != null && trackManager.isReversed) tangent = -tangent;

        RotateItem3D(tangent);
    }

    // --- LOGIC TÍNH TOÁN 3D ---
    Vector3 GetPositionOnSpline(float t)
    {
        Vector3 pos = (Vector3)targetTrack.EvaluatePosition(t);
        Vector3 tangent = ((Vector3)targetTrack.EvaluateTangent(t)).normalized;
        Vector3 upVector = (Vector3)targetTrack.EvaluateUpVector(t); // Dùng Up của Spline cho chuẩn

        // Tính Lane Offset (Vector phải) bằng Cross Product
        Vector3 rightVector = Vector3.Cross(upVector, tangent).normalized;

        Vector3 result = pos + (rightVector * laneOffset);
        result += upVector * verticalOffset; // Nâng lên mặt băng
        
        return result;
    }

    void RotateItem3D(Vector3 forwardDir)
    {
        if (forwardDir != Vector3.zero)
            transform.rotation = Quaternion.LookRotation(forwardDir, Vector3.up);
    }

    void HandlePortalScaling()
    {
        float currentScalePercent = 1f;
        if (splineProgress < portalZonePercent) currentScalePercent = splineProgress / portalZonePercent;
        else if (splineProgress > (1f - portalZonePercent)) currentScalePercent = (1f - splineProgress) / portalZonePercent;
        transform.localScale = originalScale * currentScalePercent;
    }

    void OnDestroy()
    {
        if(trackManager != null) trackManager.UnregisterItem(this);
    }
}