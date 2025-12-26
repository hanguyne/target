using System;
using System.Collections.Generic; // QUAN TRỌNG: Dòng này sửa lỗi List<> trong image_bdfe52.png
using UnityEngine;

[System.Serializable]
public class ItemSpawnData
{
    public string prefabKey;
    public int quantity;
}

[System.Serializable]
public class QueueSpawnData
{
    public string queueName;
    public List<ItemSpawnData> spawnBatches;
}

[System.Serializable]
public class GateData
{
    public string gatePrefabKey; // Key để tìm prefab trong LevelResourceSO
    public int requiredAmount;   // Số lượng item cần thu thập
}

[System.Serializable]
public class LevelQueueData
{
    public string levelName;
    public List<QueueSpawnData> allQueueSpawnData;
    
    // Thêm dòng này để sửa lỗi CS1061 trong image_ad4098.png và image_ad3bfd.png
    // Nếu bạn đang dùng hệ thống Gate mới, hãy đảm bảo GameManager gọi đúng tên này
    public List<GateData> levelGates; 

    // Nếu GameManager cũ của bạn vẫn yêu cầu 'allTargetZones', hãy giữ lại dòng dưới đây:
    // public List<TargetZoneData> allTargetZones; 
}