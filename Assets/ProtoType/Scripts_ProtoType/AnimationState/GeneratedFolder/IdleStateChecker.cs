using System;

public class IdleStateChecker : BaseStateChecker, IStateChecker
{
    public IdleStateChecker(StateTriggerList triggerList) : base(triggerList)
    {
    }

    public bool TryChangeState()
    {
        var result = true;
        result &= (!triggerList.isRunning);
        result &= (!triggerList.isJumping);
        result &= (!triggerList.isDashing);
        result &= (!triggerList.isAttacking);
        result &= (!InputManager.Instance.GetKeyDown(InputKey.Space));
        if(result)
            AnimationHandleManager.Instance.ChangeMovementState(new IdleState());
        return result;
    }
}