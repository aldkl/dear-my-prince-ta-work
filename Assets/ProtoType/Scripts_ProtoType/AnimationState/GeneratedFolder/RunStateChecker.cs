using System;

public class RunStateChecker : BaseStateChecker, IStateChecker
{
    public static readonly RunState state = new RunState();
    public RunStateChecker(StateTriggerList triggerList) : base(triggerList)
    {
    }

    public bool TryChangeState()
    {
        var result = true;
        result &= (triggerList.isRunning);
        result &= (!triggerList.isJumping);
        result &= (!triggerList.isDashing);
        result &= (!triggerList.isAttacking);
        result &= (!InputManager.Instance.GetKeyDown(InputKey.Space));
        if(result)
            AnimationHandleManager.Instance.ChangeMovementState(state);
        return result;
    }
}