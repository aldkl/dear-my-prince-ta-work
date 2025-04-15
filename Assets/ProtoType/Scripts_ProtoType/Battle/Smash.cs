using UnityEngine;
using System;
using Cysharp.Threading.Tasks;
using Random = UnityEngine.Random;

public class Smash : MonoBehaviour
{
    [SerializeField] private float knockbackForce = 15f;
    [SerializeField] private float upwardForce = 10f;
    [SerializeField] private float rotationSpeed = 720f;
    [SerializeField] private float destroyDistance = 50f;
    [SerializeField] private float xDirectionWeight = 5f;
    [SerializeField] private float zDirectionWeight = 0.2f;
    [SerializeField] private float sizeIncreaseMultiplier = 1.5f;
    [SerializeField] private float sizeIncreaseSpeed = 0.8f;
    
    private Rigidbody rb;
    private bool isKnockedOut = false;
    private Vector3 spinDirection;
    private Vector3 initialPosition;
    private Vector3 knockbackVector;
    private bool isHitStopping = false;
    private Vector3 originalScale;
    private Vector3 targetScale;
    private float scaleLerpTime = 0f;
    
    void Start()
    {
        rb = GetComponent<Rigidbody>();
        if (rb == null)
        {
            rb = gameObject.AddComponent<Rigidbody>();
        }
        initialPosition = transform.position;
        originalScale = transform.localScale;
    }
    
    void Update()
    {
        if (isKnockedOut && !isHitStopping)
        {
            rb.AddTorque(spinDirection * rotationSpeed * Time.deltaTime, ForceMode.Acceleration);
            
            if (scaleLerpTime < 1f)
            {
                scaleLerpTime += Time.deltaTime * sizeIncreaseSpeed;
                transform.localScale = Vector3.Lerp(originalScale, targetScale, scaleLerpTime);
            }
            
            if (Vector3.Distance(initialPosition, transform.position) > destroyDistance)
            {
                Destroy(gameObject);
            }
        }
    }
    
    public void KnockOut(Vector3 attackerPosition)
    {
        if (isKnockedOut) return;
        
        isKnockedOut = true;
        
        if (rb != null)
        {
            GetComponent<Collider>().isTrigger = true;
            rb.constraints = RigidbodyConstraints.None;
            rb.useGravity = false;
            rb.collisionDetectionMode = CollisionDetectionMode.Discrete;
            rb.isKinematic = false;
            
            foreach (Collider col in GetComponentsInChildren<Collider>())
            {
                col.enabled = false;
            }
            
            Vector3 fromAttacker = transform.position - attackerPosition;
            
            Vector3 xDir = fromAttacker;
            xDir.y = Random.Range(0f, 3f);
            xDir.z = -zDirectionWeight;
            Debug.Log($"Attacker at: {attackerPosition}, My position: {transform.position}, Direction X: {xDir}");
            
            Vector3 knockDirection = xDir.normalized;
            
            spinDirection = Random.insideUnitSphere;
            
            knockbackVector = knockDirection * knockbackForce + Vector3.up * upwardForce;
            
            originalScale = transform.localScale;
            targetScale = originalScale * sizeIncreaseMultiplier;
            scaleLerpTime = 0f;
            
            ApplyHitStopAsync().Forget();
        }
    }
    
    private async UniTaskVoid ApplyHitStopAsync()
    {
        isHitStopping = true;
        
        Vector3 tempScale = originalScale * 0.8f;
        transform.localScale = tempScale;
        
        if (GameConfig.Inst.CanTriggerHitLag())
        {
            await GameConfig.Inst.TriggerHitLag();
        }
        else
        {
            await UniTask.Delay(TimeSpan.FromSeconds(0.1f), ignoreTimeScale: true);
        }
        
        transform.localScale = originalScale;
        rb.AddForce(knockbackVector, ForceMode.Impulse);
        
        isHitStopping = false;
    }
    
    void OnBecameInvisible()
    {
        if (isKnockedOut && !isHitStopping)
        {
            Destroy(gameObject);
        }
    }
    
    private void OnDrawGizmos()
    {
        if (isKnockedOut && knockbackVector != Vector3.zero)
        {
            Gizmos.color = Color.red;
            Gizmos.DrawRay(transform.position, knockbackVector.normalized * 3f);
        }
    }
}