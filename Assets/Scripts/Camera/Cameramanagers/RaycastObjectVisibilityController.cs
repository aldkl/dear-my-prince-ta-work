using UnityEngine;
using System.Collections.Generic;
using DG.Tweening;

public class RaycastObjectVisibilityController : MonoBehaviour
{
    [Header("Target Configuration")]
    [SerializeField] private Player player;
    [SerializeField] private string[] targetTags = { "Destructible" };
    
    [Header("Raycast Settings")]
    [SerializeField] private Vector3 rayOffset = Vector3.zero;
    [SerializeField] private float raycastDistance = 100f;
    [SerializeField] private LayerMask raycastLayerMask = -1;
    [SerializeField] private bool drawDebugRay = true;
    
    [Header("Visibility Settings")]
    [SerializeField] private float fadeDuration = 0.3f;
    [SerializeField] private Ease fadeEase = Ease.OutQuad;
    [SerializeField] private bool useSmoothing = true;
    
    private Camera playerCamera;
    private HashSet<string> targetTagSet;
    private List<GameObject> currentHitObjects = new List<GameObject>();
    private List<GameObject> lastHitObjects = new List<GameObject>();
    private Dictionary<Renderer, Material[]> originalMaterials;
    
    private void Awake()
    {
        InitializeComponents();
        CacheTargetTags();
        PreInitializeMaterials();
    }
    
    private void Update()
    {
        if (ShouldPerformRaycast())
        {
            PerformRaycastAll();
        }
    }
    
    private async void InitializeComponents()
    {
        playerCamera = Camera.main ?? FindObjectOfType<Camera>();
        
        if (player == null)
        {
            player = await BattleController.Instance.GetPlayer();
        }
        
        ValidateComponents();
    }
    
    private void ValidateComponents()
    {
        if (playerCamera == null)
        {
            Debug.LogError($"[{nameof(RaycastObjectVisibilityController)}] No camera found!");
        }
        
        if (player == null)
        {
            Debug.LogError($"[{nameof(RaycastObjectVisibilityController)}] Player not assigned!");
        }
    }
    
    private void CacheTargetTags()
    {
        targetTagSet = new HashSet<string>(targetTags);
    }
    
    private void PreInitializeMaterials()
    {
        originalMaterials = new Dictionary<Renderer, Material[]>();
        
        GameObject[] targetObjects = FindObjectsWithTargetTags();
        
        foreach (GameObject obj in targetObjects)
        {
            Renderer[] renderers = obj.GetComponentsInChildren<Renderer>();
            
            foreach (Renderer renderer in renderers)
            {
                if (!originalMaterials.ContainsKey(renderer))
                {
                    originalMaterials[renderer] = renderer.sharedMaterials;
                    CreateInstancedMaterials(renderer);
                }
            }
        }
    }
    
    private GameObject[] FindObjectsWithTargetTags()
    {
        List<GameObject> targetObjects = new List<GameObject>();
        
        foreach (string tag in targetTags)
        {
            GameObject[] objectsWithTag = GameObject.FindGameObjectsWithTag(tag);
            targetObjects.AddRange(objectsWithTag);
        }
        
        return targetObjects.ToArray();
    }
    
    private void CreateInstancedMaterials(Renderer renderer)
    {
        Material[] instancedMaterials = new Material[renderer.sharedMaterials.Length];
        
        for (int i = 0; i < renderer.sharedMaterials.Length; i++)
        {
            instancedMaterials[i] = new Material(renderer.sharedMaterials[i]);
        }
        
        renderer.materials = instancedMaterials;
    }
    
    private bool ShouldPerformRaycast()
    {
        return playerCamera != null && player != null;
    }
    
    private void PerformRaycastAll()
    {
        Vector3 rayOrigin = playerCamera.transform.position - rayOffset;
        Vector3 rayDirection = GetRayDirection();
        
        currentHitObjects.Clear();
        RaycastHit[] hits = Physics.RaycastAll(rayOrigin, rayDirection, raycastDistance, raycastLayerMask);
        
        foreach (RaycastHit hit in hits)
        {
            if (IsTargetObject(hit.collider.gameObject))
            {
                currentHitObjects.Add(hit.collider.gameObject);
            }
        }
        
        ProcessVisibilityChanges();
        
        if (drawDebugRay)
        {
            Color rayColor = currentHitObjects.Count > 0 ? Color.red : Color.green;
            Debug.DrawRay(rayOrigin, rayDirection * raycastDistance, rayColor, 0.1f);
        }
    }
    
    private Vector3 GetRayDirection()
    {
        return (player.transform.position - playerCamera.transform.position + rayOffset).normalized;
    }
    
    private void ProcessVisibilityChanges()
    {
        // Restore objects that are no longer hit
        foreach (GameObject lastHitObject in lastHitObjects)
        {
            if (!currentHitObjects.Contains(lastHitObject))
            {
                RestoreObjectVisibility(lastHitObject);
            }
        }
        
        // Hide currently hit objects
        foreach (GameObject currentHitObject in currentHitObjects)
        {
            if (!lastHitObjects.Contains(currentHitObject))
            {
                HideObject(currentHitObject);
            }
        }
        
        // Update last hit objects
        lastHitObjects.Clear();
        lastHitObjects.AddRange(currentHitObjects);
    }
    
    private bool IsTargetObject(GameObject obj)
    {
        return targetTagSet.Contains(obj.tag);
    }
    
    private void HideObject(GameObject obj)
    {
        Renderer[] renderers = obj.GetComponentsInChildren<Renderer>();
        
        foreach (Renderer renderer in renderers)
        {
            if (useSmoothing)
            {
                TweenToTransparent(renderer);
            }
            else
            {
                SetRendererAlpha(renderer, 0f);
            }
        }
    }
    
    private void RestoreObjectVisibility(GameObject obj)
    {
        Renderer[] renderers = obj.GetComponentsInChildren<Renderer>();
        
        foreach (Renderer renderer in renderers)
        {
            if (useSmoothing)
            {
                TweenToOpaque(renderer);
            }
            else
            {
                SetRendererAlpha(renderer, 1f);
            }
        }
    }
    
    private void TweenToTransparent(Renderer renderer)
    {
        KillRendererTweens(renderer);
        
        Sequence fadeSequence = DOTween.Sequence();
        
        foreach (Material material in renderer.materials)
        {
            float currentAlpha = GetMaterialAlpha(material);
            
            Tween alphaTween = DOTween.To(
                () => currentAlpha,
                alpha => SetMaterialAlpha(material, alpha),
                0f,
                fadeDuration
            ).SetEase(fadeEase);
            
            if (fadeSequence.Duration() == 0)
            {
                fadeSequence.Append(alphaTween);
            }
            else
            {
                fadeSequence.Join(alphaTween);
            }
        }
    }
    
    private void TweenToOpaque(Renderer renderer)
    {
        KillRendererTweens(renderer);
        
        Sequence fadeSequence = DOTween.Sequence();
        
        foreach (Material material in renderer.materials)
        {
            float currentAlpha = GetMaterialAlpha(material);
            
            Tween alphaTween = DOTween.To(
                () => currentAlpha,
                alpha => SetMaterialAlpha(material, alpha),
                1f,
                fadeDuration
            ).SetEase(fadeEase);
            
            if (fadeSequence.Duration() == 0)
            {
                fadeSequence.Append(alphaTween);
            }
            else
            {
                fadeSequence.Join(alphaTween);
            }
        }
    }
    
    private void KillRendererTweens(Renderer renderer)
    {
        DOTween.Kill(renderer);
    }
    
    private void SetRendererAlpha(Renderer renderer, float alpha)
    {
        foreach (Material material in renderer.materials)
        {
            SetMaterialAlpha(material, alpha);
        }
    }
    
    private void SetMaterialAlpha(Material material, float alpha)
    {
        if (material.HasProperty("_BaseColor"))
        {
            Color color = material.GetColor("_BaseColor");
            color.a = alpha;
            material.SetColor("_BaseColor", color);
        }
        else if (material.HasProperty("_Color"))
        {
            Color color = material.GetColor("_Color");
            color.a = alpha;
            material.SetColor("_Color", color);
        }
    }
    
    private float GetMaterialAlpha(Material material)
    {
        if (material.HasProperty("_BaseColor"))
        {
            return material.GetColor("_BaseColor").a;
        }
        else if (material.HasProperty("_Color"))
        {
            return material.GetColor("_Color").a;
        }
        return 1f;
    }
    
    private void OnDestroy()
    {
        CleanupMaterials();
    }
    
    private void CleanupMaterials()
    {
        if (originalMaterials != null)
        {
            foreach (var kvp in originalMaterials)
            {
                Renderer renderer = kvp.Key;
                if (renderer != null)
                {
                    renderer.materials = kvp.Value;
                }
            }
            originalMaterials.Clear();
        }
    }
}