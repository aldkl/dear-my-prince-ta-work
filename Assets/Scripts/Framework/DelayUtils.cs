using System;
using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine;

/// <summary>
/// UniTask를 활용하여 지연 시간 후 콜백을 실행하는 유틸리티 클래스
/// </summary>
public static class DelayUtils
{
    // 키별 취소 토큰 소스를 관리하는 딕셔너리
    private static readonly Dictionary<string, CancellationTokenSource> _delayCancellationSources = new Dictionary<string, CancellationTokenSource>();
    
    /// <summary>
    /// 지정된 시간(초) 후에 콜백 액션을 실행합니다.
    /// </summary>
    /// <param name="seconds">지연 시간(초)</param>
    /// <param name="callback">지연 후 실행할 콜백 액션</param>
    /// <param name="timing">유니티 이벤트 타이밍(기본값: PlayerLoop.Update)</param>
    /// <param name="cancellationToken">작업 취소를 위한 토큰(선택사항)</param>
    /// <returns>UniTask</returns>
    public static async UniTask DelaySeconds(float seconds, Action callback, PlayerLoopTiming timing = PlayerLoopTiming.Update, CancellationToken cancellationToken = default)
    {
        await UniTask.Delay(TimeSpan.FromSeconds(seconds), DelayType.DeltaTime, timing, cancellationToken);
        callback?.Invoke();
    }

    /// <summary>
    /// 키를 사용하여 지정된 시간(초) 후에 콜백 액션을 실행합니다.
    /// 동일한 키로 재호출 시 이전 타이머는 취소되고 새로운 타이머가 시작됩니다.
    /// </summary>
    /// <param name="key">딜레이를 식별하는 고유 키</param>
    /// <param name="seconds">지연 시간(초)</param>
    /// <param name="callback">지연 후 실행할 콜백 액션</param>
    /// <param name="timing">유니티 이벤트 타이밍(기본값: PlayerLoop.Update)</param>
    /// <returns>UniTask</returns>
    public static async UniTask DelaySecondsWithKey(string key, float seconds, Action callback, PlayerLoopTiming timing = PlayerLoopTiming.Update)
    {
        // 이전에 동일한 키로 등록된 딜레이가 있으면 취소
        CancelDelayWithKey(key);
        
        // 새로운 취소 토큰 소스 생성 및 등록
        var cts = new CancellationTokenSource();
        _delayCancellationSources[key] = cts;
        
        // 딜레이 실행
        await DelaySecondsInternal(key, seconds, callback, timing, cts.Token);
    }
    
    /// <summary>
    /// 키로 식별되는 딜레이를 취소합니다.
    /// </summary>
    /// <param name="key">취소할 딜레이의 키</param>
    public static void CancelDelayWithKey(string key)
    {
        if (_delayCancellationSources.TryGetValue(key, out var cts))
        {
            if (!cts.IsCancellationRequested)
            {
                cts.Cancel();
                cts.Dispose();
            }
            _delayCancellationSources.Remove(key);
        }
    }
    
    /// <summary>
    /// 등록된 모든 키 기반 딜레이를 취소합니다.
    /// </summary>
    public static void CancelAllKeyDelays()
    {
        foreach (var cts in _delayCancellationSources.Values)
        {
            if (!cts.IsCancellationRequested)
            {
                cts.Cancel();
                cts.Dispose();
            }
        }
        _delayCancellationSources.Clear();
    }
    
    // 내부적으로 사용되는 딜레이 메서드
    private static async UniTask DelaySecondsInternal(string key, float seconds, Action callback, PlayerLoopTiming timing, CancellationToken cancellationToken)
    {
        try
        {
            await UniTask.Delay(TimeSpan.FromSeconds(seconds), DelayType.DeltaTime, timing, cancellationToken);
            callback?.Invoke();
        }
        catch (OperationCanceledException)
        {
            
        }
        catch (Exception e)
        {
            Debug.LogException(e);
        }
        finally
        {
            // 작업이 완료되면 딕셔너리에서 제거
            if (_delayCancellationSources.ContainsKey(key))
            {
                _delayCancellationSources.Remove(key);
            }
        }
    }

    /// <summary>
    /// 지정된 시간(밀리초) 후에 콜백 액션을 실행합니다.
    /// </summary>
    /// <param name="milliseconds">지연 시간(밀리초)</param>
    /// <param name="callback">지연 후 실행할 콜백 액션</param>
    /// <param name="timing">유니티 이벤트 타이밍(기본값: PlayerLoop.Update)</param>
    /// <param name="cancellationToken">작업 취소를 위한 토큰(선택사항)</param>
    /// <returns>UniTask</returns>
    public static async UniTask DelayMilliseconds(int milliseconds, Action callback, PlayerLoopTiming timing = PlayerLoopTiming.Update, CancellationToken cancellationToken = default)
    {
        await UniTask.Delay(milliseconds, DelayType.DeltaTime, timing, cancellationToken);
        callback?.Invoke();
    }
    
    /// <summary>
    /// 키를 사용하여 지정된 시간(밀리초) 후에 콜백 액션을 실행합니다.
    /// 동일한 키로 재호출 시 이전 타이머는 취소되고 새로운 타이머가 시작됩니다.
    /// </summary>
    /// <param name="key">딜레이를 식별하는 고유 키</param>
    /// <param name="milliseconds">지연 시간(밀리초)</param>
    /// <param name="callback">지연 후 실행할 콜백 액션</param>
    /// <param name="timing">유니티 이벤트 타이밍(기본값: PlayerLoop.Update)</param>
    /// <returns>UniTask</returns>
    public static UniTask DelayMillisecondsWithKey(string key, int milliseconds, Action callback, PlayerLoopTiming timing = PlayerLoopTiming.Update)
    {
        // 이전에 동일한 키로 등록된 딜레이가 있으면 취소
        CancelDelayWithKey(key);
        
        // 새로운 취소 토큰 소스 생성 및 등록
        var cts = new CancellationTokenSource();
        _delayCancellationSources[key] = cts;
        
        // 딜레이 실행
        return DelayMillisecondsInternal(key, milliseconds, callback, timing, cts.Token);
    }
    
    // 내부적으로 사용되는 밀리초 딜레이 메서드
    private static async UniTask DelayMillisecondsInternal(string key, int milliseconds, Action callback, PlayerLoopTiming timing, CancellationToken cancellationToken)
    {
        try
        {
            await UniTask.Delay(milliseconds, DelayType.DeltaTime, timing, cancellationToken);
            callback?.Invoke();
        }
        catch (OperationCanceledException)
        {
            // 취소된 경우 아무것도 하지 않음
        }
        finally
        {
            // 작업이 완료되면 딕셔너리에서 제거
            if (_delayCancellationSources.ContainsKey(key))
            {
                _delayCancellationSources.Remove(key);
            }
        }
    }

    /// <summary>
    /// 지정된 프레임 수만큼 대기 후 콜백 액션을 실행합니다.
    /// </summary>
    /// <param name="frameCount">대기할 프레임 수</param>
    /// <param name="callback">지연 후 실행할 콜백 액션</param>
    /// <param name="timing">유니티 이벤트 타이밍(기본값: PlayerLoop.Update)</param>
    /// <param name="cancellationToken">작업 취소를 위한 토큰(선택사항)</param>
    /// <returns>UniTask</returns>
    public static async UniTask DelayFrames(int frameCount, Action callback, PlayerLoopTiming timing = PlayerLoopTiming.Update, CancellationToken cancellationToken = default)
    {
        await UniTask.DelayFrame(frameCount, timing, cancellationToken);
        callback?.Invoke();
    }
    
    /// <summary>
    /// 키를 사용하여 지정된 프레임 수만큼 대기 후 콜백 액션을 실행합니다.
    /// 동일한 키로 재호출 시 이전 타이머는 취소되고 새로운 타이머가 시작됩니다.
    /// </summary>
    /// <param name="key">딜레이를 식별하는 고유 키</param>
    /// <param name="frameCount">대기할 프레임 수</param>
    /// <param name="callback">지연 후 실행할 콜백 액션</param>
    /// <param name="timing">유니티 이벤트 타이밍(기본값: PlayerLoop.Update)</param>
    /// <returns>UniTask</returns>
    public static UniTask DelayFramesWithKey(string key, int frameCount, Action callback, PlayerLoopTiming timing = PlayerLoopTiming.Update)
    {
        // 이전에 동일한 키로 등록된 딜레이가 있으면 취소
        CancelDelayWithKey(key);
        
        // 새로운 취소 토큰 소스 생성 및 등록
        var cts = new CancellationTokenSource();
        _delayCancellationSources[key] = cts;
        
        // 딜레이 실행
        return DelayFramesInternal(key, frameCount, callback, timing, cts.Token);
    }
    
    // 내부적으로 사용되는 프레임 딜레이 메서드
    private static async UniTask DelayFramesInternal(string key, int frameCount, Action callback, PlayerLoopTiming timing, CancellationToken cancellationToken)
    {
        try
        {
            await UniTask.DelayFrame(frameCount, timing, cancellationToken);
            callback?.Invoke();
        }
        catch (OperationCanceledException)
        {
            // 취소된 경우 아무것도 하지 않음
        }
        finally
        {
            // 작업이 완료되면 딕셔너리에서 제거
            if (_delayCancellationSources.ContainsKey(key))
            {
                _delayCancellationSources.Remove(key);
            }
        }
    }

    /// <summary>
    /// 지정된 시간(초) 후에 값을 반환하는 콜백 함수를 실행합니다.
    /// </summary>
    /// <typeparam name="T">반환 값의 타입</typeparam>
    /// <param name="seconds">지연 시간(초)</param>
    /// <param name="resultCallback">지연 후 실행하고 값을 반환할 함수</param>
    /// <param name="timing">유니티 이벤트 타이밍(기본값: PlayerLoop.Update)</param>
    /// <param name="cancellationToken">작업 취소를 위한 토큰(선택사항)</param>
    /// <returns>콜백 함수의 반환 값</returns>
    public static async UniTask<T> DelaySecondsWithResult<T>(float seconds, Func<T> resultCallback, PlayerLoopTiming timing = PlayerLoopTiming.Update, CancellationToken cancellationToken = default)
    {
        await UniTask.Delay(TimeSpan.FromSeconds(seconds), DelayType.DeltaTime, timing, cancellationToken);
        return resultCallback != null ? resultCallback() : default;
    }

    /// <summary>
    /// 다음 프레임까지 대기한 후 콜백 액션을 실행합니다.
    /// </summary>
    /// <param name="callback">다음 프레임에 실행할 콜백 액션</param>
    /// <param name="timing">유니티 이벤트 타이밍(기본값: PlayerLoop.Update)</param>
    /// <param name="cancellationToken">작업 취소를 위한 토큰(선택사항)</param>
    /// <returns>UniTask</returns>
    public static async UniTask NextFrame(Action callback, PlayerLoopTiming timing = PlayerLoopTiming.Update, CancellationToken cancellationToken = default)
    {
        await UniTask.Yield(timing, cancellationToken);
        callback?.Invoke();
    }
    
    /// <summary>
    /// 키를 사용하여 다음 프레임까지 대기한 후 콜백 액션을 실행합니다.
    /// 동일한 키로 재호출 시 이전 타이머는 취소되고 새로운 타이머가 시작됩니다.
    /// </summary>
    /// <param name="key">딜레이를 식별하는 고유 키</param>
    /// <param name="callback">다음 프레임에 실행할 콜백 액션</param>
    /// <param name="timing">유니티 이벤트 타이밍(기본값: PlayerLoop.Update)</param>
    /// <returns>UniTask</returns>
    public static UniTask NextFrameWithKey(string key, Action callback, PlayerLoopTiming timing = PlayerLoopTiming.Update)
    {
        // 이전에 동일한 키로 등록된 딜레이가 있으면 취소
        CancelDelayWithKey(key);
        
        // 새로운 취소 토큰 소스 생성 및 등록
        var cts = new CancellationTokenSource();
        _delayCancellationSources[key] = cts;
        
        // 딜레이 실행
        return NextFrameInternal(key, callback, timing, cts.Token);
    }
    
    // 내부적으로 사용되는 다음 프레임 딜레이 메서드
    private static async UniTask NextFrameInternal(string key, Action callback, PlayerLoopTiming timing, CancellationToken cancellationToken)
    {
        try
        {
            await UniTask.Yield(timing, cancellationToken);
            callback?.Invoke();
        }
        catch (OperationCanceledException)
        {
            // 취소된 경우 아무것도 하지 않음
        }
        finally
        {
            // 작업이 완료되면 딕셔너리에서 제거
            if (_delayCancellationSources.ContainsKey(key))
            {
                _delayCancellationSources.Remove(key);
            }
        }
    }
    
    /// <summary>
    /// 특정 플레이어 루프 타이밍에서 다음 프레임까지 대기한 후 콜백 액션을 실행합니다.
    /// </summary>
    /// <param name="callback">실행할 콜백 액션</param>
    /// <param name="timing">유니티 이벤트 타이밍</param>
    /// <param name="cancellationToken">작업 취소를 위한 토큰(선택사항)</param>
    /// <returns>UniTask</returns>
    public static UniTask YieldTiming(Action callback, PlayerLoopTiming timing, CancellationToken cancellationToken = default)
    {
        return NextFrame(callback, timing, cancellationToken);
    }
}