using UnityEngine;
using System.Collections;
using Cysharp.Threading.Tasks;
using DG.Tweening;
using LogSystem;
using Unity.Behavior;

// MonsterBase를 상속받은 Ira 클래스
public class IraMonster : MonsterBase
{
    [SerializeField] private ParticleSystem hitEffect;
    [SerializeField] private ParticleSystem deathEffect;
    [SerializeField] private ParticleSystem StunEffect;
    
    // IraMonster.cs에 추가:
    private void FixedUpdate()
    {
        Move();
        
        float currentPercent = (CurrentHealth / (float)MaxHealth) * 100f;
        if (currentPercent <= 50 && isStunned == false && !isOnceStunned)
        {
            Stun(stunTime); //스턴 Once를 넣어서 한번만 가능하게 해뒀음 변경해야함
        }
    }


    public override void Move()
    {
        // 추적 상태일 때만 이동 처리
        if (!IsCatching && isChasing && !isStunned && !isDieing && currentSurprisingState == SurprisingState.SurprisedEnough && groundDetector.IsGrounded)
        {
            // 목표 방향 계산 (Y축은 유지)
            Vector3 direction = targetPosition - transform.position;
            direction.y = 0;
        
            if (direction.magnitude > 0.1f)
            {
                // 이동 애니메이션 재생
                //animator.SetBool("Moving", true);

                var dir = targetPosition - transform.position;
                var finalDir = new Vector3(dir.x, 0, dir.z);
                // 타겟 방향으로 이동
                rb.linearVelocity = finalDir.magnitude > 0.3 ? finalDir.normalized * moveSpeed : Vector3.zero;
            }
            else
            {
                // 목표에 도달하면 이동 애니메이션 중지
                //animator.SetBool("Moving", false);
            }
        }
        else
        {
            // 추적 중이 아니면 이동 애니메이션 중지
            //animator.SetBool("Moving", false);
        }
    }
    // 피격 구현
    public override void Hit(int damage)
    {
        TakeDamage(damage);
        // 히트 이펙트 재생
        //if (hitEffect != null)
        //    hitEffect.Play();
        meshRenderer.material.SetFloat("_FresnalValue", 1);
        
        StartCoroutine(ResetHitEffect(0.2f));
        // 히트 애니메이션 재생
        //animator.SetTrigger("Hit");d
    }
    private IEnumerator ResetHitEffect(float hitEffectDuration)
    {
        yield return new WaitForSeconds(hitEffectDuration);
        
        meshRenderer.material.SetFloat("_FresnalValue", 0);
    }
    
    
    
    // 사망 구현
    public override void Die()
    {
        // 사망 이펙트 재생
        if (deathEffect != null)
            deathEffect.Play();
        DevLog.Log(LastAttackType);
        isDieing = true;

        if (LastAttackType != LastAttackType.PlayerNormalAttack && LastAttackType != LastAttackType.None)
        {
            GetComponent<Smash>().KnockOut(BattleController.Instance.player.transform.position);
            GetComponent<BehaviorGraphAgent>().enabled = false;
            return;
        }
        // 사망 애니메이션 재생
        //animator.SetTrigger("Die");
        meshRenderer.material.DOFloat(1.0f, "_DissolveAlpha", 1.5f);
        
        // 일정 시간 후 오브젝트 파괴
        Destroy(gameObject, 1.5f);
    }


    // 공격 패턴 구현
    public override void Attack(int attackType)
    {
        // 현재 기절 상태면 공격하지 않음
        if (isStunned)
            return;
            
        // 공격 애니메이션 재생
        //animator.SetTrigger("Attack");
        // 예시 공격 패턴 (실제 구현은 더 복잡하겠지만 간단히 작성)
        StartCoroutine(AttackRoutine());
    }
    
    private IEnumerator AttackRoutine()
    {
        // 공격 준비 모션
        yield return new WaitForSeconds(0.5f);
        
        // 공격 범위 내의 플레이어 찾기
        Collider[] hitColliders = Physics.OverlapSphere(transform.position, 2f);
        foreach (var hitCollider in hitColliders)
        {
            if (hitCollider.CompareTag("Player"))
            {
                // 플레이어에게 데미지 주기
                break;
            }
        }
    }
    
    // 기절 구현
    public override void Stun(float duration)
    {
        // 이미 기절 상태라면 무시
        if (isStunned)
            return;

        StunRoutine(duration).Forget();
    }
    
    private async UniTask StunRoutine(float duration)
    {
        // 기절 상태 설정
        isStunned = true;
        isOnceStunned = true;
        
        StunEffect = await ParticleManager.Instance.PlayParticleAsync("stun", new Vector3(0.0f, 0.5f, 0.0f), Quaternion.identity, transform);
        // 기절 애니메이션 재생
        //animator.SetBool("Stunned", true);
        
        // 지정된 시간동안 대기
        await UniTask.WaitForSeconds(duration);
        
        // 기절 상태 해제
        isStunned = false;
        ParticleManager.Instance.StopParticle(StunEffect);
        //animator.SetBool("Stunned", false);
    }
    
    // 회전 구현
    public override void RotateTo(Vector3 targetDirection)
    {
        // 기절 상태면 회전하지 않음
        if (isStunned)
            return;
            
        if (targetDirection != Vector3.zero)
        {
            // 현재 방향 유지하되 x축 회전만 0으로 제한
            Vector3 currentForward = targetDirection; // 원래 목표 방향 유지
    
            // y축 회전만 적용하도록 forward 벡터 조정
            currentForward.y = 0; // x축 회전을 0으로 유지하기 위해 y값을 0으로 (수평면에 투영)
    
            // 방향이 0 벡터가 아닌지 확인
            if (currentForward.magnitude > 0.001f)
            {
                Quaternion targetRotation = Quaternion.LookRotation(currentForward);
                rb.MoveRotation(Quaternion.Slerp(rb.rotation, targetRotation, rotationSpeed * Time.fixedDeltaTime));
            }
        }
    }
    
    // 원래 위치로 돌아가는 기능 구현
    public override bool ReturnToOriginalPosition()
    {
        if (isStunned && !groundDetector.IsGrounded)
            return false;
            
        var res = ReturnRoutine();
        if(res)
            currentSurprisingState = SurprisingState.NonSurprised;
        
        return res;
    }
    public override void SetAniTrigger(string trigger)
    {
        
    }
    private bool ReturnRoutine()
    {
        // 이동 애니메이션 시작
        //animator.SetBool("Moving", true);
        
        // 원래 위치까지의 방향 계산
        Vector3 dir = originalPosition - transform.position;
        
        // 원래 위치 방향으로 회전
        RotateTo(dir.normalized);
        
        var finalDir = new Vector3(dir.x, 0, dir.z);
        var result = finalDir.magnitude > 0.5;
        if (result)
        {
           // 원래 위치로 이동
            rb.linearVelocity = finalDir.normalized * moveSpeed;
            return true;
        }
        return false;
        // 이동 애니메이션 종료
        //animator.SetBool("Moving", false);
    }
    
}