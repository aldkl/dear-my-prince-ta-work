using UnityEngine;
using System;
using System.Collections;
using LogSystem;
public enum MonsterCatchState
{
    None,
    Shaking,
    Dragging,
    Throwing,
}
[RequireComponent(typeof(Rigidbody), typeof(Collider))]
public class CatchableMonster : MonoBehaviour, IManualTriggerReceiver
{
    [SerializeField] CatchMonsterSO _parameters;
    public CatchMonsterSO Parameters => _parameters;
    private Rigidbody rb;
    private Collider monsterCollider;
    private float stunEndTime;
    private bool isCaught = false;
    private MonsterBase monsterBase; // MonsterHealth 대신 MonsterBase 참조
    
    
    public MonsterWallDetector WallDetector { get; private set; }
    public MonsterDamageHandler DamageHandler { get; private set; }
    public MonsterCatchMovementHandler MovementHandler { get; private set; }
    public MonsterKnockBackHandler KnockBackHandler { get; private set; }
    public MovementTracker MovementTracker { get; set; }

    public BasicThrow ThrowHandler;
    public Action OnVisualFeedback;
    private MonsterCatchState currentState;

    private void Awake()
    {
        rb = GetComponent<Rigidbody>();
        monsterCollider = GetComponent<Collider>();

        monsterBase = GetComponent<MonsterBase>(); // MonsterHealth 대신 MonsterBase 가져오기
        WallDetector = gameObject.AddComponent<MonsterWallDetector>();
        DamageHandler = gameObject.AddComponent<MonsterDamageHandler>();
        MovementHandler = gameObject.AddComponent<MonsterCatchMovementHandler>();
        KnockBackHandler = gameObject.AddComponent<MonsterKnockBackHandler>();
        ThrowHandler = gameObject.AddComponent<BasicThrow>();
        MovementTracker = gameObject.AddComponent<MovementTracker>();
        
        if (Parameters != null)
            SetSO();
        
        DamageHandler.Initialize(this, monsterBase, ThrowHandler); // MonsterHealth 대신 MonsterBase 전달
        MovementHandler.Initialize(this, rb, WallDetector);
        ThrowHandler.Initialize(this, monsterCollider);
        KnockBackHandler.Initialize(this, rb, MovementHandler, MovementTracker);
    }


    public void SetSO()
    {
        WallDetector.SetSO(Parameters);
        DamageHandler.SetSO(Parameters);
        MovementHandler.SetSO(Parameters);
        KnockBackHandler.SetSO(Parameters);
        ThrowHandler.SetSO(Parameters);
    }
    
    public bool CanBeCaught() => IsAlive();
    public bool IsAlive() => monsterBase != null && monsterBase.IsAlive();
    public bool IsCaught() => isCaught;
    public Rigidbody GetRigidbody() => rb;
    public Collider GetCollider() => monsterCollider;
    
    public void OnCaught()
    {
        isCaught = true;
        stunEndTime = Time.time + (Parameters != null ? Parameters.StunDuration : 5f);
        
        rb.useGravity = false;
        rb.collisionDetectionMode = CollisionDetectionMode.Continuous;

        monsterBase.IsCatching = true;
        Debug.Log("Monster " + monsterBase.name + " caught." + monsterBase.IsCatching);
        OnVisualFeedback?.Invoke();
    }
    
    public void SetIgnoredLayers(LayerMask layers)
    {
        int layersMask = layers.value;
        
        for (int i = 0; i < 32; i++)
        {
            int layerValue = 1 << i;
            if ((layersMask & layerValue) != 0)
            {
                Physics.IgnoreLayerCollision(gameObject.layer, i, true);
            }
        }
        
        //WallDetector.SetIgnoredLayers(layers);
    }
    
    public void OnReleased(bool wasThrown)
    {
        isCaught = false;
        
        rb.useGravity = true;
        monsterBase.IsCatching = false;
        Debug.Log("IsCatching 끝!!" + monsterBase.IsCatching);
        WallDetector.Reset();
    }
    
    private void Update()
    {
        if (isCaught && Time.time > stunEndTime)
        {
            // 기절 시간 만료 이벤트 - CatchSystem에서 감지하여 처리
        }
    }

    private IEnumerator SetTimeScale()
    {
        Time.timeScale = 0.1f;
    
        while (Time.timeScale < 1f)
        {
            Time.timeScale += Time.deltaTime * 2f;
        
            if (Time.timeScale >= 1f)
            {
                Time.timeScale = 1f;
                Time.fixedDeltaTime = 0.02f;
                yield break;
            }
        
            yield return null;
        }
    }

    public void OnManualTriggerEnter(Collider other, TriggerInteractionType type)
    {
        if (type == TriggerInteractionType.Sender)
            return;
        
        if (!other.TryGetComponent(out CatchableMonster targetMonster))
            return;

        Time.timeScale = 0.05f;
        Time.fixedDeltaTime = 0.02f * Time.timeScale;
        StartCoroutine(SetTimeScale());
        // 중앙값 속도 계산
        float medianSpeed = MovementTracker.GetSpeed();
        
        // DamageHandler에 중앙값 속도 전달
        DamageHandler.HandleCollision(other, targetMonster, medianSpeed);
    }

    public void OnManualTriggerExit(Collider other, TriggerInteractionType type)
    {
        //Do nothing
    }

    public void SetCurrentState(MonsterCatchState state)
    {
        currentState = state;
    }
    
    public MonsterCatchState GetCurrentState()
    {
        switch (currentState)
        {
            case MonsterCatchState.Shaking:
                return MonsterCatchState.Shaking;
            case MonsterCatchState.Dragging:
                return MonsterCatchState.Dragging;
            case MonsterCatchState.Throwing:
                return MonsterCatchState.Throwing;
            case MonsterCatchState.None:
                return MonsterCatchState.None;
            default:
                DevLog.LogError($"Something went wrong. state: {currentState}");
                return MonsterCatchState.None;
        }
    }

}