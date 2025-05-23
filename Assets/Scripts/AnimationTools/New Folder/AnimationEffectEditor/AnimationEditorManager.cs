// AnimationEditorManager.cs
using UnityEngine;
using System.Collections.Generic;
using UnityEditor;

public class AnimationEditorManager : Singleton<AnimationEditorManager>
{
    public List<GameObject> LoadedModels { get; private set; } = new List<GameObject>();

    // 단일 선택 모델(이전 호환성 유지)
    public GameObject SelectedModel => SelectedModels.Count > 0 ? SelectedModels[0] : null;

    // 다중 선택 모델 리스트
    public List<GameObject> SelectedModels { get; private set; } = new List<GameObject>();

    public void SelectModel(GameObject model)
    {
        if (model != null && LoadedModels.Contains(model))
        {
            GameObject previousSelection = SelectedModels.Count > 0 ? SelectedModels[0] : null;
        
            SelectedModels.Clear();
            SelectedModels.Add(model);
        
            // 모델 선택이 변경되었으면 알림
            if (previousSelection != model)
            {
                NotifyModelSelectionChanged(model);
            }
        }
    }

    private void NotifyModelSelectionChanged(GameObject model)
    {
#if UNITY_EDITOR
        // 애니메이션 편집기 윈도우 찾기
        UnityEditor.EditorWindow window = UnityEditor.EditorWindow.GetWindow<AnimationEditorToolWindow>(false, "Animation Editor Tool", false);
        if (window is AnimationEditorToolWindow editorWindow)
        {
            editorWindow.OnModelSelectionChanged(model);
        }
#endif
    }


    public void OnSequencePlaybackStarted(GameObject model)
    {
        // 시퀀스 재생 시작 시 호출
        var window = EditorWindow.GetWindow<AnimationEditorToolWindow>();
        if (window && window.SequenceTab != null)
        {
            window.Repaint();
        }
    }

    public void OnSequenceItemChanged(GameObject model, int newItemIndex)
    {
        // 시퀀스 아이템이 변경될 때 호출
        var window = EditorWindow.GetWindow<AnimationEditorToolWindow>();
        if (window && window.SequenceTab != null)
        {
            window.Repaint();
        }
    }
    // 다중 선택 관련 메서드들
    public void AddToSelection(GameObject model)
    {
        if (model != null && LoadedModels.Contains(model) && !SelectedModels.Contains(model))
        {
            SelectedModels.Add(model);
        }
    }

    public void RemoveFromSelection(GameObject model)
    {
        if (model != null)
        {
            SelectedModels.Remove(model);
        }
    }

    public void ToggleSelection(GameObject model)
    {
        if (model != null && LoadedModels.Contains(model))
        {
            if (SelectedModels.Contains(model))
            {
                SelectedModels.Remove(model);
            }
            else
            {
                SelectedModels.Add(model);
            }
        }
    }

    public bool IsSelected(GameObject model)
    {
        return model != null && SelectedModels.Contains(model);
    }

    public void ClearSelection()
    {
        SelectedModels.Clear();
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
        if (model == null)
        {
            // 주어진 모델이 null이면 리스트에서 null 값 제거
            LoadedModels.RemoveAll(item => item == null);
            SelectedModels.RemoveAll(item => item == null);
            return;
        }

        LoadedModels.Remove(model);
        SelectedModels.Remove(model);
    }

    public void DeleteSelectedModels()
    {
        if (SelectedModels.Count > 0)
        {
            List<GameObject> modelsToDelete = new List<GameObject>(SelectedModels);

            foreach (GameObject modelToDelete in modelsToDelete)
            {
                if (modelToDelete != null)
                {
                    // 그리드 셀 해제
                    GridSystem gridSystem = GridSystem.Instance;
                    Vector2Int gridPos = gridSystem.WorldToGridPosition(modelToDelete.transform.position);
                    gridSystem.ReleaseCell(gridPos);

                    // 모델 제거
                    LoadedModels.Remove(modelToDelete);
                    Object.DestroyImmediate(modelToDelete);
                }
            }

            SelectedModels.Clear();
        }
    }

    public List<GameObject> GetAllModelsInScene()
    {
        return new List<GameObject>(LoadedModels);
    }
}