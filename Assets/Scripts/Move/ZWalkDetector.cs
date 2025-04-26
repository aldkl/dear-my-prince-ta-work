using System;
using System.Collections.Generic;
using Cysharp.Threading.Tasks;
using UnityEngine;

public class ZWalkDetector : MonoBehaviour
{
    [SerializeField] private float fadeSpeed = 2f;
    [SerializeField] private float maxAlpha = 1f;
    
    private readonly Dictionary<Renderer, UniTaskCompletionSource> activeTransitions = new Dictionary<Renderer, UniTaskCompletionSource>();
    
    public void OnTriggerEnter(Collider other)
    {
        if (other.gameObject.layer == LayerMask.NameToLayer("ZWalk") && ZMovableItemEffect.gotItem)
        {
            TriggerShowZwalk(other.gameObject.GetComponentsInChildren<Renderer>());
        }  
    }
    
    // public void OnTriggerExit(Collider other)
    // {
    //     if (other.gameObject.layer == LayerMask.NameToLayer("ZWalk"))
    //     {
    //         TriggerHideZwalk(other.gameObject.GetComponent<Renderer>());
    //     }  
    // }

    private void TriggerShowZwalk(Renderer[] renderers)
    {
        if (renderers == null || renderers.Length == 0) return;
        
        StopRunningTransition(renderers);
        FadeIn(renderers).Forget();
    }
    
    // private void TriggerHideZwalk(Renderer renderer)
    // {
    //     if (renderer == null) return;
    //     
    //     StopRunningTransition(renderer);
    //     FadeOut(renderer).Forget();
    // }
    
    private void StopRunningTransition(Renderer[] renderers)
    {
        foreach (var renderer in renderers)
        {
            if (activeTransitions.TryGetValue(renderer, out var completionSource))
            {
                completionSource.TrySetCanceled();
                activeTransitions.Remove(renderer);
            }
        }
    }
    
    private async UniTaskVoid FadeIn(Renderer[] renderers)
    {
        foreach (var renderer in renderers)
        {
            Material material = renderer.material;
            Color color = material.color;
            float currentAlpha = color.a;
        
            await FadeAlpha(renderer, currentAlpha, maxAlpha);
        }   
    }
    
    private async UniTaskVoid FadeOut(Renderer renderer)
    {
        Material material = renderer.material;
        Color color = material.color;
        float currentAlpha = color.a;
        
        await FadeAlpha(renderer, currentAlpha, 0f);
    }
    
    private async UniTask FadeAlpha(Renderer renderer, float startAlpha, float targetAlpha)
    {
        var completionSource = new UniTaskCompletionSource();
        activeTransitions[renderer] = completionSource;
        
        Material material = renderer.material;
        float elapsedTime = 0;
        
        try
        {
            while (Math.Abs(material.color.a - targetAlpha) > 0.01f)
            {
                await UniTask.Yield(PlayerLoopTiming.Update);
                
                if (this == null || renderer == null) return;
                
                // 취소 확인
                if (completionSource.Task.Status == UniTaskStatus.Canceled)
                    return;
                
                elapsedTime += Time.deltaTime;
                Color color = material.color;
                color.a = Mathf.Lerp(startAlpha, targetAlpha, elapsedTime * fadeSpeed);
                material.color = color;
            }
            
            Color finalColor = material.color;
            finalColor.a = targetAlpha;
            material.color = finalColor;
        }
        finally
        {
            if (activeTransitions.ContainsKey(renderer))
            {
                activeTransitions.Remove(renderer);
            }
        }
    }
}
