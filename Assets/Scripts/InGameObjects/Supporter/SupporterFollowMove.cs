using Unity.Mathematics;
using UnityEngine;

public class SupporterFollowMove : MonoBehaviour
{
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    [SerializeField] private Transform goingPosition;
    [SerializeField] private float followSpeed = 5;
    [SerializeField] private float sinMax = 2;
    
    
    void Start()
    {
        
        transform.SetParent(null);
    }

    void FixedUpdate()
    {
        Vector3 nextVec3 = Vector3.Lerp(transform.position, goingPosition.position, Time.deltaTime * followSpeed);
        transform.position = nextVec3;
        transform.position += Vector3.up * Time.deltaTime * sinMax * math.sin(Time.time);


    }
}
