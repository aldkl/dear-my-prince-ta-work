using UnityEngine;

public class ModelController : MonoBehaviour
{
    public Vector3 InitialPosition;
    public Quaternion InitialRotation;
    public Vector2Int GridPosition { get; private set; } = new Vector2Int(-1, -1);
    public float CurrentRotation { get; private set; } = 0f;
    
    public void SetInitialTransform(Vector3 position, float rotationYDegrees)
    {
        InitialPosition = position;
        InitialRotation = Quaternion.Euler(0f, rotationYDegrees, 0f);
        CurrentRotation = rotationYDegrees;
        
        transform.SetPositionAndRotation(InitialPosition, InitialRotation);
    }
    
    public void ResetToInitialTransform()
    {
        transform.SetPositionAndRotation(InitialPosition, InitialRotation);
        CurrentRotation = InitialRotation.eulerAngles.y;
    }
    
    public void SetTransform(Vector3 position, Quaternion rotation)
    {
        transform.SetPositionAndRotation(position, rotation);
        CurrentRotation = rotation.eulerAngles.y;
    }
    
    public void ApplyLocalOffset(Vector3 localPositionOffset, Quaternion localRotationOffset)
    {
        Vector3 worldOffset = transform.TransformDirection(localPositionOffset);
        Quaternion newRotation = InitialRotation * localRotationOffset;
        
        transform.SetPositionAndRotation(InitialPosition + worldOffset, newRotation);
        CurrentRotation = transform.eulerAngles.y;
    }
    
    public void SetGridPosition(Vector2Int gridPos)
    {
        GridPosition = gridPos;
    }
    
    public void SetRotation(float yDegrees)
    {
        CurrentRotation = yDegrees;
        transform.rotation = Quaternion.Euler(0f, yDegrees, 0f);
    }
    
    public void ResetRotation()
    {
        SetRotation(0f);
    }
    
    public void Rotate90Clockwise()
    {
        SetRotation((CurrentRotation + 90f) % 360f);
    }
    
    public void Rotate90CounterClockwise()
    {
        SetRotation((CurrentRotation - 90f + 360f) % 360f);
    }
    
    public void Rotate5Clockwise()
    {
        SetRotation((CurrentRotation + 5f) % 360f);
    }
    
    public void Rotate5CounterClockwise()
    {
        SetRotation((CurrentRotation - 5f + 360f) % 360f);
    }
}