using UnityEngine;
using UnityEngine.UI;

[ExecuteAlways]
[RequireComponent(typeof(GridLayoutGroup))]
public class AutoGridSpacing : MonoBehaviour
{
    private GridLayoutGroup _grid;
    private RectTransform _rect;

    private void OnEnable()
    {
        UpdateSpacing();
    }

    private void OnRectTransformDimensionsChange()
    {
        UpdateSpacing();
    }

    private void UpdateSpacing()
    {
        if (_grid == null) _grid = GetComponent<GridLayoutGroup>();
        if (_rect == null) _rect = GetComponent<RectTransform>();

        int columns = _grid.constraintCount;

        if (columns <= 1) return;

        float width = _rect.rect.width - _grid.padding.horizontal;
        float totalCellWidth = _grid.cellSize.x * columns;
        float spacingX = (width - totalCellWidth) / (columns - 1);

        _grid.spacing = new Vector2(Mathf.Max(0, spacingX), _grid.spacing.y);
    }
}