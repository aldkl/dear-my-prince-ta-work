using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

public class MotionDataAssetManager
{
    private MotionDataAsset _originalAsset;

    public MotionDataAsset SelectedAsset { get; }

    public MotionDataAssetManager()
    {
        SelectedAsset = MotionDataAsset.GetTempAsset();
    }

    // 에셋 선택 다이얼로그 표시
    public void SelectMotionDataAsset(Action<MotionDataAsset> onAssetSelected)
    {
        var title = "MotionDataAsset 선택";
        var message = "MotionDataAsset을 선택해주세요.";

        // 정보 다이얼로그 표시
        EditorUtility.DisplayDialog(title, message, "확인");

        // 에셋 선택창 표시
        var controlID = EditorGUIUtility.GetControlID(FocusType.Passive);
        EditorGUIUtility.ShowObjectPicker<MotionDataAsset>(_originalAsset, false, "t:MotionDataAsset", controlID);

        // 에디터 업데이트 이벤트 등록 (에셋 선택 결과 처리)
        EditorApplication.update += () =>
        {
            if (Event.current.commandName == "ObjectSelectorClosed" &&
                EditorGUIUtility.GetObjectPickerControlID() == controlID)
            {
                var asset = EditorGUIUtility.GetObjectPickerObject() as MotionDataAsset;
                if (asset != null)
                {
                    SetSelectedMotionDataAsset(asset);
                    onAssetSelected?.Invoke(SelectedAsset);
                }

                EditorApplication.update -= EditorApplication.update;
            }
        };
    }

    // 선택된 에셋 설정
    public void SetSelectedMotionDataAsset(MotionDataAsset asset)
    {
        if (asset != null)
        {
            _originalAsset = asset;
            SelectedAsset.CopyFrom(_originalAsset);
        }
    }

    // 키프레임 로드
    public List<float> LoadKeyframesFromAsset(MotionDataAsset asset, string clipName)
    {
        var keyframeTimes = new List<float>();

        if (asset != null)
        {
            var motionData = asset.GetMotionData(clipName);
            if (motionData != null)
                foreach (var keyframe in motionData.keyframes)
                    keyframeTimes.Add(keyframe.normalizedTime);
        }

        return keyframeTimes;
    }

    // 키프레임 저장
    public void SaveKeyframesToAsset(List<float> keyframeTimes)
    {
        if (SelectedAsset == null || _originalAsset == null) return;

        // 변경사항이 있으면 원본에 저장
        _originalAsset.CopyFrom(SelectedAsset);

        // 변경사항 저장
        EditorUtility.SetDirty(_originalAsset);
        AssetDatabase.SaveAssets();
    }

    // 변경 사항 저장 확인 다이얼로그 표시
    public bool ShowSaveConfirmDialog()
    {
        if (_originalAsset == null) return false;

        return EditorUtility.DisplayDialog(
            "변경사항 저장",
            $"{_originalAsset.name}에 변경사항을 저장하시겠습니까?",
            "저장",
            "취소"
        );
    }
}