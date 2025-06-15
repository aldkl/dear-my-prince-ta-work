using UnityEngine;

public class FogLightController : MonoBehaviour
{
    [Header("Fog Settings")]
    [SerializeField] private float targetFogStartDistance = 10f;
    [SerializeField] private float targetFogEndDistance = 50f;
    [SerializeField] private bool enableFogOnTrigger = true;
    
    [Header("Directional Light Settings")]
    [SerializeField] private Light directionalLight;
    [SerializeField] private float targetLightIntensity = 1.2f;
    [SerializeField] private Color targetLightColor = Color.white;
    
    [Header("Animation Settings")]
    [SerializeField] private float transitionDuration = 2f;
    [SerializeField] private AnimationCurve transitionCurve = AnimationCurve.EaseInOut(0f, 0f, 1f, 1f);
    
    [Header("Debug")]
    [SerializeField] private bool showDebugLogs = false;
    
    // Original values to restore
    private float originalFogStartDistance;
    private float originalFogEndDistance;
    private bool originalFogEnabled;
    private float originalLightIntensity;
    private Color originalLightColor;
    
    // Animation state
    private bool isTransitioning = false;
    private Coroutine currentTransition;
    
    private void Start()
    {
        InitializeController();
    }
    
    private void InitializeController()
    {
        // Store original fog settings
        originalFogEnabled = RenderSettings.fog;
        originalFogStartDistance = RenderSettings.fogStartDistance;
        originalFogEndDistance = RenderSettings.fogEndDistance;
        
        // Find directional light if not assigned
        if (directionalLight == null)
        {
            directionalLight = FindDirectionalLight();
        }
        
        // Store original light settings
        if (directionalLight != null)
        {
            originalLightIntensity = directionalLight.intensity;
            originalLightColor = directionalLight.color;
        }
        
        // Ensure the collider is set as trigger
        Collider col = GetComponent<Collider>();
        if (col != null && !col.isTrigger)
        {
            col.isTrigger = true;
            if (showDebugLogs)
                Debug.LogWarning($"[FogLightController] Collider on {gameObject.name} was not set as trigger. Fixed automatically.");
        }
        
        if (showDebugLogs)
        {
            Debug.Log($"[FogLightController] Initialized on {gameObject.name}");
            Debug.Log($"Original Fog: Enabled={originalFogEnabled}, Start={originalFogStartDistance}, End={originalFogEndDistance}");
            if (directionalLight != null)
                Debug.Log($"Original Light: Intensity={originalLightIntensity}, Color={originalLightColor}");
        }
    }
    
    private Light FindDirectionalLight()
    {
        Light[] lights = FindObjectsOfType<Light>();
        foreach (Light light in lights)
        {
            if (light.type == LightType.Directional)
            {
                if (showDebugLogs)
                    Debug.Log($"[FogLightController] Found directional light: {light.name}");
                return light;
            }
        }
        
        if (showDebugLogs)
            Debug.LogWarning("[FogLightController] No directional light found in scene!");
        return null;
    }
    
    private void OnTriggerEnter(Collider other)
    {
        if (IsPlayer(other))
        {
            if (showDebugLogs)
                Debug.Log($"[FogLightController] Player entered trigger: {gameObject.name}");
            
            ApplyEffects();
        }
    }
    
    private void OnTriggerExit(Collider other)
    {
        if (IsPlayer(other))
        {
            if (showDebugLogs)
                Debug.Log($"[FogLightController] Player exited trigger: {gameObject.name}");
            
            RestoreOriginalSettings();
        }
    }
    
    private bool IsPlayer(Collider other)
    {
        return other.CompareTag("Player") || 
               other.GetComponent<CharacterController>() != null ||
               other.name.ToLower().Contains("player");
    }
    
    private void ApplyEffects()
    {
        if (currentTransition != null)
        {
            StopCoroutine(currentTransition);
        }
        
        currentTransition = StartCoroutine(TransitionToTarget());
    }
    
    private void RestoreOriginalSettings()
    {
        if (currentTransition != null)
        {
            StopCoroutine(currentTransition);
        }
        
        currentTransition = StartCoroutine(TransitionToOriginal());
    }
    
    private System.Collections.IEnumerator TransitionToTarget()
    {
        isTransitioning = true;
        float elapsedTime = 0f;
        
        // Store current values as starting point
        float startFogStart = RenderSettings.fogStartDistance;
        float startFogEnd = RenderSettings.fogEndDistance;
        bool startFogEnabled = RenderSettings.fog;
        
        float startLightIntensity = directionalLight != null ? directionalLight.intensity : 0f;
        Color startLightColor = directionalLight != null ? directionalLight.color : Color.white;
        
        while (elapsedTime < transitionDuration)
        {
            float progress = elapsedTime / transitionDuration;
            float easedProgress = transitionCurve.Evaluate(progress);
            
            // Animate fog settings
            RenderSettings.fog = enableFogOnTrigger;
            RenderSettings.fogStartDistance = Mathf.Lerp(startFogStart, targetFogStartDistance, easedProgress);
            RenderSettings.fogEndDistance = Mathf.Lerp(startFogEnd, targetFogEndDistance, easedProgress);
            
            // Animate light settings
            if (directionalLight != null)
            {
                directionalLight.intensity = Mathf.Lerp(startLightIntensity, targetLightIntensity, easedProgress);
                directionalLight.color = Color.Lerp(startLightColor, targetLightColor, easedProgress);
            }
            
            elapsedTime += Time.deltaTime;
            yield return null;
        }
        
        // Ensure final values are set
        RenderSettings.fog = enableFogOnTrigger;
        RenderSettings.fogStartDistance = targetFogStartDistance;
        RenderSettings.fogEndDistance = targetFogEndDistance;
        
        if (directionalLight != null)
        {
            directionalLight.intensity = targetLightIntensity;
            directionalLight.color = targetLightColor;
        }
        
        isTransitioning = false;
        
        if (showDebugLogs)
            Debug.Log("[FogLightController] Transition to target completed");
    }
    
    private System.Collections.IEnumerator TransitionToOriginal()
    {
        isTransitioning = true;
        float elapsedTime = 0f;
        
        // Store current values as starting point
        float startFogStart = RenderSettings.fogStartDistance;
        float startFogEnd = RenderSettings.fogEndDistance;
        bool startFogEnabled = RenderSettings.fog;
        
        float startLightIntensity = directionalLight != null ? directionalLight.intensity : 0f;
        Color startLightColor = directionalLight != null ? directionalLight.color : Color.white;
        
        while (elapsedTime < transitionDuration)
        {
            float progress = elapsedTime / transitionDuration;
            float easedProgress = transitionCurve.Evaluate(progress);
            
            // Animate fog settings back to original
            RenderSettings.fogStartDistance = Mathf.Lerp(startFogStart, originalFogStartDistance, easedProgress);
            RenderSettings.fogEndDistance = Mathf.Lerp(startFogEnd, originalFogEndDistance, easedProgress);
            
            // Animate light settings back to original
            if (directionalLight != null)
            {
                directionalLight.intensity = Mathf.Lerp(startLightIntensity, originalLightIntensity, easedProgress);
                directionalLight.color = Color.Lerp(startLightColor, originalLightColor, easedProgress);
            }
            
            elapsedTime += Time.deltaTime;
            yield return null;
        }
        
        // Ensure original values are restored
        RenderSettings.fog = originalFogEnabled;
        RenderSettings.fogStartDistance = originalFogStartDistance;
        RenderSettings.fogEndDistance = originalFogEndDistance;
        
        if (directionalLight != null)
        {
            directionalLight.intensity = originalLightIntensity;
            directionalLight.color = originalLightColor;
        }
        
        isTransitioning = false;
        
        if (showDebugLogs)
            Debug.Log("[FogLightController] Transition to original completed");
    }
    
    private void OnValidate()
    {
        // Ensure positive values
        targetFogStartDistance = Mathf.Max(0f, targetFogStartDistance);
        targetFogEndDistance = Mathf.Max(targetFogStartDistance + 0.1f, targetFogEndDistance);
        targetLightIntensity = Mathf.Max(0f, targetLightIntensity);
        transitionDuration = Mathf.Max(0.1f, transitionDuration);
    }
    
    private void OnDrawGizmos()
    {
        // Visualize the trigger area
        Collider col = GetComponent<Collider>();
        if (col != null)
        {
            Gizmos.color = isTransitioning ? Color.yellow : Color.cyan;
            Gizmos.matrix = transform.localToWorldMatrix;
            
            if (col is BoxCollider boxCol)
            {
                Gizmos.DrawWireCube(boxCol.center, boxCol.size);
            }
            else if (col is SphereCollider sphereCol)
            {
                Gizmos.DrawWireSphere(sphereCol.center, sphereCol.radius);
            }
            else if (col is CapsuleCollider capsuleCol)
            {
                // Simplified capsule visualization
                Gizmos.DrawWireSphere(capsuleCol.center + Vector3.up * capsuleCol.height * 0.5f, capsuleCol.radius);
                Gizmos.DrawWireSphere(capsuleCol.center - Vector3.up * capsuleCol.height * 0.5f, capsuleCol.radius);
            }
        }
    }
}