using UnityEngine;
using UnityEngine.Rendering;

public class StateTriggerList: Singleton<StateTriggerList>
{
    public bool isRunning { get; private set; }
    public bool isJumping { get; private set; }
    public bool usedAllCount { get; private set; }
    public bool isGrounded { get; private set; }
    public bool isDashing { get; private set; }
    public bool isAttacking { get; private set; }
    public void SetRunning(bool value)
    {
        this.isRunning = value;
    }

    public void SetGrounded(bool value)
    {
        this.isGrounded = value;
    }

    public void SetJumping(bool value)
    {
        this.isJumping = value;
    }

    public void SetUsedAllJumpCount(bool value)
    {
        usedAllCount = value;
    }

    public void SetDashing(bool value)
    {
        this.isDashing = value;
    }
    public void SetAttacking(bool value)
    {
        this.isAttacking = value;
    }
}