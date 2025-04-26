using System;
using UnityEngine;
using UnityEngine.UI;

public class StunBar : MonoBehaviour
{ 
    [SerializeField] Slider slider;
    [SerializeField] Camera mainCamera;

    private void Awake()
    {
        slider ??= GetComponent<Slider>();
        
        if (!mainCamera)
            mainCamera = Camera.main;
    }

    private void LateUpdate()
    {
        if (mainCamera)
            transform.LookAt(transform.position + mainCamera.transform.rotation * Vector3.forward,
                mainCamera.transform.rotation * Vector3.up);
    }

    public void SetStunPoint(float percentage)
    {
        slider.value = percentage;
    }
}