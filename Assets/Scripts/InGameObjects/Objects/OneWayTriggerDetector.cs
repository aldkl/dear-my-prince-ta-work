using UnityEngine;

[RequireComponent(typeof(BoxCollider))]
public class OneWayTriggerDetector : MonoBehaviour
{
    private OneWayPlatform parentPlatform;
    
    public void SetupPlatform(OneWayPlatform platform)
    {
        parentPlatform = platform;
    }
    
    private void OnTriggerEnter(Collider other)
    {
        if (parentPlatform != null)
        {
            parentPlatform.HandleTriggerEnter(other);
        }
    }
    
    private void OnTriggerExit(Collider other)
    {
        if (parentPlatform != null)
        {
            parentPlatform.HandleTriggerExit(other);
        }
    }
}