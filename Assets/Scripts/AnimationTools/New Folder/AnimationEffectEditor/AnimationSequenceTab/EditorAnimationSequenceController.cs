#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

public class EditorAnimationSequenceController : IAnimationSequenceSystem
{
    // 시퀀스 재생 상태 정보
    private class SequencePlaybackInfo
    {
        public GameObject Model;
        public List<AnimationSequenceTab.SequenceItem> Sequence;
        public int CurrentItemIndex;
        public float CurrentTime;
        public bool IsPlaying;
        public bool IsPaused;
        public float LastUpdateTime;
        public float PlaybackSpeed = 1.0f;
    }

    private Dictionary<GameObject, SequencePlaybackInfo> _playingSequences = new Dictionary<GameObject, SequencePlaybackInfo>();
    private Dictionary<GameObject, List<AnimationSequenceTab.SequenceItem>> _savedSequences = new Dictionary<GameObject, List<AnimationSequenceTab.SequenceItem>>();
    private bool _isUpdating = false;

    public void PlaySequence(GameObject model, List<AnimationSequenceTab.SequenceItem> sequence)
    {
        if (model == null || sequence == null || sequence.Count == 0) return;

        // 이미 일반 애니메이션이 재생 중이면 중지
        AnimationControlSystem.Instance.StopAnimation(model);

        // 시퀀스 재생 정보 설정
        if (!_playingSequences.TryGetValue(model, out var playbackInfo))
        {
            playbackInfo = new SequencePlaybackInfo
            {
                Model = model,
                Sequence = new List<AnimationSequenceTab.SequenceItem>(sequence),
                CurrentItemIndex = 0,
                CurrentTime = 0f,
                IsPlaying = true,
                IsPaused = false,
                LastUpdateTime = (float)EditorApplication.timeSinceStartup,
                PlaybackSpeed = 1.0f
            };
            _playingSequences[model] = playbackInfo;
        }
        else
        {
            playbackInfo.Sequence = new List<AnimationSequenceTab.SequenceItem>(sequence);
            playbackInfo.CurrentItemIndex = 0;
            playbackInfo.CurrentTime = 0f;
            playbackInfo.IsPlaying = true;
            playbackInfo.IsPaused = false;
            playbackInfo.LastUpdateTime = (float)EditorApplication.timeSinceStartup;
        }

        // 첫 번째 아이템 재생
        PlayCurrentItem(model, playbackInfo);

        // 업데이트 루프 시작
        if (!_isUpdating)
        {
            EditorApplication.update += OnEditorUpdate;
            _isUpdating = true;
        }
    }

    public void PauseSequence(GameObject model, bool isPaused)
    {
        if (model == null || !_playingSequences.TryGetValue(model, out var playbackInfo)) return;

        playbackInfo.IsPaused = isPaused;

        // 현재 재생 중인 애니메이션도 일시정지
        AnimationControlSystem.Instance.PauseAnimation(model, isPaused);

        if (!isPaused)
        {
            playbackInfo.LastUpdateTime = (float)EditorApplication.timeSinceStartup;
        }
    }

    public void StopSequence(GameObject model)
    {
        if (model == null) return;

        // 애니메이션 중지
        AnimationControlSystem.Instance.StopAnimation(model);

        // 시퀀스 정보 제거
        _playingSequences.Remove(model);

        // 모든 파티클 효과 제거
        ClearParticlesForModel(model);

        // 업데이트 루프 체크
        CheckAndUpdateEditorLoop();
    }

    public void SaveSequence(GameObject model, List<AnimationSequenceTab.SequenceItem> sequence)
    {
        if (model == null) return;

        // 메모리에 저장
        _savedSequences[model] = new List<AnimationSequenceTab.SequenceItem>(sequence);

        // EditorPrefs에 저장
        string modelId = model.GetInstanceID().ToString();
        int itemCount = sequence.Count;
        EditorPrefs.SetInt("AnimSequence_Count_" + modelId, itemCount);

        for (int i = 0; i < itemCount; i++)
        {
            var item = sequence[i];
            string prefix = "AnimSequence_" + modelId + "_" + i + "_";

            EditorPrefs.SetString(prefix + "Clip", item.AnimationClip);
            EditorPrefs.SetBool(prefix + "Loop", item.Loop);
            EditorPrefs.SetFloat(prefix + "TransitionTime", item.TransitionTime);
            EditorPrefs.SetInt(prefix + "WrapMode", (int)item.WrapMode);

            // 파티클 인덱스 저장
            EditorPrefs.SetInt(prefix + "ParticleCount", item.LinkedParticleIndices.Count);
            for (int j = 0; j < item.LinkedParticleIndices.Count; j++)
            {
                EditorPrefs.SetInt(prefix + "Particle_" + j, item.LinkedParticleIndices[j]);
            }
        }
    }

    public List<AnimationSequenceTab.SequenceItem> LoadSequence(GameObject model)
    {
        if (model == null) return new List<AnimationSequenceTab.SequenceItem>();

        // 이미 로드된 시퀀스가 있으면 반환
        if (_savedSequences.TryGetValue(model, out var savedSequence))
        {
            return new List<AnimationSequenceTab.SequenceItem>(savedSequence);
        }

        // EditorPrefs에서 로드
        string modelId = model.GetInstanceID().ToString();
        int itemCount = EditorPrefs.GetInt("AnimSequence_Count_" + modelId, 0);

        var sequence = new List<AnimationSequenceTab.SequenceItem>();
        for (int i = 0; i < itemCount; i++)
        {
            string prefix = "AnimSequence_" + modelId + "_" + i + "_";

            var item = new AnimationSequenceTab.SequenceItem
            {
                AnimationClip = EditorPrefs.GetString(prefix + "Clip", ""),
                Loop = EditorPrefs.GetBool(prefix + "Loop", false),
                TransitionTime = EditorPrefs.GetFloat(prefix + "TransitionTime", 0.2f),
                WrapMode = (WrapMode)EditorPrefs.GetInt(prefix + "WrapMode", (int)WrapMode.Default),
                LinkedParticleIndices = new List<int>()
            };

            // 파티클 인덱스 로드
            int particleCount = EditorPrefs.GetInt(prefix + "ParticleCount", 0);
            for (int j = 0; j < particleCount; j++)
            {
                item.LinkedParticleIndices.Add(EditorPrefs.GetInt(prefix + "Particle_" + j, -1));
            }

            sequence.Add(item);
        }

        // 메모리에 캐시
        _savedSequences[model] = new List<AnimationSequenceTab.SequenceItem>(sequence);

        return sequence;
    }

    public bool IsPlayingSequence(GameObject model)
    {
        return model != null && _playingSequences.TryGetValue(model, out var info) && info.IsPlaying;
    }

    public int GetCurrentSequenceItemIndex(GameObject model)
    {
        if (model == null || !_playingSequences.TryGetValue(model, out var info)) return -1;
        return info.CurrentItemIndex;
    }

    public float GetCurrentSequenceTime(GameObject model)
    {
        if (model == null || !_playingSequences.TryGetValue(model, out var info)) return 0f;
        return info.CurrentTime;
    }

    private void PlayCurrentItem(GameObject model, SequencePlaybackInfo playbackInfo)
    {
        if (playbackInfo.CurrentItemIndex >= playbackInfo.Sequence.Count) return;

        var currentItem = playbackInfo.Sequence[playbackInfo.CurrentItemIndex];

        // 이전의 모든 파티클 비활성화 (시퀀스 전환 시 깔끔하게)
        ClearAllParticlesForModel(model);

        // 애니메이션 재생
        AnimationControlSystem.Instance.PlayAnimation(model, currentItem.AnimationClip);
        AnimationControlSystem.Instance.SetAnimationWrapMode(model, currentItem.WrapMode);
        AnimationControlSystem.Instance.SetAnimationSpeed(model, playbackInfo.PlaybackSpeed);
        AnimationControlSystem.Instance.SetAnimationTime(model, 0f); // 항상 처음부터 재생

        // 파티클 효과 재생
        PlayParticlesForCurrentItem(model, playbackInfo);
    
        // 디버그 로그 추가
        Debug.Log($"시퀀스 아이템 재생: {playbackInfo.CurrentItemIndex} - {currentItem.AnimationClip}");
    }

// 모델의 모든 파티클 비활성화 메소드 추가
    private void ClearAllParticlesForModel(GameObject model)
    {
        if (model == null || !_playingSequences.TryGetValue(model, out var playbackInfo)) return;

        foreach (var item in playbackInfo.Sequence)
        {
            var particles = ParticleEffectSystem.Instance.GetParticleEffects(model, item.AnimationClip);
            foreach (var particle in particles)
            {
                if (particle.ParticleInstance != null)
                {
                    particle.ParticleInstance.SetActive(false);
                }
            }
        }
    }
// 클립 전환 시 파티클 정리 (애니메이션 전환을 위한 특수 메서드)
private void CleanupParticlesForTransition(GameObject model, string nextClipName)
{
    if (model == null) return;
    
    // 현재 애니메이션 시간 정보
    float currentAnimTime = 0f;
    float nextClipDuration = AnimationUtils.GetAnimationClipLength(model, nextClipName);
    
    // 다음 클립에 속하지 않는 파티클만 정리
    if (_playingSequences.TryGetValue(model, out var playbackInfo))
    {
        // 모든 시퀀스 아이템 순회
        foreach (var item in playbackInfo.Sequence)
        {
            // 다음 재생될 클립과 다른 클립의 파티클만 처리
            if (item.AnimationClip != nextClipName)
            {
                var particles = ParticleEffectSystem.Instance.GetParticleEffects(model, item.AnimationClip);
                float clipDuration = AnimationUtils.GetAnimationClipLength(model, item.AnimationClip);
                
                foreach (var particle in particles)
                {
                    if (particle.ParticleInstance != null)
                    {
                        var ps = particle.ParticleInstance.GetComponent<ParticleSystem>();
                        if (ps != null)
                        {
                            // 파티클 유효 시간 계산 (normalizedTime + duration)
                            float startTime = particle.NormalizedTime * clipDuration;
                            float particleDelay = particle.Delay;
                            
                            // 파티클 시스템의 최대 수명 가져오기
                            float particleLifetime = 0f;
                            if (ps.main.startLifetime.mode == ParticleSystemCurveMode.Constant)
                            {
                                particleLifetime = ps.main.startLifetime.constant;
                            }
                            else if (ps.main.startLifetime.mode == ParticleSystemCurveMode.TwoConstants)
                            {
                                particleLifetime = ps.main.startLifetime.constantMax;
                            }
                            else
                            {
                                particleLifetime = 5.0f; // 기본값
                            }
                            
                            // 파티클 시스템의 총 지속 시간
                            float particleDuration = ps.main.duration;
                            
                            // 파티클 종료 시간 계산
                            float endTime = startTime + particleDelay + 
                                           (particle.Loop ? float.MaxValue : Mathf.Max(particleLifetime, particleDuration));
                            
                            // 파티클이 아직 진행 중인지 확인
                            bool shouldKeepAlive = false;
                            
                            // 1. 루프된 파티클이면 계속 유지
                            if (particle.Loop && ps.isPlaying)
                            {
                                shouldKeepAlive = false;  // 루프 파티클은 새 애니메이션에서 다시 시작하도록 제거
                            }
                            // 2. 비루프 파티클이고 아직 재생중이면, 끝나는 시간이 충분히 가까운지 확인
                            else if (!particle.Loop && ps.isPlaying)
                            {
                                float remainingTime = endTime - currentAnimTime;
                                shouldKeepAlive = remainingTime < 2.0f; // 2초 이내에 끝나면 유지
                            }
                            
                            if (!shouldKeepAlive)
                            {
                                // 유지할 필요 없는 파티클은 제거
                                GameObject.DestroyImmediate(particle.ParticleInstance);
                                particle.ParticleInstance = null;
                                particle.hasPlayed = false;
                            }
                        }
                        else
                        {
                            // ParticleSystem 컴포넌트가 없는 경우 제거
                            GameObject.DestroyImmediate(particle.ParticleInstance);
                            particle.ParticleInstance = null;
                            particle.hasPlayed = false;
                        }
                    }
                }
            }
        }
    }
    
    // 버그로 인해 남아있는 파티클 검사
    CheckAndCleanupOrphanedParticles(model);
}

// 고아 파티클 검사 및 정리 (시스템에 등록되지 않았거나 버그로 남아있는 파티클)
private void CheckAndCleanupOrphanedParticles(GameObject model)
{
    if (model == null) return;
    
    // 모델의 모든 자식 파티클 시스템 가져오기
    ParticleSystem[] allModelParticles = model.GetComponentsInChildren<ParticleSystem>(true);
    
    foreach (var ps in allModelParticles)
    {
        bool isManaged = false;
        GameObject particleInstance = ps.gameObject;
        
        // 이 파티클이 ParticleEffectSystem에서 관리하는 파티클인지 확인
        if (_playingSequences.TryGetValue(model, out var playbackInfo))
        {
            foreach (var item in playbackInfo.Sequence)
            {
                var particles = ParticleEffectSystem.Instance.GetParticleEffects(model, item.AnimationClip);
                foreach (var particle in particles)
                {
                    if (particle.ParticleInstance == particleInstance)
                    {
                        isManaged = true;
                        break;
                    }
                }
                
                if (isManaged) break;
            }
        }
        
        // 관리되지 않는 파티클이고 이름에 "(Clone)"이 포함되어 있으면 제거
        if (!isManaged && particleInstance.name.Contains("(Clone)"))
        {
            Debug.LogWarning($"고아 파티클 발견 및 제거: {particleInstance.name}", particleInstance);
            GameObject.DestroyImmediate(particleInstance);
        }
    }
}

    // 현재 아이템의 파티클 재생 (개선된 버전)
private void PlayParticlesForCurrentItem(GameObject model, SequencePlaybackInfo playbackInfo)
{
    if (playbackInfo.CurrentItemIndex >= playbackInfo.Sequence.Count) return;
    
    var currentItem = playbackInfo.Sequence[playbackInfo.CurrentItemIndex];
    string clipName = currentItem.AnimationClip;

    // 현재 클립의 연결된 파티클만 활성화
    var currentParticles = ParticleEffectSystem.Instance.GetParticleEffects(model, clipName);
    for (int i = 0; i < currentParticles.Count; i++)
    {
        bool shouldPlay = currentItem.LinkedParticleIndices.Contains(i);
        if (shouldPlay)
        {
            // NormalizedTime이 0인 파티클만 즉시 재생 
            // (다른 파티클은 나중에 애니메이션 진행에 따라 재생됨)
            if (currentParticles[i].NormalizedTime <= 0.001f)
            {
                if (currentParticles[i].ParticleInstance == null)
                {
                    ParticleUpdater.UpdateParticlesAtTime(model, clipName, 0f);
                }
                else
                {
                    // 기존 인스턴스 활성화하고 초기화
                    currentParticles[i].ParticleInstance.SetActive(true);
                    
                    var ps = currentParticles[i].ParticleInstance.GetComponent<ParticleSystem>();
                    if (ps != null)
                    {
                        // 파티클 시스템 리셋
                        ps.Stop(true);
                        ps.Clear();
                        ps.Play(true);
                    }
                }
                
                // 재생 상태 초기화
                currentParticles[i].hasPlayed = true;
                currentParticles[i].lastTimeSeen = 0f;
            }
            else
            {
                // NormalizedTime이 0이 아닌 파티클은 아직 재생하지 않음
                currentParticles[i].hasPlayed = false;
                currentParticles[i].lastTimeSeen = -1f;
            }
        }
        else if (currentParticles[i].ParticleInstance != null)
        {
            // 연결되지 않은 파티클은 비활성화
            currentParticles[i].ParticleInstance.SetActive(false);
        }
    }
}

    private void ClearParticlesForModel(GameObject model)
    {
        if (model == null || !_playingSequences.TryGetValue(model, out var playbackInfo)) return;

        foreach (var item in playbackInfo.Sequence)
        {
            var particles = ParticleEffectSystem.Instance.GetParticleEffects(model, item.AnimationClip);
            foreach (var particle in particles)
            {
                if (particle.ParticleInstance != null)
                {
                    GameObject.DestroyImmediate(particle.ParticleInstance);
                    particle.ParticleInstance = null;
                    particle.hasPlayed = false;
                }
            }
        }
    }

   private void OnEditorUpdate()
{
    var currentTime = (float)EditorApplication.timeSinceStartup;
    var modelsToRemove = new List<GameObject>();

    foreach (var kvp in _playingSequences)
    {
        var model = kvp.Key;
        var playbackInfo = kvp.Value;

        if (model == null)
        {
            modelsToRemove.Add(model);
            continue;
        }

        if (playbackInfo.IsPlaying && !playbackInfo.IsPaused)
        {
            // 델타 타임 계산
            float deltaTime = currentTime - playbackInfo.LastUpdateTime;
            playbackInfo.LastUpdateTime = currentTime;

            // 현재 아이템 정보
            if (playbackInfo.CurrentItemIndex >= playbackInfo.Sequence.Count)
            {
                modelsToRemove.Add(model);
                continue;
            }

            var currentItem = playbackInfo.Sequence[playbackInfo.CurrentItemIndex];
            var clipLength = AnimationUtils.GetAnimationClipLength(model, currentItem.AnimationClip);
            
            // 애니메이션 상태 업데이트
            var animState = AnimationControlSystem.Instance.GetAnimationState(model);
            if (animState != null)
            {
                playbackInfo.CurrentTime = animState.NormalizedTime;

                // 현재 애니메이션이 끝났는지 확인
                if (!currentItem.Loop && animState.NormalizedTime >= 0.95f)
                {
                    // 다음 아이템으로 이동
                    playbackInfo.CurrentItemIndex++;

                    // 모든 아이템 재생 완료 시
                    if (playbackInfo.CurrentItemIndex >= playbackInfo.Sequence.Count)
                    {
                        // 시퀀스 처음으로 돌아가기
                        playbackInfo.CurrentItemIndex = 0;
                    }

                    // 현재 애니메이션 정지
                    AnimationControlSystem.Instance.StopAnimation(model);
                    
                    // 모든 파티클 효과 정리 (중요!)
                    ClearAllParticlesForModel(model);
                    
                    PlayCurrentItem(model, playbackInfo);
                    
                    // 시퀀스 상태 변경 통지
                    if (AnimationEditorManager.Instance != null)
                    {
                        AnimationEditorManager.Instance.OnSequenceItemChanged(model, playbackInfo.CurrentItemIndex);
                    }
                }
                else
                {
                    // 일반 업데이트 - 타임라인이 진행 중일 때 파티클 업데이트
                    UpdateParticlesForCurrentItem(model, playbackInfo);
                }
            }
        }
    }

    // 삭제할 모델 처리
    foreach (var model in modelsToRemove)
    {
        StopSequence(model);
    }

    // 업데이트 루프 체크
    CheckAndUpdateEditorLoop();
}

    private void UpdateParticlesForCurrentItem(GameObject model, SequencePlaybackInfo playbackInfo)
    {
        if (playbackInfo.CurrentItemIndex >= playbackInfo.Sequence.Count) return;

        var currentItem = playbackInfo.Sequence[playbackInfo.CurrentItemIndex];
        string clipName = currentItem.AnimationClip;
    
        // 현재 시간 가져오기
        float currentTime = AnimationControlSystem.Instance.GetNormalizedTime(model);
    
        // 현재 재생 중인 파티클만 업데이트
        ParticleUpdater.UpdateParticlesAtTime(model, clipName, currentTime);
    }

    private void CheckAndUpdateEditorLoop()
    {
        bool anyPlaying = false;
        foreach (var kvp in _playingSequences)
        {
            if (kvp.Value.IsPlaying)
            {
                anyPlaying = true;
                break;
            }
        }

        if (!anyPlaying && _isUpdating)
        {
            EditorApplication.update -= OnEditorUpdate;
            _isUpdating = false;
        }
    }
}
#endif