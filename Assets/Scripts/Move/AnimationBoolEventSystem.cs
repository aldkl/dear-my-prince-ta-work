using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;

namespace AnimationEventSystem
{
    /// <summary>
    /// 애니메이션 Bool 이벤트 어트리뷰트
    /// </summary>
    [AttributeUsage(AttributeTargets.Method, AllowMultiple = true)]
    public class AnimationBoolEventAttribute : Attribute
    {
        public string PropertyName { get; }
        public bool OnRisingEdge { get; }
        public bool OnFallingEdge { get; }
        
        /// <summary>
        /// Rising Edge (false → true) 이벤트
        /// </summary>
        public AnimationBoolEventAttribute(string propertyName)
        {
            PropertyName = propertyName;
            OnRisingEdge = true;
            OnFallingEdge = false;
        }
        
        /// <summary>
        /// 세밀한 엣지 제어
        /// </summary>
        public AnimationBoolEventAttribute(string propertyName, bool onRising, bool onFalling)
        {
            PropertyName = propertyName;
            OnRisingEdge = onRising;
            OnFallingEdge = onFalling;
        }
    }

    /// <summary>
    /// 통합된 애니메이션 Bool 이벤트 시스템
    /// PlayerAnimValueReceiver 기능을 포함하여 애니메이션이 직접 값을 변경
    /// </summary>
    [RequireComponent(typeof(Animator))]
    public class AnimationBoolEventSystem : MonoBehaviour
    {
        [Header("Target Objects")]
        [SerializeField] private List<GameObject> eventTargetObjects = new List<GameObject>();
        
        [Header("Animation Bool Values - Player")]
        public bool PlayerController_IsAttacking = false;
        public bool PlayerController_IsComboAttackCheck = false;
        public bool PlayerController_IsNextAniChange = false;
        public bool PlayerController_IsHit = false;
        public bool PlayerController_IsWallJump = false;
        [Header("Animation Bool Values - Nuovo")]
        public bool MonsterController_IsAttacking = false;
        public bool MonsterController_IsHitting = false;
        
        
        
        
        
        [Header("Animation Bool Values - Objects")]
        public bool ObjectController_IsEndBreakWall = false;
        [Header("Debug")]
        [SerializeField] private bool enableDebugLog = false;
        [SerializeField] private bool showCurrentStates = false;
        
        private Animator animator;
        private Dictionary<string, BoolProperty> properties;
        private List<EventBinding> eventBindings;
        private bool isInitialized = false;
        
        /// <summary>
        /// Bool 프로퍼티 정보
        /// </summary>
        private class BoolProperty
        {
            public string name;
            public Func<bool> getter;
            public bool currentValue;
            public bool previousValue;
            public float lastChangeTime;
            public int lastChangeFrame;
            
            public bool HasRisingEdge() => !previousValue && currentValue;
            public bool HasFallingEdge() => previousValue && !currentValue;
            public bool HasChanged() => previousValue != currentValue;
        }
        
        /// <summary>
        /// 이벤트 바인딩 정보
        /// </summary>
        private class EventBinding
        {
            public string propertyName;
            public bool onRisingEdge;
            public bool onFallingEdge;
            public Action callback;
            public string debugInfo;
            public GameObject targetObject;
        }

        private void Reset()
        {
            // 애니메이터 자동 할당
            animator = GetComponent<Animator>();
            
            // 현재 게임오브젝트를 기본 타겟으로 추가
            if (!eventTargetObjects.Contains(gameObject))
            {
                eventTargetObjects.Add(gameObject);
            }
        }

        private void Awake()
        {
            InitializeSystem();
        }

        private void InitializeSystem()
        {
            if (isInitialized) return;
            
            // 애니메이터 자동 찾기
            if (animator == null)
                animator = GetComponent<Animator>();
            
            if (animator == null)
            {
                Debug.LogError($"[AnimationBoolEvent] Animator not found on {gameObject.name}");
                enabled = false;
                return;
            }
            
            // 프로퍼티 캐싱
            CacheProperties();
            
            // 이벤트 자동 바인딩
            AutoBindEvents();
            
            isInitialized = true;
            
            if (enableDebugLog)
                Debug.Log($"[AnimationBoolEvent] Initialized with {properties.Count} properties and {eventBindings.Count} events");
        }

        /// <summary>
        /// Bool 프로퍼티 자동 탐색 및 캐싱
        /// </summary>
        private void CacheProperties()
        {
            properties = new Dictionary<string, BoolProperty>();
            var thisType = GetType();
            
            // Field 탐색 - public bool 필드들을 찾음
            var fields = thisType.GetFields(BindingFlags.Public | BindingFlags.Instance);
            foreach (var field in fields)
            {
                if (field.FieldType == typeof(bool))
                {
                    var fieldCopy = field; // 클로저 캡처 방지
                    var property = new BoolProperty
                    {
                        name = field.Name,
                        getter = () => (bool)fieldCopy.GetValue(this)
                    };
                    properties[field.Name] = property;
                }
            }
            
            // Property 탐색 - public bool 프로퍼티들을 찾음
            var props = thisType.GetProperties(BindingFlags.Public | BindingFlags.Instance);
            foreach (var prop in props)
            {
                if (prop.PropertyType == typeof(bool) && prop.CanRead)
                {
                    var propCopy = prop; // 클로저 캡처 방지
                    var property = new BoolProperty
                    {
                        name = prop.Name,
                        getter = () => (bool)propCopy.GetValue(this)
                    };
                    properties[prop.Name] = property;
                }
            }
            
            // 초기값 설정
            foreach (var prop in properties.Values)
            {
                prop.currentValue = prop.getter();
                prop.previousValue = prop.currentValue;
            }
            
            if (enableDebugLog)
                Debug.Log($"[AnimationBoolEvent] Found {properties.Count} bool properties: {string.Join(", ", properties.Keys)}");
        }

        /// <summary>
        /// 어트리뷰트 기반 자동 이벤트 바인딩
        /// </summary>
        private void AutoBindEvents()
        {
            eventBindings = new List<EventBinding>();
            
            // 등록된 모든 타겟 오브젝트에서 이벤트 메서드 검색
            foreach (var targetObj in eventTargetObjects)
            {
                if (targetObj == null) continue;
                
                var components = targetObj.GetComponents<MonoBehaviour>();
                
                foreach (var component in components)
                {
                    var type = component.GetType();
                    var methods = type.GetMethods(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
                    
                    foreach (var method in methods)
                    {
                        var attributes = method.GetCustomAttributes<AnimationBoolEventAttribute>(false);
                        
                        foreach (var attr in attributes)
                        {
                            // 프로퍼티가 존재하는지 확인
                            if (!properties.ContainsKey(attr.PropertyName))
                            {
                                Debug.LogWarning($"[AnimationBoolEvent] Property '{attr.PropertyName}' not found for method '{method.Name}' on {targetObj.name}");
                                continue;
                            }
                            
                            // 이벤트 바인딩 생성
                            var binding = new EventBinding
                            {
                                propertyName = attr.PropertyName,
                                onRisingEdge = attr.OnRisingEdge,
                                onFallingEdge = attr.OnFallingEdge,
                                callback = (Action)Delegate.CreateDelegate(typeof(Action), component, method),
                                debugInfo = $"{targetObj.name}.{type.Name}.{method.Name}",
                                targetObject = targetObj
                            };
                            
                            eventBindings.Add(binding);
                        }
                    }
                }
            }
            
            if (enableDebugLog)
                Debug.Log($"[AnimationBoolEvent] Found {eventBindings.Count} event bindings across {eventTargetObjects.Count} objects");
        }

        /// <summary>
        /// LateUpdate에서 애니메이션 이후 bool 값 체크
        /// 프레임 스킵이 발생해도 변화를 감지
        /// </summary>
        private void LateUpdate()
        {
            if (!isInitialized) return;
            
            UpdatePropertyStates();
            ProcessEvents();
            
            if (showCurrentStates)
                ShowDebugStates();
        }

        /// <summary>
        /// 모든 bool 프로퍼티 상태 업데이트
        /// </summary>
        private void UpdatePropertyStates()
        {
            foreach (var prop in properties.Values)
            {
                prop.previousValue = prop.currentValue;
                prop.currentValue = prop.getter();
                
                // 상태 변화 시 타임스탬프 기록
                if (prop.HasChanged())
                {
                    prop.lastChangeTime = Time.time;
                    prop.lastChangeFrame = Time.frameCount;
                }
            }
        }

        /// <summary>
        /// 등록된 이벤트 처리
        /// </summary>
        private void ProcessEvents()
        {
            foreach (var binding in eventBindings)
            {
                // 타겟 오브젝트가 활성화되어 있는지 확인
                if (binding.targetObject == null || !binding.targetObject.activeInHierarchy)
                    continue;
                
                if (!properties.TryGetValue(binding.propertyName, out var prop))
                    continue;
                
                bool shouldTrigger = false;
                string edgeType = "";
                
                if (binding.onRisingEdge && prop.HasRisingEdge())
                {
                    shouldTrigger = true;
                    edgeType = "Rising";
                }
                else if (binding.onFallingEdge && prop.HasFallingEdge())
                {
                    shouldTrigger = true;
                    edgeType = "Falling";
                }
                
                if (shouldTrigger)
                {
                    try
                    {
                        binding.callback.Invoke();
                        
                        if (enableDebugLog)
                        {
                            var animState = GetCurrentAnimationInfo();
                            Debug.Log($"[AnimationBoolEvent] {binding.propertyName} {edgeType} → {binding.debugInfo} " +
                                    $"(Frame: {Time.frameCount}, Animation: {animState})");
                        }
                    }
                    catch (Exception e)
                    {
                        Debug.LogError($"[AnimationBoolEvent] Error in {binding.debugInfo}: {e.Message}");
                    }
                }
            }
        }

        /// <summary>
        /// 현재 애니메이션 정보 가져오기 (디버깅용)
        /// </summary>
        private string GetCurrentAnimationInfo()
        {
            if (animator == null) return "No Animator";
            
            var stateInfo = animator.GetCurrentAnimatorStateInfo(0);
            var clipInfo = animator.GetCurrentAnimatorClipInfo(0);
            
            if (clipInfo.Length > 0)
            {
                var clipName = clipInfo[0].clip.name;
                var normalizedTime = stateInfo.normalizedTime;
                var frame = Mathf.FloorToInt(normalizedTime * clipInfo[0].clip.frameRate);
                return $"{clipName} @ frame {frame}";
            }
            
            return "Unknown";
        }

        /// <summary>
        /// 디버그 상태 표시
        /// </summary>
        private void ShowDebugStates()
        {
            var activeStates = new List<string>();
            
            foreach (var prop in properties.Values)
            {
                if (prop.currentValue)
                {
                    var duration = Time.time - prop.lastChangeTime;
                    activeStates.Add($"{prop.name} ({duration:F2}s)");
                }
            }
            
            if (activeStates.Count > 0)
            {
                Debug.Log($"[AnimationBoolEvent] Active: {string.Join(", ", activeStates)}");
            }
        }

        /// <summary>
        /// 수동으로 이벤트 등록 (런타임)
        /// </summary>
        public void RegisterEvent(string propertyName, Action onRising = null, Action onFalling = null, GameObject targetObject = null)
        {
            if (!properties.ContainsKey(propertyName))
            {
                Debug.LogWarning($"[AnimationBoolEvent] Property '{propertyName}' not found");
                return;
            }
            
            if (targetObject == null) targetObject = gameObject;
            
            if (onRising != null)
            {
                eventBindings.Add(new EventBinding
                {
                    propertyName = propertyName,
                    onRisingEdge = true,
                    onFallingEdge = false,
                    callback = onRising,
                    debugInfo = "Manual Registration",
                    targetObject = targetObject
                });
            }
            
            if (onFalling != null)
            {
                eventBindings.Add(new EventBinding
                {
                    propertyName = propertyName,
                    onRisingEdge = false,
                    onFallingEdge = true,
                    callback = onFalling,
                    debugInfo = "Manual Registration",
                    targetObject = targetObject
                });
            }
        }

        /// <summary>
        /// Bool 값 가져오기
        /// </summary>
        public bool GetBoolValue(string propertyName)
        {
            if (properties.TryGetValue(propertyName, out var prop))
            {
                return prop.currentValue;
            }
            return false;
        }

        /// <summary>
        /// 상태 지속 시간 확인
        /// </summary>
        public float GetStateDuration(string propertyName)
        {
            if (properties.TryGetValue(propertyName, out var prop) && prop.currentValue)
            {
                return Time.time - prop.lastChangeTime;
            }
            return 0f;
        }

        /// <summary>
        /// 시스템 재초기화 (에디터용)
        /// </summary>
        [ContextMenu("Reinitialize System")]
        public void ReinitializeSystem()
        {
            isInitialized = false;
            InitializeSystem();
        }

        /// <summary>
        /// 현재 애니메이션 Bool 커브 정보 표시
        /// </summary>
        [ContextMenu("Show Animation Bool Curves")]
        private void ShowAnimationBoolCurves()
        {
            #if UNITY_EDITOR
            if (animator == null || animator.runtimeAnimatorController == null) return;
            
            Debug.Log("=== Animation Bool Curves ===");
            
            var clips = animator.runtimeAnimatorController.animationClips;
            foreach (var clip in clips)
            {
                var bindings = UnityEditor.AnimationUtility.GetCurveBindings(clip);
                var foundBools = false;
                
                foreach (var binding in bindings)
                {
                    // AnimationBoolEventSystem 타입에서 bool 프로퍼티 찾기
                    if (binding.type == typeof(AnimationBoolEventSystem) && properties.ContainsKey(binding.propertyName))
                    {
                        if (!foundBools)
                        {
                            Debug.Log($"\n[{clip.name}]");
                            foundBools = true;
                        }
                        
                        var curve = UnityEditor.AnimationUtility.GetEditorCurve(clip, binding);
                        Debug.Log($"  - {binding.propertyName}: {curve.keys.Length} keys");
                    }
                }
            }
            #endif
        }
    }
}