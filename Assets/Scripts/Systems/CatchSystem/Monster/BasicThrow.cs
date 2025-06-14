using UnityEngine;

public class BasicThrow : ThrowingBase
{
    private CatchableMonster monster;
    private Collider collider;

    public override void Initialize(CatchableMonster catchableMonster, Collider collider, MonsterWallDetector detector)
    {
        this.monster = catchableMonster;
        this.collider = collider;
        this.detector = detector;
    }

    protected override void StartThrowing()
    {
        this.collider.isTrigger = false;
        monster.SetCurrentState(MonsterCatchState.Throwing);
        
        base.StartThrowing();
    }
    public override void EndThrowing()
    {
        base.EndThrowing();
        monster.SetCurrentState(MonsterCatchState.None);
    }

}