using UnityEngine;
using System.Collections.Generic;

public class GridSystem
{
    private static GridSystem _instance;
    public static GridSystem Instance
    {
        get
        {
            if (_instance == null)
            {
                _instance = new GridSystem();
            }
            return _instance;
        }
    }

    public float CellSize { get; set; } = 1f;
    public Vector2Int GridSize { get; set; } = new Vector2Int(10, 10);
    
    private HashSet<Vector2Int> _occupiedCells = new HashSet<Vector2Int>();

    public void OccupyCell(Vector2Int gridPos)
    {
        if (IsValidGridPosition(gridPos))
        {
            _occupiedCells.Add(gridPos);
        }
    }

    public void ReleaseCell(Vector2Int gridPos)
    {
        _occupiedCells.Remove(gridPos);
    }

    public bool IsCellOccupied(Vector2Int gridPos)
    {
        return _occupiedCells.Contains(gridPos);
    }

    public bool IsValidGridPosition(Vector2Int gridPos)
    {
        return gridPos.x >= 0 && gridPos.x < GridSize.x && 
               gridPos.y >= 0 && gridPos.y < GridSize.y;
    }

    public Vector3 GridToWorldPosition(Vector2Int gridPos)
    {
        return new Vector3(
            gridPos.x * CellSize - (GridSize.x * CellSize / 2) + (CellSize / 2),
            0f,
            gridPos.y * CellSize - (GridSize.y * CellSize / 2) + (CellSize / 2)
        );
    }

    public Vector2Int WorldToGridPosition(Vector3 worldPos)
    {
        int gridX = Mathf.FloorToInt((worldPos.x + (GridSize.x * CellSize / 2)) / CellSize);
        int gridZ = Mathf.FloorToInt((worldPos.z + (GridSize.y * CellSize / 2)) / CellSize);
        
        return new Vector2Int(gridX, gridZ);
    }

    public Vector3 GetNextAvailablePosition()
    {
        Vector2Int gridPos = FindNextAvailableGridPosition();
        return GridToWorldPosition(gridPos);
    }

    public Vector2Int FindNextAvailableGridPosition()
    {
        for (int y = 0; y < GridSize.y; y++)
        {
            for (int x = 0; x < GridSize.x; x++)
            {
                Vector2Int pos = new Vector2Int(x, y);
                if (!IsCellOccupied(pos))
                {
                    return pos;
                }
            }
        }
        
        // 만약 모든 셀이 점유되어 있다면 그리드 중앙 반환
        return new Vector2Int(GridSize.x / 2, GridSize.y / 2);
    }

    public void ResetGrid()
    {
        _occupiedCells.Clear();
    }
    
public void RearrangeModels()
    {
        // 현재 모든 모델 컨트롤러 찾기
        ModelController[] controllers = GameObject.FindObjectsOfType<ModelController>();
        
        // 그리드 상태 초기화
        _occupiedCells.Clear();
        
        // 모델들을 그리드 순서대로 정렬 (왼쪽 상단부터 오른쪽 하단까지)
        System.Array.Sort(controllers, (a, b) => {
            if (a.transform.position.z != b.transform.position.z)
                return a.transform.position.z.CompareTo(b.transform.position.z);
            return a.transform.position.x.CompareTo(b.transform.position.x);
        });
        
        // 그리드에 모델들 재배치
        foreach (ModelController controller in controllers)
        {
            // 다음 사용 가능한 그리드 셀 찾기
            Vector2Int newGridPos = FindNextAvailableGridPosition();
            
            // 새 위치로 모델 이동
            Vector3 newWorldPos = GridToWorldPosition(newGridPos);
            controller.transform.position = newWorldPos;
            controller.SetInitialTransform(newWorldPos, 0f);
            
            // 그리드 정보 업데이트
            controller.SetGridPosition(newGridPos);
            OccupyCell(newGridPos);
        }
    }

    public void RebuildGridOccupancy()
    {
        _occupiedCells.Clear();
        
        // 씬에 있는 모든 ModelController 컴포넌트를 찾아 그리드 점유 상태 복원
        ModelController[] controllers = GameObject.FindObjectsOfType<ModelController>();
        
        foreach (ModelController controller in controllers)
        {
            Vector2Int gridPos = controller.GridPosition;
            if (gridPos.x >= 0 && gridPos.y >= 0)
            {
                OccupyCell(gridPos);
            }
            else
            {
                // 그리드 위치가, 설정되어 있지 않다면 현재 위치 기준으로 설정
                Vector2Int currentGridPos = WorldToGridPosition(controller.transform.position);
                controller.SetGridPosition(currentGridPos);
                OccupyCell(currentGridPos);
            }
        }
    }

    #if UNITY_EDITOR
    public void DrawGridGizmos()
    {
        Vector3 gridOrigin = new Vector3(
            -(GridSize.x * CellSize / 2),
            0f,
            -(GridSize.y * CellSize / 2)
        );
        
        // 그리드 라인 그리기
        UnityEditor.Handles.color = new Color(0.5f, 0.5f, 0.5f, 0.3f);
        
        // 가로 라인
        for (int y = 0; y <= GridSize.y; y++)
        {
            Vector3 start = gridOrigin + new Vector3(0, 0, y * CellSize);
            Vector3 end = start + new Vector3(GridSize.x * CellSize, 0, 0);
            UnityEditor.Handles.DrawLine(start, end);
        }
        
        // 세로 라인
        for (int x = 0; x <= GridSize.x; x++)
        {
            Vector3 start = gridOrigin + new Vector3(x * CellSize, 0, 0);
            Vector3 end = start + new Vector3(0, 0, GridSize.y * CellSize);
            UnityEditor.Handles.DrawLine(start, end);
        }
        
        // 점유된 셀 표시
        UnityEditor.Handles.color = new Color(1f, 0f, 0f, 0.3f);
        foreach (Vector2Int pos in _occupiedCells)
        {
            if (IsValidGridPosition(pos))
            {
                Vector3 worldPos = GridToWorldPosition(pos);
                UnityEditor.Handles.DrawWireCube(worldPos, new Vector3(CellSize, 0.01f, CellSize));
            }
        }
    }
    #endif
}