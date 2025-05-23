using UnityEngine;
#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.Animations;
#endif

public class AnimationStateDetector : StateMachineBehaviour
{
    // 디버그 모드 설정
    [SerializeField]
    private bool debugMode = false;
    
    // 오버라이드 가능하도록 처리
    [SerializeField]
    private bool ignoreStateEvents = false;

    // 상태 이름 저장 (에디터에서 설정됨)
    [SerializeField]
    private string stateName = "";

#if UNITY_EDITOR
    // Reset 메서드는 컴포넌트가 처음 추가될 때 또는 Reset 버튼이 눌렸을 때 호출됨
    public void Reset()
    {
        // 현재 StateMachineBehaviour가 어떤 상태에 추가되었는지 찾기
        AnimatorState state = FindCurrentState();
        if (state != null)
        {
            // 상태 이름을 자동으로 설정
            stateName = state.name;
            Debug.Log($"AnimationStateDetector: Automatically set state name to '{stateName}'");
            
            // 직렬화된 객체가 변경되었음을 에디터에 알림
            EditorUtility.SetDirty(this);
        }
    }

    // 현재 StateMachineBehaviour가 어떤 상태에 추가되었는지 찾는 메서드
    private AnimatorState FindCurrentState()
    {
        // 이 StateMachineBehaviour가 속한 애셋 경로 가져오기
        string assetPath = AssetDatabase.GetAssetPath(this);
        if (string.IsNullOrEmpty(assetPath))
            return null;

        // 애셋 경로에서 애니메이터 컨트롤러 로드
        AnimatorController controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(assetPath);
        if (controller == null)
            return null;

        // 모든 레이어 순회
        foreach (AnimatorControllerLayer layer in controller.layers)
        {
            // 상태 머신 내 모든, 상태와 하위 상태 머신 순회
            AnimatorState state = FindStateWithBehaviour(layer.stateMachine, this);
            if (state != null)
            {
                return state;
            }
        }

        return null;
    }

    // 상태 머신에서 특정 비헤이비어를 가진 상태 찾기
    private AnimatorState FindStateWithBehaviour(AnimatorStateMachine stateMachine, StateMachineBehaviour behaviour)
    {
        // 현재 상태 머신의 모든 상태 확인
        foreach (var childState in stateMachine.states)
        {
            AnimatorState state = childState.state;
            foreach (StateMachineBehaviour stateBehaviour in state.behaviours)
            {
                if (stateBehaviour == behaviour)
                {
                    return state;
                }
            }
        }

        // 하위 상태 머신 모두 검색
        foreach (var childStateMachine in stateMachine.stateMachines)
        {
            AnimatorState state = FindStateWithBehaviour(childStateMachine.stateMachine, behaviour);
            if (state != null)
            {
                return state;
            }
        }

        return null;
    }
#endif

    public override void OnStateEnter(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
    {
        if (ignoreStateEvents) return;
        
        if (debugMode)
        {
            Debug.Log($"Entering state: {stateName} on animator: {animator.gameObject.name}");
        }

        // 애니메이터 인스턴스와 미리 설정된 상태이름을 사용하여 이벤트 매니저에 알림
        AnimationEventManager.Instance.NotifyStateEntered(animator, stateName);
    }
}