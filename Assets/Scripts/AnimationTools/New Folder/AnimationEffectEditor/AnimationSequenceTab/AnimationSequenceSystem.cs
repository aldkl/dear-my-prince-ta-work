using System.Collections.Generic;
using UnityEngine;

public interface IAnimationSequenceSystem
{
    void PlaySequence(GameObject model, List<AnimationSequenceTab.SequenceItem> sequence);
    void PauseSequence(GameObject model, bool isPaused);
    void StopSequence(GameObject model);
    void SaveSequence(GameObject model, List<AnimationSequenceTab.SequenceItem> sequence);
    List<AnimationSequenceTab.SequenceItem> LoadSequence(GameObject model);
    bool IsPlayingSequence(GameObject model);
    int GetCurrentSequenceItemIndex(GameObject model);
    float GetCurrentSequenceTime(GameObject model);
}

public class AnimationSequenceSystem
{
    private static IAnimationSequenceSystem _instance;

    public static IAnimationSequenceSystem Instance
    {
        get
        {
            if (_instance == null)
            {
#if UNITY_EDITOR
                if (!Application.isPlaying)
                {
                    _instance = new EditorAnimationSequenceController();
                }
                else
#endif
                {
                    _instance = new RuntimeAnimationSequenceController();
                }
            }
            return _instance;
        }
    }

    // 인스턴스 재설정 (테스트 등의 목적으로 사용)
    public static void ResetInstance()
    {
        _instance = null;
    }
}