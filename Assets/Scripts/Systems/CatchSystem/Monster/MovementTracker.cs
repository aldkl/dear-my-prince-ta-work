using UnityEngine;

public class MovementTracker : MonoBehaviour
{
    private Vector3 positionLastInterval;
    private Vector3 lastSignificantDirection;
    private Vector3 calculatedVelocity;
    
    private float timeSinceLastCheck;
    
    [SerializeField] private float directionCheckInterval = 0.1f;
    [SerializeField] private float minDistanceThreshold = 0.01f;
    
    private void Awake()
    {
        positionLastInterval = transform.position;
        lastSignificantDirection = Vector3.zero;
        timeSinceLastCheck = 0f;
    }
    
    private void Update()
    {
        timeSinceLastCheck += Time.deltaTime;

        if (timeSinceLastCheck >= directionCheckInterval)
        {
            CheckMovementDirection();
            timeSinceLastCheck = 0f;
        }
    }
    
    private void CheckMovementDirection()
    {
        Vector3 currentPosition = transform.position;
        Vector3 displacement = currentPosition - positionLastInterval;
        float distance = displacement.magnitude;

        calculatedVelocity = displacement / directionCheckInterval;

        if (distance >= minDistanceThreshold)
        {
            lastSignificantDirection = displacement.normalized;
        }

        positionLastInterval = currentPosition;
    }

    public void SetDirection(Vector3 direction)
    {
        if (direction.magnitude > 0)
        {
            lastSignificantDirection = direction.normalized;
        }
    }

    public Vector3 GetCalculatedVelocity() => calculatedVelocity;

    public Vector3 GetDirection() => lastSignificantDirection;

    public float GetSpeed() => calculatedVelocity.magnitude;
}