using System;
using UnityEngine;
using UnityEngine.SceneManagement;
using System.Collections;
using Cysharp.Threading.Tasks;
using System.Threading;

public class SceneController : MonoBehaviourSingleton<SceneController>
{
    public void LoadScene(string sceneName)
    {
        UnityEngine.SceneManagement.SceneManager.LoadScene(sceneName);
    }
    
    public async UniTask LoadSceneAsync(string sceneName, IProgress<float> progress = null, CancellationToken cancellationToken = default)
    {
        await LoadSceneAsyncInternal(sceneName, progress, cancellationToken);
    }
    
    public async UniTask LoadSceneAsync(string sceneName, CancellationToken cancellationToken = default)
    {
        await LoadSceneAsyncInternal(sceneName, null, cancellationToken);
    }
    
    public async UniTask LoadSceneAsync(string sceneName)
    {
        await LoadSceneAsyncInternal(sceneName, null, this.GetCancellationTokenOnDestroy());
    }
    
    private async UniTask LoadSceneAsyncInternal(string sceneName, IProgress<float> progress = null, CancellationToken cancellationToken = default)
    {
        var asyncOperation = UnityEngine.SceneManagement.SceneManager.LoadSceneAsync(sceneName);
        if (asyncOperation != null)
        {
            asyncOperation.allowSceneActivation = false;

            while (asyncOperation.progress < 0.9f)
            {
                progress?.Report(asyncOperation.progress);
                await UniTask.Yield(cancellationToken);
            }

            progress?.Report(1.0f);
            asyncOperation.allowSceneActivation = true;

            await asyncOperation;
        }
    }
    
    public void LoadSceneAdditive(string sceneName)
    {
        UnityEngine.SceneManagement.SceneManager.LoadScene(sceneName, LoadSceneMode.Additive);
    }
    
    public async UniTask LoadSceneAdditiveAsync(string sceneName, IProgress<float> progress = null, CancellationToken cancellationToken = default)
    {
        var asyncOperation = UnityEngine.SceneManagement.SceneManager.LoadSceneAsync(sceneName, LoadSceneMode.Additive);
        asyncOperation.allowSceneActivation = false;
        
        while (asyncOperation.progress < 0.9f)
        {
            progress?.Report(asyncOperation.progress);
            await UniTask.Yield(cancellationToken);
        }
        
        progress?.Report(1.0f);
        asyncOperation.allowSceneActivation = true;
        
        await asyncOperation;
    }
    
    public async UniTask LoadSceneAdditiveAsync(string sceneName, CancellationToken cancellationToken = default)
    {
        await LoadSceneAdditiveAsync(sceneName, null, cancellationToken);
    }
    
    public async UniTask LoadSceneAdditiveAsync(string sceneName)
    {
        await LoadSceneAdditiveAsync(sceneName, null, this.GetCancellationTokenOnDestroy());
    }
    
    public void UnloadScene(string sceneName)
    {
        UnityEngine.SceneManagement.SceneManager.UnloadSceneAsync(sceneName);
    }
    
    public async UniTask UnloadSceneAsync(string sceneName, CancellationToken cancellationToken = default)
    {
        var asyncOperation = UnityEngine.SceneManagement.SceneManager.UnloadSceneAsync(sceneName);
        await asyncOperation;
    }
    
    public async UniTask UnloadSceneAsync(string sceneName)
    {
        await UnloadSceneAsync(sceneName, this.GetCancellationTokenOnDestroy());
    }
    
    public string GetActiveSceneName()
    {
        return UnityEngine.SceneManagement.SceneManager.GetActiveScene().name;
    }
}