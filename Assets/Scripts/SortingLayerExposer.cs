using UnityEngine;

[ExecuteAlways]
public class SortingLayerExposer : MonoBehaviour
{
    public string sortingLayerName = "Default";
    public int sortingOrder = 0;

    private Renderer _renderer;

    void OnEnable()
    {
        _renderer = GetComponent<Renderer>();
        UpdateLayer();
    }

    void OnValidate()
    {
        _renderer = GetComponent<Renderer>();
        UpdateLayer();
    }

    void UpdateLayer()
    {
        if (_renderer != null)
        {
            _renderer.sortingLayerName = sortingLayerName;
            _renderer.sortingOrder = sortingOrder;
        }
    }
}
