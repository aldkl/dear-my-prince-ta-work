using System;
using UnityEngine;
using UnityEngine.SceneManagement;

public enum SceneType
{
    Battle,
    Main,
    Loading,
    Patch,
}
public class SceneData : MonoBehaviour
{
    public string sceneName;
    public SceneType sceneType;

    public void Reset()
    {
        sceneName = SceneManager.GetActiveScene().name;
    }
}
