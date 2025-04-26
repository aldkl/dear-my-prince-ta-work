using System;
using UnityEngine;
using UnityEngine.SceneManagement;
using Cysharp.Threading.Tasks;
using System.Threading;

public class SceneController : MonoBehaviourSingleton<SceneController>
{
    public event Action<string> BeforeSceneLoad;
    public event Action<string> AfterSceneLoad;
    public event Action<string> BeforeSceneUnload;
    public event Action<string> AfterSceneUnload;

    public void LoadScene(string sceneName)
    {
        BeforeSceneLoad?.Invoke(sceneName);
        SceneManager.LoadScene(sceneName);
        AfterSceneLoad?.Invoke(sceneName);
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
        BeforeSceneLoad?.Invoke(sceneName);
        
        var asyncOperation = SceneManager.LoadSceneAsync(sceneName);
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
        
        AfterSceneLoad?.Invoke(sceneName);
    }
    
    public void LoadSceneAdditive(string sceneName)
    {
        BeforeSceneLoad?.Invoke(sceneName);
        SceneManager.LoadScene(sceneName, LoadSceneMode.Additive);
        AfterSceneLoad?.Invoke(sceneName);
    }
    
    public async UniTask LoadSceneAdditiveAsync(string sceneName, IProgress<float> progress = null, CancellationToken cancellationToken = default)
    {
        BeforeSceneLoad?.Invoke(sceneName);
        
        var asyncOperation = SceneManager.LoadSceneAsync(sceneName, LoadSceneMode.Additive);
        asyncOperation.allowSceneActivation = false;
        
        while (asyncOperation.progress < 0.9f)
        {
            progress?.Report(asyncOperation.progress);
            await UniTask.Yield(cancellationToken);
        }
        
        progress?.Report(1.0f);
        asyncOperation.allowSceneActivation = true;
        
        await asyncOperation;
        
        AfterSceneLoad?.Invoke(sceneName);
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
        BeforeSceneUnload?.Invoke(sceneName);
        SceneManager.UnloadSceneAsync(sceneName);
        AfterSceneUnload?.Invoke(sceneName);
    }
    
    public async UniTask UnloadSceneAsync(string sceneName, CancellationToken cancellationToken = default)
    {
        BeforeSceneUnload?.Invoke(sceneName);
        
        var asyncOperation = SceneManager.UnloadSceneAsync(sceneName);
        await asyncOperation;
        
        AfterSceneUnload?.Invoke(sceneName);
    }
    
    public async UniTask UnloadSceneAsync(string sceneName)
    {
        await UnloadSceneAsync(sceneName, this.GetCancellationTokenOnDestroy());
    }
    
    public string GetActiveSceneName()
    {
        return SceneManager.GetActiveScene().name;
    }
}