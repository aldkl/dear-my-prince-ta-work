// AnimationEditorManager.cs
using UnityEngine;
using System.Collections.Generic;

public class AnimationEditorManager : Singleton<AnimationEditorManager>
{
    public List<GameObject> LoadedModels { get; private set; } = new List<GameObject>();
    public GameObject SelectedModel { get; private set; }

    public void SelectModel(GameObject model)
    {
        if (model != null && LoadedModels.Contains(model))
        {
            SelectedModel = model;
        }
    }

    public void ClearSelection()
    {
        SelectedModel = null;
    }

    public void RegisterModel(GameObject model)
    {
        if (model != null && !LoadedModels.Contains(model))
        {
            LoadedModels.Add(model);
        }
    }

    public void UnregisterModel(GameObject model)
    {
        if (model != null)
        {
            LoadedModels.Remove(model);
            if (SelectedModel == model)
            {
                SelectedModel = null;
            }
        }
    }
    
    public void DeleteSelectedModel()
    {
        if (SelectedModel != null)
        {
            GameObject modelToDelete = SelectedModel;
            LoadedModels.Remove(modelToDelete);
            
            // 그리드 셀 해제
            GridSystem gridSystem = GridSystem.Instance;
            Vector2Int gridPos = gridSystem.WorldToGridPosition(modelToDelete.transform.position);
            gridSystem.ReleaseCell(gridPos);
            
            // 오브젝트 삭제
            Object.DestroyImmediate(modelToDelete);
            SelectedModel = null;
        }
    }
    
    public List<GameObject> GetAllModelsInScene()
    {
        return new List<GameObject>(LoadedModels);
    }
}