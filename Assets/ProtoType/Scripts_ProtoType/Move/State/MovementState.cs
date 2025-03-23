using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.PlayerLoop;

public interface IMovementState
{
    void HandleInput();
    void ExecuteMovement(AnimationStateContext ctx);
    void HandleAnimation(AnimationStateContext ctx);
    void SetTriggered();
}

public class IdleState : IMovementState
{
    public void HandleInput()
    {
        foreach (var checkerType in StateCheckerTypeManager.stateCheckerTypes)
        {
            var checker = StateCheckers.GetChecker(checkerType);
            if (checker.TryChangeState())
                return;
        }
    }

    public void ExecuteMovement(AnimationStateContext ctx)
    {
        // Do nothing
    }

    public void HandleAnimation(AnimationStateContext ctx)
    {
        if (AnimationUtil.ReapeatAnimation(ctx, AnimationHash.IDLE)) 
            return;

        AnimationUtil.TryGetAndChangeAnimState(ctx, AnimationHash.IDLE);

    }

    public void SetTriggered()
    {
        
    }
}

public class RunState : IMovementState
{
    public void HandleInput()
    {
        foreach (var checkerType in StateCheckerTypeManager.stateCheckerTypes)
        {
            var checker = StateCheckers.GetChecker(checkerType);
            if (checker.TryChangeState())
                return;
        }
    }

    public void ExecuteMovement(AnimationStateContext ctx)
    {
        // Do nothing
    }

    public void HandleAnimation(AnimationStateContext ctx)
    {
        if (AnimationUtil.ReapeatAnimation(ctx, AnimationHash.RUN)) 
            return;

        AnimationUtil.TryGetAndChangeAnimState(ctx, AnimationHash.RUN);

    }

    public void SetTriggered()
    {
    }
}


public class JumpState : IMovementState
{
    private bool triggered = false;
    public void HandleInput()
    {
        foreach (var checkerType in StateCheckerTypeManager.stateCheckerTypes)
        {
            var checker = StateCheckers.GetChecker(checkerType);
            if (checker.TryChangeState())
                return;
        }
    }

    public void ExecuteMovement(AnimationStateContext ctx)
    {
        // Do nothing
    }

    public void HandleAnimation(AnimationStateContext ctx)
    {
        if (triggered)
        {
            AnimationUtil.TryGetAndChangeAnimState(ctx, AnimationHash.JUMP);
            triggered = false;
        }
    }

    public void SetTriggered()
    {
        triggered = true;
    }
}

public class DashState : IMovementState
{
    private bool triggered = false;
    public void HandleInput()
    {
        foreach (var checkerType in StateCheckerTypeManager.stateCheckerTypes)
        {
            var checker = StateCheckers.GetChecker(checkerType);
            if (checker.TryChangeState())
                return;
        }
    }

    public void ExecuteMovement(AnimationStateContext ctx)
    {
        // Do nothing
    }

    public void HandleAnimation(AnimationStateContext ctx)
    {
        if (AnimationUtil.ReapeatAnimation(ctx, AnimationHash.DASH)) 
            return;

        AnimationUtil.TryGetAndChangeAnimState(ctx, AnimationHash.DASH);

    }
    public void SetTriggered()
    {
    }
}


public class AttackState : IMovementState
{
    private bool triggered = false;
    public void HandleInput()
    {
        foreach (var checkerType in StateCheckerTypeManager.stateCheckerTypes)
        {
            var checker = StateCheckers.GetChecker(checkerType);
            if (checker.TryChangeState())
                return;
        }
    }

    public void ExecuteMovement(AnimationStateContext ctx)
    {
        // Do nothing
    }

    public void HandleAnimation(AnimationStateContext ctx)
    {
        if (AnimationUtil.ReapeatAnimation(ctx, AnimationHash.ATTACK)) 
            return;

        AnimationUtil.TryGetAndChangeAnimState(ctx, AnimationHash.ATTACK);

    }
    public void SetTriggered()
    {
    }
}