using System;
using System.Collections.Generic;
using LogSystem;
using UnityEngine;
using UnityEngine.InputSystem;

public class CatchInputHandler : MonoBehaviour
{
    public event Action<Vector3> OnCatchAttempt;
    public event Action OnCatchCancel;
    public event Action OnCatchRelease;

    [SerializeField] private float velocityCalculationInterval = 0.1f;
    [SerializeField] private float velocityScale = 1.0f;
    [SerializeField] private int velocityBufferSize = 5;

    private Vector3 lastMousePosition;
    private Vector3 mouseVelocity;
    private bool isCapturing = false;
    private float timeSinceLastVelocityCalculation = 0f;
    private Vector3 positionAtLastInterval;
    private float referenceScreenWidth;
    private float referenceScreenHeight;
    private Queue<Vector3> recentVelocities;
    private bool isMouseInScreen = true;
    private bool wasMouseInScreen = true;

    private void Start()
    {
        lastMousePosition = Input.mousePosition;
        positionAtLastInterval = Input.mousePosition;
        referenceScreenWidth = 1920f;
        referenceScreenHeight = 1080f;
        recentVelocities = new Queue<Vector3>(velocityBufferSize);
    }

    private bool mouseDownDetected = false;
    private bool mouseRightDownDetected = false;
    private bool mouseUpDetected = false;

    private void Update()
    {
        if (!isCapturing && InputManager.Instance.GetMouseButtonDown(InputKey.MouseLeft))
        {
            mouseDownDetected = true;
        }

        if (isCapturing)
        {
            if (InputManager.Instance.GetMouseButtonDown(InputKey.MouseRight))
            {
                mouseRightDownDetected = true;
            }

            if (InputManager.Instance.GetMouseButtonUp(InputKey.MouseLeft))
            {
                mouseUpDetected = true;
            }
        }
    }

    private void FixedUpdate()
    {
        CalculateMouseVelocity();

        if (!isCapturing)
        {
            if (mouseDownDetected)
            {
                OnCatchAttempt?.Invoke(Input.mousePosition);
                isCapturing = true;
                mouseDownDetected = false;
            }
        }
        else
        {
            if (mouseRightDownDetected)
            {
                OnCatchCancel?.Invoke();
                isCapturing = false;
                mouseRightDownDetected = false;
            }

            if (mouseUpDetected)
            {
                OnCatchRelease?.Invoke();
                isCapturing = false;
                mouseUpDetected = false;
            }
        }
    }

    private bool IsMousePositionValid(Vector3 mousePos)
    {
        return mousePos.x >= 0 && mousePos.x <= Screen.width &&
               mousePos.y >= 0 && mousePos.y <= Screen.height;
    }

    private void CalculateMouseVelocity()
    {
        Vector3 currentMousePosition = Input.mousePosition;
        isMouseInScreen = IsMousePositionValid(currentMousePosition);

        float widthRatio = referenceScreenWidth / Screen.width;
        float heightRatio = referenceScreenHeight / Screen.height;

        // 화면 밖 처리 - 마우스가 화면 밖으로 나가면 마지막 위치만 업데이트하고 속도 계산은 유지
        if (!isMouseInScreen)
        {
            // 마우스가 화면 밖으로 나간 경우, 화면 내부의 마지막 위치 유지
            // 이렇게 하면 화면으로 다시 들어올 때 비정상적인 변위 계산을 방지
            wasMouseInScreen = false;
            return;
        }

        // 화면 안으로 다시 들어온 경우 마지막 위치 재설정
        if (!wasMouseInScreen && isMouseInScreen)
        {
            lastMousePosition = currentMousePosition;
            positionAtLastInterval = currentMousePosition;
            wasMouseInScreen = true;
            return;
        }

        Vector3 frameDisplacement = currentMousePosition - lastMousePosition;
        Vector3 frameVelocity = frameDisplacement / Time.fixedUnscaledDeltaTime;

        // 해상도에 따른 스케일 적용
        frameVelocity = new Vector3(
            frameVelocity.x * widthRatio,
            frameVelocity.y * heightRatio,
            0
        ) * velocityScale;

        // 빠른 던지기 동작 포착을 위해 프레임 속도가 현재 마우스 속도보다 크면 즉시 적용
        if (frameVelocity.magnitude > mouseVelocity.magnitude)
        {
            mouseVelocity = frameVelocity;
        }

        // 최근 속도 기록 (부드러운 평균화를 위해)
        if (frameVelocity.magnitude > 0.1f)
        {
            while (recentVelocities.Count >= velocityBufferSize)
            {
                recentVelocities.Dequeue();
            }
            recentVelocities.Enqueue(frameVelocity);
        }

        // 간격 기반 속도 계산 (안정성을 위해, timeScale 영향 없이)
        timeSinceLastVelocityCalculation += Time.fixedUnscaledDeltaTime;
        if (timeSinceLastVelocityCalculation >= velocityCalculationInterval)
        {
            Vector3 intervalDisplacement = currentMousePosition - positionAtLastInterval;
            Vector3 intervalVelocity = new Vector3(
                intervalDisplacement.x * widthRatio,
                intervalDisplacement.y * heightRatio,
                0
            ) / velocityCalculationInterval * velocityScale;

            // 기존 속도와 새 속도 사이의 보간
            mouseVelocity = Vector3.Lerp(mouseVelocity, intervalVelocity, 0.5f);
            
            // 최근 속도 평균 적용 (부드러운 움직임을 위해)
            if (recentVelocities.Count > 0)
            {
                Vector3 avgVelocity = Vector3.zero;
                foreach (var vel in recentVelocities)
                {
                    avgVelocity += vel;
                }
                avgVelocity /= recentVelocities.Count;
                
                // 빠른 움직임은 유지하면서 평균화 적용
                float blendFactor = Mathf.Clamp01(recentVelocities.Count / (float)velocityBufferSize) * 0.3f;
                mouseVelocity = Vector3.Lerp(mouseVelocity, avgVelocity, blendFactor);
            }

            positionAtLastInterval = currentMousePosition;
            timeSinceLastVelocityCalculation = 0f;
        }

        lastMousePosition = currentMousePosition;
        wasMouseInScreen = isMouseInScreen;
    }

    private Vector3 ClampToScreen(Vector3 position)
    {
        return new Vector3(
            Mathf.Clamp(position.x, 0, Screen.width),
            Mathf.Clamp(position.y, 0, Screen.height),
            position.z
        );
    }

    public Vector3 GetMouseVelocityInWorldSpace(Camera mainCamera, float distanceFromCamera)
    {
        // 최소 속도 검사 - 너무 작은 속도는 무시
        if (mouseVelocity.magnitude < 0.0001f)
        {
            return Vector3.zero;
        }

        // 화면 밖 처리 - 화면 밖에서는 마지막으로 계산된 속도 유지
        Vector3 mousePos = Input.mousePosition;
        if (!isMouseInScreen)
        {
            mousePos = ClampToScreen(mousePos);
        }

        Vector3 screenVelocityDir = mouseVelocity.normalized;
        Vector3 worldPos = mainCamera.ScreenToWorldPoint(new Vector3(
            mousePos.x,
            mousePos.y,
            distanceFromCamera
        ));

        // 속도 방향으로 예측된 스크린 위치 계산 (예측 거리 조정 가능)
        Vector3 screenPosWithVelocity = new Vector3(
            mousePos.x + screenVelocityDir.x * 100, // 예측 거리 증가 (던지기에 적합하게)
            mousePos.y + screenVelocityDir.y * 100,
            mousePos.z
        );

        // 예측 위치를 화면 경계로 클램핑
        Vector3 originalDir = (screenPosWithVelocity - mousePos).normalized;
        screenPosWithVelocity = ClampToScreen(screenPosWithVelocity);

        // 클램핑 후 예측 위치의 월드 좌표 계산
        Vector3 worldPosWithVelocity = mainCamera.ScreenToWorldPoint(new Vector3(
            screenPosWithVelocity.x,
            screenPosWithVelocity.y,
            distanceFromCamera
        ));

        // 월드 공간에서의 속도 방향 계산
        Vector3 worldDirection = (worldPosWithVelocity - worldPos).normalized;
        
        // 클램핑으로 인한 방향 반전 검사 및 수정
        // 클램핑된 방향이 원래 방향과 반대라면 원래 스크린 방향 사용
        if (Vector3.Dot(originalDir, (screenPosWithVelocity - mousePos).normalized) < 0.7f)
        {
            // 원래 방향 유지를 위해 스크린 속도 방향을 월드 공간으로 변환
            Vector3 screenPoint1 = mousePos;
            Vector3 screenPoint2 = new Vector3(
                mousePos.x + screenVelocityDir.x,
                mousePos.y + screenVelocityDir.y,
                mousePos.z
            );
            
            Vector3 worldPoint1 = mainCamera.ScreenToWorldPoint(new Vector3(screenPoint1.x, screenPoint1.y, distanceFromCamera));
            Vector3 worldPoint2 = mainCamera.ScreenToWorldPoint(new Vector3(screenPoint2.x, screenPoint2.y, distanceFromCamera));
            
            worldDirection = (worldPoint2 - worldPoint1).normalized;
        }
        
        // 던지기에 적합하게 속도 스케일 조정
        return worldDirection * (mouseVelocity.magnitude * 0.01f);
    }

    public Vector3 GetMouseVelocity()
    {
        return mouseVelocity;
    }

    public Vector3 GetMousePosition()
    {
        return Input.mousePosition;
    }
}