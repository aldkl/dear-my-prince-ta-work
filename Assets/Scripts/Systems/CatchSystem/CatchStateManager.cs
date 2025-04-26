using System;
using UnityEngine;

public class CatchStateManager : MonoBehaviourSingleton<CatchStateManager>
{
    [SerializeField] private LayerMask ignoredLayers;
    
    public event Action<CatchableMonster> OnCatchStarted;
    public event Action OnCatchEnded;
    
    public CatchableMonster CurrentCaughtMonster { get; private set; }
    public bool IsCatching { get; private set; }
    
    private void Update()
    {
        if (IsCatching && (CurrentCaughtMonster == null || !CurrentCaughtMonster.CanBeCaught()))
        {
            EndCatch(false);
        }
    }
    
    public void StartCatch(CatchableMonster monster)
    {
        CurrentCaughtMonster = monster;
        IsCatching = true;
        
        // 충돌 레이어 설정
        monster.SetIgnoredLayers(ignoredLayers);
        
        // 몬스터 캐치 시작
        monster.OnCaught();
        
        OnCatchStarted?.Invoke(monster);
    }
    
    public void EndCatch(bool wasThrown)
    {
        if (CurrentCaughtMonster != null)
        {
            CurrentCaughtMonster.OnReleased(wasThrown);
            CurrentCaughtMonster = null;
        }
        
        IsCatching = false;
        OnCatchEnded?.Invoke();
    }
    
    public void SetIgnoredLayers(LayerMask layers)
    {
        ignoredLayers = layers;
        
        // 이미 캐치 중이라면 현재 몬스터에도 적용
        if (IsCatching && CurrentCaughtMonster != null)
        {
            CurrentCaughtMonster.SetIgnoredLayers(ignoredLayers);
        }
    }
}