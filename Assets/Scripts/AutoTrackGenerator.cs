using UnityEngine;
using UnityEngine.Splines;
using Unity.Mathematics;
using System.Collections.Generic;

#if UNITY_EDITOR
using UnityEditor;
#endif

[RequireComponent(typeof(SplineContainer))]
public class AutoTrackGenerator : MonoBehaviour
{
    public enum TrackShape { ZigZag, Circle }
    public enum TrackPlane { XZ_TopDown, XY_SideScroller }

    [Header("Cấu hình Chính")]
    public TrackShape shape = TrackShape.ZigZag; 
    public TrackPlane orientation = TrackPlane.XZ_TopDown;
    public int targetCapacity = 50; 
    public TrackManager trackManager; 

    [Header("Thông số ZigZag")]
    public float trackWidth = 15f;  
    public float rowSpacing = 3.0f; 
    public bool startFromLeft = true;
    [Range(0f, 1f)] public float cornerRoundness = 0.4f; 

    [Header("Thông số Hình Tròn")]
    public int circleResolution = 16; 

    public void GenerateTrack()
    {
        if (trackManager == null) trackManager = GetComponent<TrackManager>();
        if (trackManager == null) { Debug.LogError("Thiếu TrackManager!"); return; }

        SplineContainer container = GetComponent<SplineContainer>();
        Spline spline = container.Spline;
        spline.Clear();

        float itemDepth = trackManager.approximateItemWidth + trackManager.safetyGap;
        if (itemDepth <= 0) itemDepth = 1f;

        if (shape == TrackShape.ZigZag)
        {
            GenerateZigZag(spline, itemDepth);
        }
        else
        {
            GenerateCircle(spline, itemDepth);
        }

        trackManager.RecalculateTrackData();
        Debug.Log($"✅ Đã tạo track {shape} phẳng (Zero Twist) trên trục {orientation}");
    }

    // --- LOGIC TẠO HÌNH TRÒN (ĐÃ FIX LỖI AUTO) ---
    void GenerateCircle(Spline spline, float itemDepth)
    {
        float circumference = targetCapacity * itemDepth;
        float radius = circumference / (2 * Mathf.PI);
        
        Debug.Log($"🔵 Tạo hình tròn: Chu vi {circumference}m -> Bán kính {radius}m");

        for (int i = 0; i < circleResolution; i++)
        {
            float angle = i * Mathf.PI * 2f / circleResolution;
            float x = Mathf.Cos(angle) * radius;
            float y = Mathf.Sin(angle) * radius;

            BezierKnot knot;
            if (orientation == TrackPlane.XZ_TopDown)
            {
                knot = new BezierKnot(new float3(x, 0, y));
            }
            else
            {
                knot = new BezierKnot(new float3(x, y, 0));
            }

            knot.Rotation = Quaternion.identity; 
            spline.Add(knot);
        }

        spline.Closed = true;

        for (int i = 0; i < spline.Count; i++)
        {
            // --- SỬA LỖI TẠI ĐÂY: Auto -> Continuous ---
            spline.SetTangentMode(i, TangentMode.Continuous); 
            
            var k = spline[i];
            k.Rotation = Quaternion.identity;
            spline[i] = k;
        }
    }

    // --- LOGIC TẠO ZIGZAG ---
    void GenerateZigZag(Spline spline, float itemDepth)
    {
        if (trackWidth <= 1f) trackWidth = 10f; 

        float totalLengthNeeded = targetCapacity * itemDepth;
        int horizontalLinesNeeded = Mathf.CeilToInt(totalLengthNeeded / trackWidth);
        horizontalLinesNeeded += 2; 

        List<BezierKnot> knots = new List<BezierKnot>();
        
        float xLeft = -trackWidth / 2f;
        float xRight = trackWidth / 2f;
        float currentHeight = 0f; 
        
        for (int i = 0; i < horizontalLinesNeeded; i++)
        {
            bool isGoingRight = (i % 2 == 0) ? startFromLeft : !startFromLeft;
            float startX = isGoingRight ? xLeft : xRight;
            float endX = isGoingRight ? xRight : xLeft;

            knots.Add(CreateKnotFixed(startX, currentHeight));
            knots.Add(CreateKnotFixed(endX, currentHeight));

            currentHeight += rowSpacing;
        }

        foreach (var k in knots) spline.Add(k);

        spline.Closed = false; 
        
        for (int i = 0; i < spline.Count; i++)
        {
            var k = spline[i];
            k.Rotation = Quaternion.identity; 

            if (i == 0 || i == spline.Count - 1)
            {
                spline.SetTangentMode(i, TangentMode.Linear);
                spline[i] = k;
                continue;
            }

            float3 currentPos = k.Position;
            float handleLength = rowSpacing * cornerRoundness; 
            float dirX = Mathf.Sign(currentPos.x) * -1f; 
            
            float3 tangent = float3.zero;
            if (orientation == TrackPlane.XZ_TopDown)
                tangent = new float3(dirX, 0, 0) * handleLength;
            else
                tangent = new float3(dirX, 0, 0) * handleLength;

            k.TangentIn = -tangent;
            k.TangentOut = tangent;
            k.Rotation = Quaternion.identity; 

            spline[i] = k;
            spline.SetTangentMode(i, TangentMode.Mirrored);
        }
    }

    BezierKnot CreateKnotFixed(float x, float secondaryAxis)
    {
        float3 pos = float3.zero;
        if (orientation == TrackPlane.XZ_TopDown) pos = new float3(x, 0, secondaryAxis);
        else pos = new float3(x, secondaryAxis, 0);
        
        var k = new BezierKnot(pos);
        k.Rotation = Quaternion.identity;
        return k;
    }
}

#if UNITY_EDITOR
[CustomEditor(typeof(AutoTrackGenerator))]
public class AutoTrackGeneratorEditor : Editor
{
    public override void OnInspectorGUI()
    {
        DrawDefaultInspector();
        AutoTrackGenerator script = (AutoTrackGenerator)target;
        GUILayout.Space(15);
        
        GUI.backgroundColor = Color.cyan;
        if (GUILayout.Button("🛠️ GENERATE TRACK", GUILayout.Height(40)))
        {
            script.GenerateTrack();
        }
        GUI.backgroundColor = Color.white;
    }
}
#endif