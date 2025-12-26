using UnityEngine;
using System.Collections.Generic;

[System.Serializable]
public struct ResourceEntry
{
    public string key;       // Tên định danh (ví dụ: "Gate_Red", "Item_Yellow")
    public GameObject prefab; // Prefab tương ứng trong Project
}
[System.Serializable]
public class LevelGateData {
    public string gatePrefabKey;
    public int requiredAmount;
    public Vector3 position; // Unity sẽ tự hiểu x, y, z từ JSON
}

[System.Serializable]
public class LevelDataWrapper {
    public List<LevelGateData> levelGates;
}

[CreateAssetMenu(fileName = "LevelResourceSO", menuName = "ScriptableObjects/LevelResource")]
public class LevelResourceSO : ScriptableObject
{
    [Header("Gate Prefabs")]
    public List<ResourceEntry> gateEntries;

    [Header("Item Prefabs")]
    public List<ResourceEntry> itemEntries;

    /// <summary>
    /// Tìm Prefab dựa trên Key string.
    /// </summary>
    public GameObject GetPrefabByKey(string key)
    {
        // 1. Tìm trong danh sách Gates
        foreach (var entry in gateEntries)
        {
            if (entry.key == key) return entry.prefab;
        }

        // 2. Tìm trong danh sách Items
        foreach (var entry in itemEntries)
        {
            if (entry.key == key) return entry.prefab;
        }

        Debug.LogError($"[LevelResourceSO] Không tìm thấy Prefab cho key: {key}");
        return null;
    }
}