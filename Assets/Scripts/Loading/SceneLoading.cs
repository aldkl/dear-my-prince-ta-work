using Cysharp.Threading.Tasks;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;


public class SceneLoading : MonoBehaviour
{
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    
   public static string TargetSceneName;
    public static bool IsReady;
    async UniTask Start()  
   {
        await LoadTargetScene();
        IsReady = true;

   }

   private async UniTask LoadTargetScene()
   {
        ShaderVariantCollection shaderloadData = LoadData.Instance.GetShaderVariantCollection(TargetSceneName);
        shaderloadData?.WarmUp();
        await UniTask.Delay(100);
        
    }

}
