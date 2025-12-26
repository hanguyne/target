using UnityEngine;
using UnityEngine.Splines;
using Unity.Mathematics;
#if UNITY_EDITOR
using UnityEditor;
#endif

[RequireComponent(typeof(SplineContainer))]
public class SplineScaleBaker : MonoBehaviour
{
    public void BakeScale()
    {
        var container = GetComponent<SplineContainer>();
        if (container == null) return;

        Vector3 currentScale = transform.localScale;

        if (currentScale == Vector3.one)
        {
            Debug.Log($"✅ {gameObject.name}: Scale đã chuẩn (1,1,1).");
            return;
        }

        Undo.RecordObject(container, "Bake Spline Scale");

        foreach (var spline in container.Splines)
        {
            for (int i = 0; i < spline.Count; i++)
            {
                var knot = spline[i];
                knot.Position *= (float3)currentScale;
                knot.TangentIn *= (float3)currentScale;
                knot.TangentOut *= (float3)currentScale;
                spline[i] = knot;
            }
        }

        Undo.RecordObject(transform, "Reset Transform Scale");
        transform.localScale = Vector3.one;

        Debug.Log($"🔥 {gameObject.name}: Đã Bake Scale {currentScale} thành công!");
    }
}

#if UNITY_EDITOR
// Thêm thuộc tính này để hỗ trợ chọn nhiều object
[CanEditMultipleObjects] 
[CustomEditor(typeof(SplineScaleBaker))]
public class SplineScaleBakerEditor : Editor
{
    public override void OnInspectorGUI()
    {
        DrawDefaultInspector();

        GUILayout.Space(10);

        if (GUILayout.Button("🔥 BAKE SCALE (ALL SELECTED) 🔥", GUILayout.Height(40)))
        {
            // Duyệt qua tất cả các object đang được chọn
            foreach (var targetObj in targets)
            {
                SplineScaleBaker script = (SplineScaleBaker)targetObj;
                script.BakeScale();
            }
        }

        GUILayout.Space(5);
        EditorGUILayout.HelpBox("Chọn nhiều object và bấm nút này để Bake Scale cho tất cả cùng lúc.", MessageType.Info);
    }
}
#endif