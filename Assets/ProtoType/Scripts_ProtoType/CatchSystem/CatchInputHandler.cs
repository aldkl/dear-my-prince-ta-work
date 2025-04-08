using System;
using System.Collections.Generic;
using LogSystem;
using UnityEngine;
public class CatchInputHandler : MonoBehaviour
{
    public event Action<Vector3> OnCatchAttempt;
    public event Action OnCatchCancel;
    public event Action<Vector3> OnCatchRelease;
    [SerializeField] private float velocityCalculationInterval = 0.1f;
    [SerializeField] private float velocityScale = 1.0f;
    private Vector3 lastMousePosition;
    private Vector3 mouseVelocity;
    private bool isCapturing = false;
    private float timeSinceLastVelocityCalculation = 0f;
    private Vector3 positionAtLastInterval;
    private float referenceScreenWidth;
    private float referenceScreenHeight;

    private void Start()
    {
        lastMousePosition = Input.mousePosition;
        positionAtLastInterval = Input.mousePosition;
        referenceScreenWidth = 1920f;
        referenceScreenHeight = 1080f;
    }

    private bool mouseDownDetected = false;
    private bool mouseRightDownDetected = false;
    private bool mouseUpDetected = false;

    private void Update()
    {
        // 마우스 이벤트 감지만 여기서 처리 (놓치지 않기 위해)
        if (!isCapturing && Input.GetMouseButtonDown(0))
        {
            mouseDownDetected = true;
        }

        if (isCapturing)
        {
            if (Input.GetMouseButtonDown(1))
            {
                mouseRightDownDetected = true;
            }

            if (Input.GetMouseButtonUp(0))
            {
                mouseUpDetected = true;
            }
        }
    }

    private void FixedUpdate()
    {
        CalculateMouseVelocity();

        // 감지된 이벤트 처리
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
                OnCatchRelease?.Invoke(Vector3.zero);
                isCapturing = false;
                mouseUpDetected = false;
            }
        }
    }

    private void CalculateMouseVelocity()
    {
        Vector3 currentMousePosition = Input.mousePosition;

        // 고정된 시간 간격으로 속도 계산 (timeScale 영향 없이)
        Vector3 frameDisplacement = currentMousePosition - lastMousePosition;
        Vector3 frameVelocity = frameDisplacement / Time.fixedUnscaledDeltaTime;

        // 해상도에 따른 스케일 조정
        float widthRatio = referenceScreenWidth / Screen.width;
        float heightRatio = referenceScreenHeight / Screen.height;

        // 스케일 적용
        frameVelocity = new Vector3(
            frameVelocity.x * widthRatio,
            frameVelocity.y * heightRatio,
            0
        ) * velocityScale;

        // 빠른 움직임 포착을 위해 프레임 속도가 크면 즉시 적용
        if (frameVelocity.sqrMagnitude > mouseVelocity.sqrMagnitude)
        {
            mouseVelocity = frameVelocity;
        }

        // 간격 기반 속도 계산 (안정성을 위해, timeScale 영향 없이)
        timeSinceLastVelocityCalculation += Time.fixedUnscaledDeltaTime;
        if (timeSinceLastVelocityCalculation >= velocityCalculationInterval)
        {
            // 안정적인 속도 계산을 위해 간격 동안의 변위 사용
            Vector3 intervalDisplacement = currentMousePosition - positionAtLastInterval;
            Vector3 intervalVelocity = new Vector3(
                intervalDisplacement.x * widthRatio,
                intervalDisplacement.y * heightRatio,
                0
            ) / velocityCalculationInterval * velocityScale;

            // 간격 속도가 현재 속도보다 작으면 점진적으로 감소
            if (intervalVelocity.sqrMagnitude < mouseVelocity.sqrMagnitude * 0.8f)
            {
                mouseVelocity = Vector3.Lerp(mouseVelocity, intervalVelocity, 0.5f);
            }

            positionAtLastInterval = currentMousePosition;
            timeSinceLastVelocityCalculation = 0f;
        }

        lastMousePosition = currentMousePosition;
    }

    public Vector3 GetMouseVelocityInWorldSpace(Camera mainCamera, float distanceFromCamera)
    {
        Vector3 screenVelocityDir;
        float velocityMagnitude = mouseVelocity.magnitude;

        if (velocityMagnitude < 0.0001f)
        {
            return Vector3.zero;
        }

        screenVelocityDir = mouseVelocity / velocityMagnitude;

        Vector3 mousePos = Input.mousePosition;
        

        Vector3 worldPos = mainCamera.ScreenToWorldPoint(new Vector3(
            mousePos.x,
            mousePos.y,
            distanceFromCamera
        ));

        Vector3 screenPosWithVelocity = new Vector3(
            mousePos.x + screenVelocityDir.x * 100,
            mousePos.y + screenVelocityDir.y * 100,
            mousePos.z
        );

        // 예측 위치를 화면 경계로 클램핑
        screenPosWithVelocity.x = Mathf.Clamp(screenPosWithVelocity.x, 0, Screen.width);
        screenPosWithVelocity.y = Mathf.Clamp(screenPosWithVelocity.y, 0, Screen.height);

        Vector3 worldPosWithVelocity = mainCamera.ScreenToWorldPoint(new Vector3(
            screenPosWithVelocity.x,
            screenPosWithVelocity.y,
            distanceFromCamera
        ));

        Vector3 worldDirection = (worldPosWithVelocity - worldPos).normalized;
        return worldDirection * (velocityMagnitude * 0.01f);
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