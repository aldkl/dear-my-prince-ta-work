using System;
using UnityEngine;

public class AnimationCallBack : StateMachineBehaviour
{
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    private Action AniEndEvent;


    public void SetEndEvent(Action callbackFunc)
    {
        AniEndEvent = callbackFunc;
    }    


    public override void OnStateExit(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
    {
        base.OnStateExit(animator, stateInfo, layerIndex);

        AniEndEvent?.Invoke();
        AniEndEvent = null;
    }


}
