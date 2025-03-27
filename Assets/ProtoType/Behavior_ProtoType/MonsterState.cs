using System;
using Unity.Behavior;

[BlackboardEnum]
public enum MonsterState
{
    Idle,
	Attack,
	Move,
	Hit,
	Die,
	Fall,
	Jump
}
