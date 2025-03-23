using System;

public class AttackStateChecker : BaseStateChecker, IStateChecker
{
    public AttackStateChecker(StateTriggerList triggerList) : base(triggerList)
    {
        
    }

    public bool TryChangeState()
    {
        var result = true;
        result &= (triggerList.isAttacking);
        if(result)
            AnimationHandleManager.Instance.ChangeMovementState(new AttackState());
        return result;
    }
}