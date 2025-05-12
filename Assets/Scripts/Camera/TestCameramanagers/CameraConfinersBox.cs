using System;
using UnityEngine;

public class CameraConfinersBox : MonoBehaviour
{
    BoxCollider boxCollider;

    private void Awake()
    {
        boxCollider = GetComponent<BoxCollider>();
    }
    private void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("CinemachineCamera"))
        {
            CameraManager.Instance.SetConfinerBox(boxCollider);
        }
    }
}
