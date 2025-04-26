using System;
using Cysharp.Threading.Tasks;
using UnityEngine;

[CreateAssetMenu(fileName = "GameConfig", menuName = "Singletons/GameConfig")]
public class GameConfig : SingletonSO<GameConfig>
{
    public float hitLagTimeScale = 0.1f;
    public float hitLagCoolTime = 0.2f;
    public float hitLagWaitingTime = 0.5f;
    
    private bool isHitLagActive = false;
    
    // 히트 래그 활성화 여부 체크 메서드
    public bool CanTriggerHitLag() => !isHitLagActive;
    
    // 히트 래그 타이머 실행 메서드
    public async UniTask TriggerHitLag()
    {
        if (isHitLagActive)
            return;
            
        isHitLagActive = true;
        
        // 타임스케일 적용
        Time.timeScale = hitLagTimeScale;
        
        // 지정된 시간만큼 대기
        await UniTask.Delay(TimeSpan.FromSeconds(hitLagCoolTime), ignoreTimeScale: true);
        
        // 타임스케일 복원
        Time.timeScale = 1f;
        
        // 추가 대기 시간 (재트리거 방지)
        await UniTask.Delay(TimeSpan.FromSeconds(hitLagWaitingTime - hitLagCoolTime), ignoreTimeScale: true);
        
        isHitLagActive = false;
    }
}
