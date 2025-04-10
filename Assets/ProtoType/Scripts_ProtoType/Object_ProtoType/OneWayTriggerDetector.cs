using UnityEngine;
public class OneWayTriggerDetector : MonoBehaviour
{
    private OneWayPlatform parentPlatform;
    private BoxCollider platformCollider;
    
    public void SetupPlatform(OneWayPlatform platform, BoxCollider collider)
    {
        parentPlatform = platform;
        platformCollider = collider;
    }
    
    private void OnTriggerStay(Collider other)
    {
        if (parentPlatform != null && other.CompareTag("Player"))
        {
            parentPlatform.CheckCollisionDirection(other);
        }
    }
}