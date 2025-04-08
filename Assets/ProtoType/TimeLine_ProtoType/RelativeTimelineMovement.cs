#if UNITY_EDITOR
using UnityEngine;
using UnityEngine.Playables;
using UnityEngine.Timeline;
using System.Linq;
using UnityEditor;

public class RelativeTimelineMovement : MonoBehaviour
{
    [Header("Timeline Settings")]
    public PlayableDirector timelineDirector;
    public Transform characterTransform; // 제어할 캐릭터의 Transform
    public bool enablePlayerControlAfterTimeline = true;
    
    // Internal variables
    private Vector3 startPosition;
    private Vector3 originalStartPosition;
    private Vector3 originalEndPosition;
    private bool isTimelinePlaying = false;
    private bool canPlayerControl = false;
    private bool hasInitializedPositions = false;
    
    // Reference to player input controller
    private MonoBehaviour playerController;
    
    void Start()
    {
        // If no character transform is assigned, use this object's transform
        if (characterTransform == null)
        {
            characterTransform = transform;
            Debug.Log("No character transform assigned. Using this object's transform.");
        }
    
        // Find player controller component on the character
        playerController = characterTransform.GetComponent<MonoBehaviour>(); // Use your specific controller type here
        
        // Setup timeline callbacks
        if (timelineDirector != null)
        {
            timelineDirector.played += OnTimelineStarted;
            timelineDirector.stopped += OnTimelineFinished;
            timelineDirector.paused += OnTimelinePaused;
            
            // Auto-extract timeline positions on start
            ExtractTimelinePositions();
        }
        else
        {
            Debug.LogError("Timeline Director not assigned to RelativeTimelineMovement script!");
        }
        
        // Enable player control by default
        canPlayerControl = true;
    }
    
    // Automatically extract start and end positions from the timeline
    private void ExtractTimelinePositions()
    {
        if (timelineDirector == null || timelineDirector.playableAsset == null)
            return;
            
        TimelineAsset timeline = timelineDirector.playableAsset as TimelineAsset;
        if (timeline == null)
            return;
            
        // Find the animation track that controls this object's transform
        foreach (var track in timeline.GetOutputTracks())
        {
            // Check if this track is bound to our transform
            var binding = timelineDirector.GetGenericBinding(track);
            if (binding == gameObject || binding == transform || binding == GetComponent<Animator>())
            {
                if (track is AnimationTrack animTrack)
                {
                    ExtractPositionsFromAnimationTrack(animTrack);
                    break;
                }
            }
        }
    }
    
    private void ExtractPositionsFromAnimationTrack(AnimationTrack track)
    {
        if (track.infiniteClip != null)
        {
            // Handle infinite clip
            ExtractPositionsFromAnimationClip(track.infiniteClip);
        }
        else
        {
            // Handle clip assets
            var clips = track.GetClips();
            if (clips.Any())
            {
                // We'll use the first and last clip for simplicity
                var firstClip = clips.FirstOrDefault();
                var lastClip = clips.LastOrDefault();
                
                if (firstClip.animationClip != null)
                {
                    // Get position at start of first clip
                    originalStartPosition = EvaluatePositionAtTime(firstClip.animationClip, 0);
                    
                    // Get position at end of last clip
                    originalEndPosition = EvaluatePositionAtTime(lastClip.animationClip, lastClip.animationClip.length);
                    
                    Debug.Log("Extracted positions from timeline - Start: " + originalStartPosition + ", End: " + originalEndPosition);
                    hasInitializedPositions = true;
                }
            }
        }
        
        // Fallback if we couldn't extract positions
        if (!hasInitializedPositions)
        {
            Debug.LogWarning("Could not extract positions from timeline. Using fallback method.");
            // We'll use current position as start and try to evaluate the timeline
            originalStartPosition = characterTransform.position;
            
            // Play the timeline at the end to get end position
            Vector3 currentPos = characterTransform.position;
            timelineDirector.time = timelineDirector.duration;
            timelineDirector.Evaluate();
            originalEndPosition = characterTransform.position;
            
            // Restore original position and reset timeline
            characterTransform.position = currentPos;
            timelineDirector.time = 0;
            timelineDirector.Evaluate();
            
            Debug.Log("Fallback method - Start: " + originalStartPosition + ", End: " + originalEndPosition);
            hasInitializedPositions = true;
        }
    }
    
    private void ExtractPositionsFromAnimationClip(AnimationClip clip)
    {
        originalStartPosition = EvaluatePositionAtTime(clip, 0);
        originalEndPosition = EvaluatePositionAtTime(clip, clip.length);
        
        Debug.Log("Extracted positions from infinite clip - Start: " + originalStartPosition + ", End: " + originalEndPosition);
        hasInitializedPositions = true;
    }
    
    private Vector3 EvaluatePositionAtTime(AnimationClip clip, float time)
    {
        Vector3 position = Vector3.zero;
        
        // Try to find position curves
        foreach (var binding in AnimationUtility.GetCurveBindings(clip))
        {
            if (binding.path == "" && binding.type == typeof(Transform))
            {
                if (binding.propertyName == "m_LocalPosition.x" ||
                    binding.propertyName == "localPosition.x")
                {
                    var curve = AnimationUtility.GetEditorCurve(clip, binding);
                    position.x = curve.Evaluate(time);
                }
                else if (binding.propertyName == "m_LocalPosition.y" ||
                         binding.propertyName == "localPosition.y")
                {
                    var curve = AnimationUtility.GetEditorCurve(clip, binding);
                    position.y = curve.Evaluate(time);
                }
                else if (binding.propertyName == "m_LocalPosition.z" ||
                         binding.propertyName == "localPosition.z")
                {
                    var curve = AnimationUtility.GetEditorCurve(clip, binding);
                    position.z = curve.Evaluate(time);
                }
            }
        }
        
        return position;
    }
    
    void Update()
    {
        // Check for spacebar input to start timeline
        if (Input.GetKeyDown(KeyCode.Space) && !isTimelinePlaying)
        {
            Debug.Log("Spacebar pressed, starting timeline movement");
            StartTimelineMovement();
        }
        
        // Handle timeline progress
        if (isTimelinePlaying && timelineDirector != null)
        {
            UpdatePositionFromTimeline();
        }
        
        // Enable/disable player controller based on canPlayerControl
        if (playerController != null)
        {
            playerController.enabled = canPlayerControl;
        }
    }
    
    // Call this method to start the timeline movement
    public void StartTimelineMovement()
    {
        if (timelineDirector != null)
        {
            // Ensure positions are initialized
            if (!hasInitializedPositions)
            {
                ExtractTimelinePositions();
            }
            
            // Store the current position as the starting reference
            startPosition = characterTransform.position;
            
            // Reset and play the timeline
            timelineDirector.time = 0;
            timelineDirector.Play();
        }
    }
    
    private void UpdatePositionFromTimeline()
    {
        if (!hasInitializedPositions)
            return;
            
        // Get current normalized time (0 to 1)
        float duration = (float)timelineDirector.duration;
        float currentTime = (float)timelineDirector.time;
        
        if (duration <= 0)
            return;
            
        float normalizedTime = Mathf.Clamp01(currentTime / duration);
        
        // Calculate the relative movement from the original path
        Vector3 originalOffset = Vector3.Lerp(originalStartPosition, originalEndPosition, normalizedTime) - originalStartPosition;
        
        // Apply the offset to the character's starting position
        characterTransform.position = startPosition + originalOffset;
    }
    
    private void OnTimelineStarted(PlayableDirector director)
    {
        if (director == timelineDirector)
        {
            isTimelinePlaying = true;
            canPlayerControl = false;
            
            // Store starting position
            startPosition = characterTransform.position;
            
            Debug.Log("Timeline started. Player control disabled.");
        }
    }
    
    private void OnTimelineFinished(PlayableDirector director)
    {
        if (director == timelineDirector)
        {
            isTimelinePlaying = false;
            canPlayerControl = enablePlayerControlAfterTimeline;
            
            Debug.Log("Timeline finished. Player control " + (canPlayerControl ? "enabled." : "still disabled."));
        }
    }
    
    private void OnTimelinePaused(PlayableDirector director)
    {
        if (director == timelineDirector)
        {
            isTimelinePlaying = false;
            Debug.Log("Timeline paused.");
        }
    }
    
    // Method to manually toggle player control
    public void SetPlayerControl(bool enable)
    {
        canPlayerControl = enable;
    }
    
    private void OnDestroy()
    {
        // Clean up event subscriptions
        if (timelineDirector != null)
        {
            timelineDirector.played -= OnTimelineStarted;
            timelineDirector.stopped -= OnTimelineFinished;
            timelineDirector.paused -= OnTimelinePaused;
        }
    }
}
#endif