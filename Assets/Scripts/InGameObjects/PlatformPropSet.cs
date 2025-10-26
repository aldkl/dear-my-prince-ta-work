using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(menuName = "Level/Platform Prop Set")]
public class PlatformPropSet : ScriptableObject
{
    [Header("Edge Pieces")]
    public GameObject leftCapPrefab;    // 왼쪽 끝
    public GameObject rightCapPrefab;   // 오른쪽 끝

    [Header("Middle Variants (Random Pick)")]
    public List<GameObject> middlePrefabs = new List<GameObject>();

    [Header("Default Layout Settings")]
    public float defaultSpacingX = 1f;  // 기본 간격(=타일폭)
    public float defaultYOffset = 0f;
    public float defaultZOffset = 0f;
}