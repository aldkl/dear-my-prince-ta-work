using System;
using System.Collections.Generic;
using LogSystem;
using UnityEngine;

public class SkillData
{
    public int Pet_Code { get; set; }
    public int Skill_Type { get; set; }
    public int Skill_Level { get; set; }
    public string Skill_Cord { get; set; }
    public int Need_Point { get; set; }
    public string Skill_Stat { get; set; }
}
[Serializable]
public class CharacterData: IDependentData
{
    public int Mell_Code { get; set; }
    public int Character_Level { get; set; }
    public string Character_Code { get; set; }
    public int Need_Exp { get; set; }
    public int Health_Point { get; set; }
    public float Move_Speed { get; set; }
    // 다른 테이블 참조를 위한 ID (단일 문자열로 저장)
    public string Skill_Id { get; set; }
    
    // 런타임에만 사용되는 실제 참조 객체
    [NonSerialized]
    public SkillData Skill;
    
    public void RegisterDependencies(DataManager dataManager)
    {
        dataManager.RegisterDependency<CharacterData, SkillData>();
    }
    
    public bool ResolveDependencies(DataManager dataManager)
    {
        if (string.IsNullOrEmpty(Skill_Id))
            return true;
            
        // 복합키 파싱 (예: "1:2:3" 형태)
        string[] parts = Skill_Id.Split(':');
        
        if (parts.Length < 3)
        {
            DevLog.LogError($"Character {Character_Level}의 스킬 ID 형식이 잘못되었습니다: {Skill_Id}");
            return false;
        }
        
        // 파싱 및 검증
        if (!int.TryParse(parts[0], out int petCode) || 
            !int.TryParse(parts[1], out int skillType))
        {
            DevLog.LogError($"Character {Character_Level}의 스킬 ID 파싱 실패: {Skill_Id}");
            return false;
        }
        
        // 복합키로 데이터 찾기
        var skillRepo = dataManager.GetRepository<SkillData>();
        Skill = skillRepo.Find(s => 
            s.Pet_Code == petCode && 
            s.Skill_Type == skillType && 
            s.Skill_Cord == parts[2]);
        
        if (Skill == null)
        {
            Debug.LogError($"Character {Character_Level}가 참조하는 스킬을 찾을 수 없습니다: {Skill_Id}");
            return false;
        }
        
        return true;
    }
}