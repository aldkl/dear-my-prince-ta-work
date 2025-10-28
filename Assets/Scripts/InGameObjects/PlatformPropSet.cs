// PlatformPropSet.cs
using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(menuName = "Level/Platform Prop Set")]
public class PlatformPropSet : ScriptableObject
{
    [Header("Edge Pieces")]
    public GameObject leftCapPrefab;    // 왼쪽 끝
    public GameObject rightCapPrefab;   // 오른쪽 끝
    
    [Header("Seams & Corners")]
    public GameObject verticalSeamPrefab;    // "|" 세로 이음새 (중앙 Z)
    public GameObject cornerFrontPrefab;     // 앞줄 코너(L) - 중앙Z의 세로와 연결
    public GameObject cornerBackPrefab;      // 뒷줄 코너(L)  - 중앙Z의 세로와 연결
    
    [Header("Middle Variants (Random Pick)")]
    public List<GameObject> middlePrefabs = new List<GameObject>();

    [Tooltip("middlePrefabs와 같은 길이 권장. 비어있거나 길이가 다르면 모든 가중치를 1로 취급합니다.")]
    public List<float> middlePrefabWeights = new List<float>();

    [Header("Default Layout Settings")]
    public float defaultSpacingX = 1f;  // 기본 간격(=타일폭)
    public float defaultYOffset = 0f;
    public float defaultZOffset = 0f;
}