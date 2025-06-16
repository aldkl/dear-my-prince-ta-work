using UnityEngine;
using System.Collections.Generic;
using DG.Tweening;
using System.Threading.Tasks;

public class RaycastObjectVisibilityController : MonoBehaviour
{
    [Header("Target Configuration")]
    [SerializeField] private Player player;
    [SerializeField] private string[] targetTags = { "Destructible" };
    
    [Header("Raycast Settings")]
    [SerializeField] private Vector3 rayOffset = Vector3.zero;
    [SerializeField] private LayerMask raycastLayerMask = -1;
    [SerializeField] private bool drawDebugRay = true;
    
    [Header("Visibility Settings")]
    [SerializeField] private float fadeDuration = 0.3f;
    [SerializeField] private Ease fadeEase = Ease.OutQuad;
    [SerializeField] private bool useSmoothing = true;
    
    private Camera playerCamera;
    private HashSet<string> targetTagSet;
    private readonly List<GameObject> currentHitObjects = new List<GameObject>();
    private readonly List<GameObject> lastHitObjects = new List<GameObject>();
    private readonly Dictionary<Renderer, Material[]> originalMaterials = new Dictionary<Renderer, Material[]>();
    
    private void Awake()
    {
        InitializeComponents();
        CacheTargetTags();
        //PreInitializeMaterials(); //TODO 수정필요
    }
    
    private void Update()
    {
        if (IsInitialized())
        {
            PerformRaycastToPlayer();
        }
    }
    
    private async void InitializeComponents()
    {
        playerCamera = Camera.main ?? FindObjectOfType<Camera>();
        
        if (player == null)
        {
            player = await GetPlayerAsync();
        }
        
        ValidateComponents();
    }
    
    private async Task<Player> GetPlayerAsync()
    {
        return await BattleController.Instance.GetPlayer();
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
        var targetObjects = FindObjectsWithTargetTags();
        
        foreach (var obj in targetObjects)
        {
            var renderers = obj.GetComponentsInChildren<Renderer>();
            
            foreach (var renderer in renderers)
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
        var targetObjects = new List<GameObject>();
        
        foreach (var tag in targetTags)
        {
            var objectsWithTag = GameObject.FindGameObjectsWithTag(tag);
            targetObjects.AddRange(objectsWithTag);
        }
        
        return targetObjects.ToArray();
    }
    
    private void CreateInstancedMaterials(Renderer renderer)
    {
        var instancedMaterials = new Material[renderer.sharedMaterials.Length];
        
        for (int i = 0; i < renderer.sharedMaterials.Length; i++)
        {
            instancedMaterials[i] = new Material(renderer.sharedMaterials[i]);
        }
        
        renderer.materials = instancedMaterials;
    }
    
    private bool IsInitialized()
    {
        return playerCamera != null && player != null;
    }
    
    private void PerformRaycastToPlayer()
    {
        var rayOrigin = playerCamera.transform.position + rayOffset;
        var playerPosition = player.transform.position;
        var rayDirection = (playerPosition - rayOrigin).normalized;
        var rayDistance = Vector3.Distance(rayOrigin, playerPosition);
        
        currentHitObjects.Clear();
        var hits = Physics.RaycastAll(rayOrigin, rayDirection, rayDistance, raycastLayerMask);
        
        foreach (var hit in hits)
        {
            if (IsTargetObject(hit.collider.gameObject))
            {
                currentHitObjects.Add(hit.collider.gameObject);
            }
        }
        
        ProcessVisibilityChanges();
        DrawDebugRay(rayOrigin, rayDirection, rayDistance);
    }
    
    private void DrawDebugRay(Vector3 rayOrigin, Vector3 rayDirection, float rayDistance)
    {
        if (drawDebugRay)
        {
            var rayColor = currentHitObjects.Count > 0 ? Color.red : Color.green;
            Debug.DrawRay(rayOrigin, rayDirection * rayDistance, rayColor, 0.1f);
        }
    }
    
    private void ProcessVisibilityChanges()
    {
        RestoreNoLongerHitObjects();
        HideNewlyHitObjects();
        UpdateLastHitObjects();
    }
    
    private void RestoreNoLongerHitObjects()
    {
        foreach (var lastHitObject in lastHitObjects)
        {
            if (!currentHitObjects.Contains(lastHitObject))
            {
                RestoreObjectVisibility(lastHitObject);
            }
        }
    }
    
    private void HideNewlyHitObjects()
    {
        foreach (var currentHitObject in currentHitObjects)
        {
            if (!lastHitObjects.Contains(currentHitObject))
            {
                HideObject(currentHitObject);
            }
        }
    }
    
    private void UpdateLastHitObjects()
    {
        lastHitObjects.Clear();
        lastHitObjects.AddRange(currentHitObjects);
    }
    
    private bool IsTargetObject(GameObject obj)
    {
        return targetTagSet.Contains(obj.tag);
    }
    
    private void HideObject(GameObject obj)
    {
        var renderers = obj.GetComponentsInChildren<Renderer>();
        
        foreach (var renderer in renderers)
        {
            SetRendererVisibility(renderer, 0f);
        }
    }
    
    private void RestoreObjectVisibility(GameObject obj)
    {
        var renderers = obj.GetComponentsInChildren<Renderer>();
        
        foreach (var renderer in renderers)
        {
            SetRendererVisibility(renderer, 1f);
        }
    }
    
    private void SetRendererVisibility(Renderer renderer, float targetAlpha)
    {
        if (useSmoothing)
        {
            TweenRendererAlpha(renderer, targetAlpha);
        }
        else
        {
            SetRendererAlpha(renderer, targetAlpha);
        }
    }
    
    private void TweenRendererAlpha(Renderer renderer, float targetAlpha)
    {
        DOTween.Kill(renderer);
        
        var fadeSequence = DOTween.Sequence();
        bool isFirstTween = true;
        
        foreach (var material in renderer.materials)
        {
            var currentAlpha = GetMaterialAlpha(material);
            
            var alphaTween = DOTween.To(
                () => currentAlpha,
                alpha => SetMaterialAlpha(material, alpha),
                targetAlpha,
                fadeDuration
            ).SetEase(fadeEase);
            
            if (isFirstTween)
            {
                fadeSequence.Append(alphaTween);
                isFirstTween = false;
            }
            else
            {
                fadeSequence.Join(alphaTween);
            }
        }
    }
    
    private void SetRendererAlpha(Renderer renderer, float alpha)
    {
        foreach (var material in renderer.materials)
        {
            SetMaterialAlpha(material, alpha);
        }
    }
    
    private void SetMaterialAlpha(Material material, float alpha)
    {
        if (material.HasProperty("_BaseColor"))
        {
            var color = material.GetColor("_BaseColor");
            color.a = alpha;
            material.SetColor("_BaseColor", color);
        }
        else if (material.HasProperty("_Color"))
        {
            var color = material.GetColor("_Color");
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
        
        if (material.HasProperty("_Color"))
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
        if (originalMaterials == null) return;
        
        foreach (var kvp in originalMaterials)
        {
            var renderer = kvp.Key;
            if (renderer != null)
            {
                renderer.materials = kvp.Value;
            }
        }
        originalMaterials.Clear();
    }
}