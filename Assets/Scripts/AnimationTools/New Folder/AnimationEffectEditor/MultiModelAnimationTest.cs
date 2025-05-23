using UnityEngine;
using System.Collections.Generic;
using UnityEditor;

#if UNITY_EDITOR
[ExecuteInEditMode]
public class MultiClipAnimationPreview : MonoBehaviour
{
    [System.Serializable]
    public class AnimatorClipPair
    {
        public Animator animator;
        public AnimationClip clip;
    }
    
    public List<AnimatorClipPair> animatorClipPairs = new List<AnimatorClipPair>();
    public float previewTime = 0f;
    public bool isPlaying = false;
    public float maxClipLength = 0f;
    
    private double lastEditorTime;
    
    void OnEnable()
    {
        EditorApplication.update += OnEditorUpdate;
        UpdateMaxClipLength();
    }
    
    void OnDisable()
    {
        EditorApplication.update -= OnEditorUpdate;
        StopPreview();
    }
    
    public void UpdateMaxClipLength()
    {
        maxClipLength = 0f;
        foreach (var pair in animatorClipPairs)
        {
            if (pair.clip != null && pair.clip.length > maxClipLength)
            {
                maxClipLength = pair.clip.length;
            }
        }
    }
    
    public void StartPreview()
    {
        if (!EditorApplication.isPlaying)
        {
            isPlaying = true;
            previewTime = 0f;
            lastEditorTime = EditorApplication.timeSinceStartup;
            SampleAnimationsAtTime();
        }
    }
    
    public void StopPreview()
    {
        isPlaying = false;
    }
    
    public void SetPreviewTime(float time)
    {
        previewTime = Mathf.Clamp(time, 0, maxClipLength);
        SampleAnimationsAtTime();
    }
    
    private void OnEditorUpdate()
    {
        if (!EditorApplication.isPlaying && isPlaying)
        {
            double currentTime = EditorApplication.timeSinceStartup;
            float deltaTime = (float)(currentTime - lastEditorTime);
            lastEditorTime = currentTime;
            
            previewTime += deltaTime;
            if (previewTime >= maxClipLength && maxClipLength > 0)
            {
                previewTime = 0f;
            }
            
            SampleAnimationsAtTime();
        }
    }
    
    private void SampleAnimationsAtTime()
    {
        foreach (var pair in animatorClipPairs)
        {
            if (pair.animator != null && pair.clip != null)
            {
                // 각 클립의 길이를 기준으로 시간을 계산 (루프 처리)
                float normalizedTime = pair.clip.length > 0 ? (previewTime % pair.clip.length) : 0;
                pair.clip.SampleAnimation(pair.animator.gameObject, normalizedTime);
                EditorUtility.SetDirty(pair.animator.gameObject);
            }
        }
        SceneView.RepaintAll();
    }
}

[CustomEditor(typeof(MultiClipAnimationPreview))]
public class MultiClipAnimationPreviewEditor : Editor
{
    public override void OnInspectorGUI()
    {
        MultiClipAnimationPreview preview = (MultiClipAnimationPreview)target;
        
        EditorGUI.BeginChangeCheck();
        DrawDefaultInspector();
        if (EditorGUI.EndChangeCheck())
        {
            preview.UpdateMaxClipLength();
        }
        
        EditorGUILayout.Space();
        
        if (preview.isPlaying)
        {
            if (GUILayout.Button("Stop"))
            {
                preview.StopPreview();
            }
        }
        else
        {
            if (GUILayout.Button("Play"))
            {
                preview.StartPreview();
            }
        }
        
        float newTime = EditorGUILayout.Slider("Preview Time", preview.previewTime, 0, 
            preview.maxClipLength > 0 ? preview.maxClipLength : 1);
        if (newTime != preview.previewTime)
        {
            preview.SetPreviewTime(newTime);
        }
        
        if (GUILayout.Button("Add Selected Animators"))
        {
            AddSelectedAnimators(preview);
        }
    }
    
    private void AddSelectedAnimators(MultiClipAnimationPreview preview)
    {
        foreach (GameObject go in Selection.gameObjects)
        {
            Animator animator = go.GetComponent<Animator>();
            if (animator != null)
            {
                bool exists = false;
                foreach (var pair in preview.animatorClipPairs)
                {
                    if (pair.animator == animator)
                    {
                        exists = true;
                        break;
                    }
                }
                
                if (!exists)
                {
                    MultiClipAnimationPreview.AnimatorClipPair newPair = new MultiClipAnimationPreview.AnimatorClipPair
                    {
                        animator = animator
                    };
                    preview.animatorClipPairs.Add(newPair);
                }
            }
        }
    }
}
#endif