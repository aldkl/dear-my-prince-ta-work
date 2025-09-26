using UnityEngine;

public class DistantViewCtrl : MonoBehaviour
{
    [SerializeField] private GameObject targetObject;

    private void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Player"))
        {
            if (targetObject != null)
                targetObject.SetActive(true);
        }
    }

    private void OnTriggerExit(Collider other)
    {
        if (other.CompareTag("Player"))
        {
            if (targetObject != null)
                targetObject.SetActive(false);
        }
    }
}