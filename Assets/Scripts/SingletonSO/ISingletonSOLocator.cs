using UnityEngine;

/// <summary>
/// 싱글톤 스크립터블 오브젝트를 찾는 인터페이스
/// </summary>
public interface ISingletonSOLocator
{
    /// <summary>
    /// 특정 타입의 싱글톤 스크립터블 오브젝트를 찾아 반환합니다.
    /// </summary>
    /// <typeparam name="T">찾으려는 스크립터블 오브젝트 타입</typeparam>
    /// <returns>찾은 스크립터블 오브젝트 인스턴스, 없으면 null</returns>
    T LocateSingletonAsset<T>() where T : ScriptableObject;
}