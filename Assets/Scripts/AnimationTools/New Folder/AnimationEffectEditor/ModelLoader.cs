using UnityEngine;
using System.Collections.Generic;

#if UNITY_EDITOR
using UnityEditor;
#endif

public class ModelLoader
{
    private GridSystem _gridSystem;

    public ModelLoader(GridSystem gridSystem)
    {
        _gridSystem = gridSystem;
    }

    public GameObject LoadModel(string modelPath)
    {
#if UNITY_EDITOR
        return AssetDatabaseUtility.LoadAssetAtPath(modelPath);
#else
        return null;
#endif
    }

    public List<string> SearchModelsInProject(string searchQuery)
    {
#if UNITY_EDITOR
        string[] searchIn = new string[] { "Assets" };
        string[] extensions = new string[] { ".fbx", ".prefab", ".obj" };
        return AssetDatabaseUtility.FindAssets(searchQuery, searchIn, extensions);
#else
        return new List<string>();
#endif
    }

    // ModelLoader.cs의 InstantiateModelOnGrid 메서드 수정
    public GameObject InstantiateModelOnGrid(GameObject modelPrefab)
    {
        if (modelPrefab == null)
        {
            Debug.LogError("모델 프리팹이 null입니다.");
            return null;
        }

        // 다음 가용 위치 얻기
        Vector2Int gridPos = _gridSystem.FindNextAvailableGridPosition();
        Vector3 position = _gridSystem.GridToWorldPosition(gridPos);
    
        // 모델 인스턴스화
        GameObject instance = GameObject.Instantiate(modelPrefab, position, Quaternion.identity);
        instance.name = modelPrefab.name;
    
        // ModelController 컴포넌트 추가
        ModelController controller = instance.GetComponent<ModelController>();
        if (controller == null)
        {
            controller = instance.AddComponent<ModelController>();
        }
    
        // 초기 위치와 회전 설정
        controller.SetInitialTransform(position, 0f); // 초기 회전은 0도로 설정
    
        // 그리드 셀 점유 표시 및 컨트롤러에 그리드 위치 저장
        _gridSystem.OccupyCell(gridPos);
        controller.SetGridPosition(gridPos);
    
        return instance;
    }
}