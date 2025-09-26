using UnityEngine;

public class DistantViewCtrl : MonoBehaviour
{
    [SerializeField] private GameObject[] targetObjects;
    [SerializeField] private int activeIndex = 0;

    private void SetActiveOnly(int index)
    {
        for (int i = 0; i < targetObjects.Length; i++)
        {
            if (targetObjects[i] != null)
                targetObjects[i].SetActive(i == index);
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Player"))
        {
            SetActiveOnly(activeIndex);
        }
    }

    private void OnTriggerExit(Collider other)
    {
        if (other.CompareTag("Player"))
        {
            // 나가면 전부 끔
            foreach (var obj in targetObjects)
            {
                if (obj != null)
                    obj.SetActive(false);
            }
        }
    }
}