using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "ProjectTagsData", menuName = "Project/Tags Data")]
public class ProjectTagsData : SingletonSO<ProjectTagsData>
{
    public List<string> tags = new List<string>();
}