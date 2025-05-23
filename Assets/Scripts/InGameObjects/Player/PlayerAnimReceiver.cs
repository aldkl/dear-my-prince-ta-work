using UnityEngine;

public class PlayerAnimReceiver : MonoBehaviour
{
    public void AniEventOnTakeDamageEnd()
    {
        var playerMovementInput = GetComponentInParent<MovementInputHandler>();
        playerMovementInput.StartGettingMovementInput();
        playerMovementInput.StartGettingDashInput();
        playerMovementInput.StartGettingJumpInput();
        playerMovementInput.StartGettingAttackInput();
        AnimationUtil.SetBool(GetComponent<Animator>(), ParamHash.BHit,false);
    }
    public void AniEventOnTakeDamageStart()
    {
        var playerMovementInput = GetComponentInParent<MovementInputHandler>();
        playerMovementInput.StopGettingMovementInput();
        playerMovementInput.StopGettingDashInput();
        playerMovementInput.StopGettingJumpInput();
        playerMovementInput.StopGettingAttackInput();
    }
}
