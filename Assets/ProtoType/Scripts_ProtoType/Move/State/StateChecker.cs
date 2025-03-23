using System.Collections.Generic;
using UnityEngine;

public interface IStateChecker
{
    bool TryChangeState();
}

public static class StateCheckers
{
    public static Dictionary<StateCheckerType, IStateChecker> Checkers;

    public static IStateChecker GetChecker(StateCheckerType checkerType)
    {
        return Checkers[checkerType];
    }
    // Get All Chekcers from each/Get All Chekcesr from each

    public static void InitializeAllCheckers(StateTriggerList triggerList)
    {
        Checkers = new Dictionary<StateCheckerType, IStateChecker>
        {
            { StateCheckerType.Idle, new IdleStateChecker(triggerList) },
            { StateCheckerType.Run, new RunStateChecker(triggerList) },
            { StateCheckerType.Jump, new JumpStateChecker(triggerList) },
            { StateCheckerType.Dash, new DashStateChecker(triggerList) },
            { StateCheckerType.Attack, new AttackStateChecker(triggerList) },
        };
    }
}
