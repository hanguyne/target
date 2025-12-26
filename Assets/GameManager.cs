using UnityEngine;
using UnityEngine.SceneManagement;
using System.Collections.Generic;
using System.Collections;
public class GameManager : MonoBehaviour
{
    public static GameManager Instance { get; private set; }
    public TrackManager trackInScene;
    [Header("Resources")]
    [SerializeField] private LevelResourceSO levelResources;
    [SerializeField] private TextAsset levelJson;
    
    [Header("Gate Settings")]
    [SerializeField] private GateManager sceneGateManager;

    [Header("Dynamic Queue Settings")]
    [SerializeField] private GameObject queuePrefab; 
    [SerializeField] private Transform queueContainer; 
    [SerializeField] private float totalWidth = 10f; 

    private LevelQueueData currentLevel;
    private List<QueueManager> activeQueues = new List<QueueManager>();

    // Trả về danh sách hàng đợi đang hoạt động
    public List<QueueManager> GetActiveQueues()
    {
        return activeQueues;
    }

    private void Awake()
    {
        if (Instance == null) Instance = this;
        else { Destroy(gameObject); return; }

        LoadLevelAndSetup();
    }

    private void LoadLevelAndSetup()
    {
        if (levelJson == null) {
            Debug.LogError("Chưa gán file JSON!");
            return;
        }

        currentLevel = JsonUtility.FromJson<LevelQueueData>(levelJson.text);

        // Sinh Queue tự động theo JSON
        SetupQueuesDynamically();

        // Cài đặt Gate theo JSON
        SetupGateManager();
    }

    private void SetupQueuesDynamically()
    {
        // Xóa cũ
        foreach (var q in activeQueues) if(q != null) Destroy(q.gameObject);
        activeQueues.Clear();

        // KIỂM TRA SỐ LƯỢNG TRONG CONSOLE
        Debug.Log("Số lượng Queue đọc từ JSON: " + currentLevel.allQueueSpawnData.Count);

        int count = currentLevel.allQueueSpawnData.Count;
        for (int i = 0; i < count; i++)
        {
            GameObject newQueueObj = Instantiate(queuePrefab, queueContainer);
            // Đặt tên để dễ kiểm tra trong Hierarchy
            newQueueObj.name = "Queue_Generated_" + i; 
            
            QueueManager manager = newQueueObj.GetComponent<QueueManager>();
            manager.targetTrack = trackInScene;
            float posX = CalculateXPosition(i, count);
            newQueueObj.transform.localPosition = new Vector3(posX, -3, -6);

            manager.SetupFromQueueData(currentLevel.allQueueSpawnData[i], levelResources);
            activeQueues.Add(manager);
        }
    }

    private float CalculateXPosition(int index, int total)
    {
        if (total <= 1) return 0;
        float step = totalWidth / (total - 1);
        return (-totalWidth / 2f) + (index * step);
    }

    private void SetupGateManager()
    {
        if (sceneGateManager == null || currentLevel.levelGates == null) return;

        List<GateConfiguration> configs = new List<GateConfiguration>();
        foreach (var gData in currentLevel.levelGates)
        {
            GateConfiguration config = new GateConfiguration();
            config.gatePrefab = levelResources.GetPrefabByKey(gData.gatePrefabKey);
            config.requiredAmount = gData.requiredAmount;
            configs.Add(config);
        }

        sceneGateManager.gateConfigsInOrder = configs;
        sceneGateManager.InitializeGateSequence(configs.Count); 
    }

    public void ResetLevel() => SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
}