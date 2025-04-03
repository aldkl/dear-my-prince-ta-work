using UnityEngine;
using System;
using System.Collections;
using LogSystem;

[RequireComponent(typeof(Rigidbody), typeof(Collider))]
public class CatchableMonster : MonoBehaviour, IManualTriggerReceiver
{
    [SerializeField] private CatchMonsterSO parameters;
    
    private Rigidbody rb;
    private Collider monsterCollider;
    private float stunEndTime;
    private bool isCaught = false;
    private MonsterBase monsterBase; // MonsterHealth 대신 MonsterBase 참조

    public MonsterWallDetector WallDetector { get; private set; }
    public MonsterDamageHandler DamageHandler { get; private set; }
    public MonsterCatchMovementHandler MovementHandler { get; private set; }
    public MonsterKnockBackHandler KnockBackHandler { get; private set; }

    private BasicThrow throwHandler;
    public Action OnVisualFeedback;

    private void Awake()
    {
        rb = GetComponent<Rigidbody>();
        monsterCollider = GetComponent<Collider>();

        monsterBase = GetComponent<MonsterBase>(); // MonsterHealth 대신 MonsterBase 가져오기
        WallDetector = gameObject.AddComponent<MonsterWallDetector>();
        DamageHandler = gameObject.AddComponent<MonsterDamageHandler>();
        MovementHandler = gameObject.AddComponent<MonsterCatchMovementHandler>();
        KnockBackHandler = gameObject.AddComponent<MonsterKnockBackHandler>();
        throwHandler = gameObject.AddComponent<BasicThrow>();

        DamageHandler.Initialize(this, monsterBase, throwHandler); // MonsterHealth 대신 MonsterBase 전달
        MovementHandler.Initialize(this, rb, WallDetector);
        KnockBackHandler.Initialize(this, rb, MovementHandler);

        if (parameters != null)
        {
            SetSO(parameters);
        }
    }

    public void SetSO(CatchMonsterSO newParameters)
    {
        parameters = newParameters;
        WallDetector.SetSO(parameters);
        DamageHandler.SetSO(parameters);
        MovementHandler.SetSO(parameters);
        KnockBackHandler.SetSO(parameters);
        throwHandler.SetSO(parameters);
    }
    
    public bool CanBeCaught() => IsAlive();
    public bool IsAlive() => monsterBase != null && monsterBase.IsAlive();
    public bool IsCaught() => isCaught;
    public Rigidbody GetRigidbody() => rb;
    public Collider GetCollider() => monsterCollider;
    
    public void OnCaught()
    {
        isCaught = true;
        stunEndTime = Time.time + (parameters != null ? parameters.StunDuration : 5f);
        
        rb.useGravity = false;
        rb.collisionDetectionMode = CollisionDetectionMode.Continuous;
        monsterCollider.isTrigger = true;
        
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
        
        WallDetector.SetIgnoredLayers(layers);
    }
    
    public void OnReleased(bool wasThrown)
    {
        isCaught = false;
        
        rb.useGravity = true;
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
        for (float t = 0.1f; t < 1; t += Time.deltaTime * 2f)
        {
            Time.timeScale = t;
            yield return null;
            if (t > 1f)
            {
                Time.timeScale = 1f;
                Time.fixedDeltaTime = 0.02f;
                yield break;
            }
        }
    }

    public void OnManualTriggerEnter(Collider other, TriggerInteractionType type)
    {
        if (!isCaught) 
            return;
        
        if (type == TriggerInteractionType.Sender)
            return;
        
        if (!other.TryGetComponent(out CatchableMonster targetMonster))
            return;

        Time.timeScale = 0.05f;
        Time.fixedDeltaTime = 0.02f * Time.timeScale;
        StartCoroutine(SetTimeScale());
        // 중앙값 속도 계산
        float medianSpeed = MovementHandler.GetSpeed();
        
        // DamageHandler에 중앙값 속도 전달
        DamageHandler.HandleCollision(other, targetMonster, medianSpeed);
    }

    public void OnManualTriggerExit(Collider other, TriggerInteractionType type)
    {
        //Do nothing
    }
}