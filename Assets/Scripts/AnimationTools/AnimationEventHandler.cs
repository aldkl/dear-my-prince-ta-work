using System;
using System.Collections.Generic;
using UnityEngine;
using Cysharp.Threading.Tasks;
using System.Threading;

public struct DelayedEventInfo
{
    public Action action;
    public float delay;

    public DelayedEventInfo(Action action, float delay)
    {
        this.action = action;
        this.delay = delay;
    }
}

public class AnimationEventManager : MonoBehaviour
{
    private static AnimationEventManager _instance;
    public static AnimationEventManager Instance
    {
        get
        {
            if (_instance == null)
            {
                _instance = FindObjectOfType<AnimationEventManager>();
                
                if (_instance == null)
                {
                    GameObject managerObject = new GameObject("AnimationEventManager");
                    _instance = managerObject.AddComponent<AnimationEventManager>();
                    DontDestroyOnLoad(managerObject);
                }
            }
            return _instance;
        }
    }

    // 애니메이터 인스턴스와 상태 이름별 이벤트 매핑
    private Dictionary<int, Dictionary<string, List<DelayedEventInfo>>> _eventsByAnimator = 
        new Dictionary<int, Dictionary<string, List<DelayedEventInfo>>>();
    
    // 취소 토큰 관리 (애니메이터 인스턴스 ID와 상태 이름별)
    private Dictionary<int, Dictionary<string, CancellationTokenSource>> _cancellationTokens = 
        new Dictionary<int, Dictionary<string, CancellationTokenSource>>();

    [SerializeField]
    private bool debugMode = false;

    private void Awake()
    {
        if (_instance != null && _instance != this)
        {
            Destroy(gameObject);
            return;
        }
        
        _instance = this;
        DontDestroyOnLoad(gameObject);
    }

    private void OnDestroy()
    {
        foreach (var animatorTokens in _cancellationTokens.Values)
        {
            foreach (var cts in animatorTokens.Values)
            {
                cts.Cancel();
                cts.Dispose();
            }
        }
        _cancellationTokens.Clear();
    }

    public void RegisterEvent(Animator animator, string stateName, Action action, float delay = 0f)
    {
        int animatorId = animator.GetInstanceID();
        
        if (!_eventsByAnimator.TryGetValue(animatorId, out var stateEvents))
        {
            stateEvents = new Dictionary<string, List<DelayedEventInfo>>();
            _eventsByAnimator[animatorId] = stateEvents;
        }

        if (!stateEvents.TryGetValue(stateName, out var events))
        {
            events = new List<DelayedEventInfo>();
            stateEvents[stateName] = events;
        }

        events.Add(new DelayedEventInfo(action, delay));
        
        if (debugMode)
        {
            Debug.Log($"Registered event for animator '{animator.gameObject.name}' state '{stateName}' with delay {delay}s");
        }
    }

    public void UnregisterEvent(Animator animator, string stateName, Action action)
    {
        int animatorId = animator.GetInstanceID();
        
        if (_eventsByAnimator.TryGetValue(animatorId, out var stateEvents) &&
            stateEvents.TryGetValue(stateName, out var events))
        {
            events.RemoveAll(e => e.action == action);
        }
    }

    public void NotifyStateEntered(Animator animator, string stateName)
    {
        int animatorId = animator.GetInstanceID();
        
        if (debugMode)
        {
            Debug.Log($"Animator '{animator.gameObject.name}' entered state: {stateName}");
        }
        
        if (_eventsByAnimator.TryGetValue(animatorId, out var stateEvents) &&
            stateEvents.TryGetValue(stateName, out var events))
        {
            CancelAnimatorStateTask(animatorId, stateName);
            
            var cts = new CancellationTokenSource();
            
            if (!_cancellationTokens.TryGetValue(animatorId, out var stateTokens))
            {
                stateTokens = new Dictionary<string, CancellationTokenSource>();
                _cancellationTokens[animatorId] = stateTokens;
            }
            stateTokens[stateName] = cts;
            
            ExecuteEventsAsync(events, cts.Token, animator, stateName).Forget();
        }
    }

    private void CancelAnimatorStateTask(int animatorId, string stateName)
    {
        if (_cancellationTokens.TryGetValue(animatorId, out var stateTokens) &&
            stateTokens.TryGetValue(stateName, out var cts))
        {
            cts.Cancel();
            cts.Dispose();
            stateTokens.Remove(stateName);
        }
    }

    public void CancelAllAnimatorTasks(Animator animator)
    {
        int animatorId = animator.GetInstanceID();
        
        if (_cancellationTokens.TryGetValue(animatorId, out var stateTokens))
        {
            foreach (var cts in stateTokens.Values)
            {
                cts.Cancel();
                cts.Dispose();
            }
            stateTokens.Clear();
        }
    }

    private async UniTaskVoid ExecuteEventsAsync(
        List<DelayedEventInfo> events, 
        CancellationToken cancellationToken, 
        Animator animator,
        string stateName)
    {
        foreach (DelayedEventInfo eventInfo in events)
        {
            if (eventInfo.action == null) continue;
            
            try
            {
                if (eventInfo.delay > 0)
                {
                    if (debugMode)
                    {
                        Debug.Log($"Waiting {eventInfo.delay}s for event on animator '{animator.gameObject.name}' state '{stateName}'");
                    }
                    
                    await UniTask.Delay(
                        TimeSpan.FromSeconds(eventInfo.delay), 
                        cancellationToken: cancellationToken
                    );
                    
                    if (animator == null || !animator.gameObject.activeInHierarchy)
                    {
                        Debug.LogWarning($"Animator was destroyed before executing delayed action");
                        return;
                    }
                }
                
                if (debugMode)
                {
                    Debug.Log($"Executing event for animator '{animator.gameObject.name}' state '{stateName}'");
                }
                
                eventInfo.action.Invoke();
            }
            catch (OperationCanceledException)
            {
                if (debugMode)
                {
                    Debug.Log($"Animation event execution was canceled for animator '{animator.gameObject.name}' state '{stateName}'");
                }
                return;
            }
            catch (Exception ex)
            {
                Debug.LogError($"Error executing animation event: {ex.Message}");
            }
        }
    }

    public void ClearAllEvents()
    {
        foreach (var animatorTokens in _cancellationTokens.Values)
        {
            foreach (var cts in animatorTokens.Values)
            {
                cts.Cancel();
                cts.Dispose();
            }
        }
        _cancellationTokens.Clear();
        
        _eventsByAnimator.Clear();
    }
}