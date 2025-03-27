using UnityEngine;
using System.Linq;
using Unity.Behavior;

public class MonsterFSM : MonoBehaviour
{
    
    private Transform target;
    private BehaviorGraphAgent behaviorGraphAgent;

    public void Setup(Transform target, GameObject[] waypoints)
    {
        this.target = target;
        behaviorGraphAgent = GetComponent<BehaviorGraphAgent>();
        
        behaviorGraphAgent.SetVariableValue("PatrolPoints", waypoints.ToList());
    }
    
}
