// GridSystem.cs
using UnityEngine;
using System.Collections.Generic;

public class GridSystem : Singleton<GridSystem>
{
    public float CellSize { get; set; } = 1f;
    public Vector2Int GridSize { get; set; } = new Vector2Int(10, 10);
    private Dictionary<Vector2Int, bool> _occupiedCells = new Dictionary<Vector2Int, bool>();

    public Vector3 GetNextAvailablePosition()
    {
        // 사용 가능한 다음 그리드 위치 반환
        for (int x = 0; x < GridSize.x; x++)
        {
            for (int z = 0; z < GridSize.y; z++)
            {
                Vector2Int cellPos = new Vector2Int(x, z);
                if (!IsCellOccupied(cellPos))
                {
                    return GridToWorldPosition(cellPos);
                }
            }
        }
        
        // 모든 셀이 점유된 경우, 그리드 확장
        GridSize = new Vector2Int(GridSize.x + 1, GridSize.y + 1);
        return GetNextAvailablePosition();
    }

    public bool IsCellOccupied(Vector2Int cell)
    {
        // 그리드 범위 검사
        if (cell.x < 0 || cell.x >= GridSize.x || cell.y < 0 || cell.y >= GridSize.y)
        {
            return true; // 그리드 범위 밖은 점유된 것으로 간주
        }
        
        if (_occupiedCells.TryGetValue(cell, out bool occupied))
        {
            return occupied;
        }
        return false;
    }

    public void OccupyCell(Vector2Int cell)
    {
        _occupiedCells[cell] = true;
    }

    public void ReleaseCell(Vector2Int cell)
    {
        if (_occupiedCells.ContainsKey(cell))
        {
            _occupiedCells[cell] = false;
        }
    }

    public Vector2Int WorldToGridPosition(Vector3 worldPosition)
    {
        int x = Mathf.RoundToInt(worldPosition.x / CellSize);
        int z = Mathf.RoundToInt(worldPosition.z / CellSize);
        return new Vector2Int(x, z);
    }

    public Vector3 GridToWorldPosition(Vector2Int gridPosition)
    {
        float x = gridPosition.x * CellSize;
        float z = gridPosition.y * CellSize;
        return new Vector3(x, 0, z);
    }

    public void ResetGrid()
    {
        _occupiedCells.Clear();
        
        // 로드된 모델에 대한 그리드 셀 다시 표시
        var loadedModels = AnimationEditorManager.Instance.GetAllModelsInScene();
        foreach (var model in loadedModels)
        {
            if (model != null)
            {
                Vector2Int cell = WorldToGridPosition(model.transform.position);
                OccupyCell(cell);
            }
        }
    }
    
    public void DrawGridGizmos()
    {
        #if UNITY_EDITOR
        float startX = -CellSize * 0.5f;
        float startZ = -CellSize * 0.5f;
        float endX = GridSize.x * CellSize - CellSize * 0.5f;
        float endZ = GridSize.y * CellSize - CellSize * 0.5f;
        
        UnityEditor.Handles.color = new Color(0.3f, 0.3f, 0.3f, 0.2f);
        
        // 수평선 그리기
        for (int i = 0; i <= GridSize.y; i++)
        {
            float z = startZ + i * CellSize;
            Vector3 startPos = new Vector3(startX, 0, z);
            Vector3 endPos = new Vector3(endX, 0, z);
            UnityEditor.Handles.DrawLine(startPos, endPos);
        }
        
        // 수직선 그리기
        for (int i = 0; i <= GridSize.x; i++)
        {
            float x = startX + i * CellSize;
            Vector3 startPos = new Vector3(x, 0, startZ);
            Vector3 endPos = new Vector3(x, 0, endZ);
            UnityEditor.Handles.DrawLine(startPos, endPos);
        }
        
        // 점유된 셀 표시
        UnityEditor.Handles.color = new Color(1f, 0.3f, 0.3f, 0.3f);
        foreach (var kvp in _occupiedCells)
        {
            if (kvp.Value)
            {
                Vector2Int cell = kvp.Key;
                Vector3 pos = GridToWorldPosition(cell);
                float halfSize = CellSize * 0.5f;
                Vector3 p1 = new Vector3(pos.x - halfSize, 0, pos.z - halfSize);
                Vector3 p2 = new Vector3(pos.x + halfSize, 0, pos.z - halfSize);
                Vector3 p3 = new Vector3(pos.x + halfSize, 0, pos.z + halfSize);
                Vector3 p4 = new Vector3(pos.x - halfSize, 0, pos.z + halfSize);
                
                UnityEditor.Handles.DrawLine(p1, p2);
                UnityEditor.Handles.DrawLine(p2, p3);
                UnityEditor.Handles.DrawLine(p3, p4);
                UnityEditor.Handles.DrawLine(p4, p1);
            }
        }
        #endif
    }
}
