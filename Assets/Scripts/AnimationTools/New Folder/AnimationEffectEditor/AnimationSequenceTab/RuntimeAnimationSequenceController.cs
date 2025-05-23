using System.Collections.Generic;
using UnityEngine;

public class RuntimeAnimationSequenceController : IAnimationSequenceSystem
{
    // 이 구현체는 런타임 모드에서 사용됩니다.
    // 에디터 모드에 비해 간소화된 구현이지만 필요한 기능은 제공합니다.
    
    private Dictionary<GameObject, List<AnimationSequenceTab.SequenceItem>> _sequences = new Dictionary<GameObject, List<AnimationSequenceTab.SequenceItem>>();
    private Dictionary<GameObject, int> _playingIndices = new Dictionary<GameObject, int>();
    
    public void PlaySequence(GameObject model, List<AnimationSequenceTab.SequenceItem> sequence)
    {
        if (model == null || sequence == null || sequence.Count == 0) return;
        
        _sequences[model] = new List<AnimationSequenceTab.SequenceItem>(sequence);
        _playingIndices[model] = 0;
        
        PlayCurrentItem(model);
    }
    
    public void PauseSequence(GameObject model, bool isPaused)
    {
        if (model == null) return;
        AnimationControlSystem.Instance.PauseAnimation(model, isPaused);
    }
    
    public void StopSequence(GameObject model)
    {
        if (model == null) return;
        AnimationControlSystem.Instance.StopAnimation(model);
        _playingIndices.Remove(model);
    }
    
    public void SaveSequence(GameObject model, List<AnimationSequenceTab.SequenceItem> sequence)
    {
        if (model == null) return;
        _sequences[model] = new List<AnimationSequenceTab.SequenceItem>(sequence);
    }
    
    public List<AnimationSequenceTab.SequenceItem> LoadSequence(GameObject model)
    {
        if (model == null || !_sequences.TryGetValue(model, out var sequence))
        {
            return new List<AnimationSequenceTab.SequenceItem>();
        }
        return new List<AnimationSequenceTab.SequenceItem>(sequence);
    }
    
    public bool IsPlayingSequence(GameObject model)
    {
        if (model == null) return false;
        return _playingIndices.ContainsKey(model);
    }
    
    public int GetCurrentSequenceItemIndex(GameObject model)
    {
        if (model == null || !_playingIndices.TryGetValue(model, out var index)) return -1;
        return index;
    }
    
    public float GetCurrentSequenceTime(GameObject model)
    {
        if (model == null) return 0f;
        return AnimationControlSystem.Instance.GetNormalizedTime(model);
    }
    
    private void PlayCurrentItem(GameObject model)
    {
        if (model == null || !_sequences.TryGetValue(model, out var sequence)) return;
        if (!_playingIndices.TryGetValue(model, out var index)) return;
        
        if (index >= sequence.Count) return;
        
        var item = sequence[index];
        AnimationControlSystem.Instance.PlayAnimation(model, item.AnimationClip);
        AnimationControlSystem.Instance.SetAnimationWrapMode(model, item.WrapMode);
    }
}