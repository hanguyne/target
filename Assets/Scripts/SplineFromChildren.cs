using UnityEngine;
using UnityEngine.Splines;
using Unity.Mathematics;
using System.Collections.Generic;

#if UNITY_EDITOR
using UnityEditor;
#endif

[RequireComponent(typeof(SplineContainer))]
public class SplineFromChildren : MonoBehaviour
{
    [Header("Cấu hình")]
    public bool closeLoop = false;
    public bool flattenZ = true;
    
    [Header("Độ Mềm Mại")]
    [Range(0f, 1f)] 
    public float globalSmoothness = 0.35f; 

    public void GenerateSpline()
    {
        SplineContainer container = GetComponent<SplineContainer>();
        
        // --- FIX LỖI NULL REFERENCE TẠI ĐÂY ---
        // Nếu không tìm thấy component, tự động thêm vào
        if (container == null) 
        {
            container = gameObject.AddComponent<SplineContainer>();
        }

        // Nếu Container có nhưng danh sách Spline bị rỗng, tự tạo một cái mới
        if (container.Splines == null || container.Splines.Count == 0)
        {
            container.AddSpline(new Spline());
        }
        // --------------------------------------

        Spline spline = container.Spline;
        spline.Clear();

        List<Transform> points = new List<Transform>();
        foreach (Transform child in transform)
        {
            if (child.parent == transform && child.gameObject.activeSelf) 
                points.Add(child);
        }

        if (points.Count < 2)
        {
            Debug.LogWarning("⚠️ Cần ít nhất 2 điểm con để vẽ line!");
            return;
        }

        foreach (Transform p in points)
        {
            float3 localPos = transform.InverseTransformPoint(p.position);
            
            if (flattenZ) localPos.z = 0;

            BezierKnot knot = new BezierKnot(localPos);
            knot.Rotation = Quaternion.identity; 
            spline.Add(knot);
        }

        spline.Closed = closeLoop;

        int count = spline.Count;
        for (int i = 0; i < count; i++)
        {
            if (!closeLoop && (i == 0 || i == count - 1))
            {
                spline.SetTangentMode(i, TangentMode.Linear);
                var k = spline[i];
                k.Rotation = Quaternion.identity;
                spline[i] = k;
                continue;
            }

            float3 prevPos = spline[(i - 1 + count) % count].Position;
            float3 nextPos = spline[(i + 1) % count].Position;
            
            float3 tangentDir = math.normalize(nextPos - prevPos);
            float dist = math.distance(prevPos, nextPos);
            float3 tangentVector = tangentDir * (dist * globalSmoothness);

            if (flattenZ) tangentVector.z = 0;

            var knot = spline[i];
            knot.TangentIn = -tangentVector;
            knot.TangentOut = tangentVector;
            knot.Rotation = Quaternion.identity; 
            
            spline[i] = knot;
            spline.SetTangentMode(i, TangentMode.Mirrored);
        }
        
        if (TryGetComponent<TrackManager>(out var track))
        {
            track.RecalculateTrackData();
        }
        
        Debug.Log($"✅ Đã tạo spline phẳng (2D) với độ mượt {globalSmoothness}!");
    }
}

#if UNITY_EDITOR
[CustomEditor(typeof(SplineFromChildren))]
public class SplineFromChildrenEditor : Editor
{
    public override void OnInspectorGUI()
    {
        DrawDefaultInspector();
        SplineFromChildren script = (SplineFromChildren)target;
        GUILayout.Space(15); 
        GUI.backgroundColor = Color.cyan;
        
        if (GUILayout.Button("🛠️ FIX ROTATION & TẠO SPLINE", GUILayout.Height(40)))
        {
            script.GenerateSpline();
        }
        GUI.backgroundColor = Color.white;
    }
}
#endif