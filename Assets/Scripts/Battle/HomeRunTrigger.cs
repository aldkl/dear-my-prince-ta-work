using System;
using Cysharp.Threading.Tasks;
using LogSystem;
using UnityEngine;

public class HomeRunTrigger : MonoBehaviour
{
    [SerializeField] Animator animator;
    [SerializeField] private Collider col;
    private void OnTriggerEnter(Collider other)
    {
        if (other.TryGetComponent<CatchableMonster>(out CatchableMonster catchableMonster))
        {
            if (catchableMonster.GetCurrentState() == MonsterCatchState.Pulling)
            {
                if(catchableMonster.TryGetComponent(out Smash smash))
                {
                    MovementInputHandler playerInputSystem = GetComponentInParent<MovementInputHandler>();
                    if (playerInputSystem != null) playerInputSystem.StopGettingDashInput("Homren");
                   
                    var eventFunc = animator.GetBehaviour<AnimationCallBack>();
                    if (eventFunc != null)
                        eventFunc.SetEndEvent(EndHomrenEvent);


                    col.enabled = false;
                    var rb = catchableMonster.GetRigidbody();
                    rb.linearVelocity = Vector3.zero;
                    AnimationUtil.SetTrigger(animator, ParamHash.THomeRun);
                    DelayUtils.DelaySeconds(0.3f,()=>
                    {
                        CameraShakeEffect.Instance.StartShake(1f);
                        //여기서 홈런 타격 사운드 들어가야함 TODO: 나중에 홈런타격으로 수정 필요
                        FMODManager.Instance.PlayOneShot("event:/Master/SFX/Skill/SFX_PC_Catch/SFX_PC_Catch_Homerun", FMODPlus.AudioType.SFX, transform.position);
                        GameConfig.Inst.StartContinuousHitLag(0.05f);
                        smash.KnockOut(transform.position + Vector3.up + Vector3.forward * 5);
                        DelayUtils.DelaySeconds(0.3f,()=>
                        {
                            GameConfig.Inst.StopContinuousHitLag();
                            DelayUtils.DelaySeconds(2.0f, () =>
                            {
                                MonsterPoolManager.Instance.ReturnToPool(smash.gameObject);
                                smash.IsKnockedOut = false;
                                //여기서 반짝 사운드 들어가야함
                                //FMODManager.Instance.PlayOneShot("event:/Master/SFX/Skill/SFX_PC_Catch", FMODPlus.AudioType.SFX,"Catch_Type", 8, transform.position);
                                
                                //여기서 반짝 이펙트 들어갈 수 있으면 들어가야함
                                col.enabled = true;
                            }).Forget();
                        },ignoreTimeScale:true).Forget();
                    }).Forget();
                }   
            }
        }
    }

    private void EndHomrenEvent() {
        MovementInputHandler playerInputSystem = GetComponentInParent<MovementInputHandler>();
        if (playerInputSystem != null) playerInputSystem.StartGettingDashInput("Homren");
    }

}
