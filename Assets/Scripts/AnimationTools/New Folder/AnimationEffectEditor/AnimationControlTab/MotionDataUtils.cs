using UnityEngine;

public static class MotionDataUtils
{
    public static void LoadAndApplyMotionData(GameObject model, string clipName, float normalizedTime)
    {
        if (model == null || string.IsNullOrEmpty(clipName)) return;

        var motionDataAsset = RootMotionEditorManager.Instance.GetMotionDataAssetForAutoApply(model, clipName);

        if (motionDataAsset != null)
        {
            var motionData = motionDataAsset.GetMotionData(clipName);

            if (motionData != null && motionData.keyframes.Count > 0)
            {
                RootMotionEditorManager.Instance.ApplyMotionDataAtTime(model, motionData, normalizedTime);
            }
        }
    }
}