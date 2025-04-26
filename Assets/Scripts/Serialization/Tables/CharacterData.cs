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
public class CharacterData
{
    public int Char_Code { get; set; }
    public int Char_HP { get; set; }
    public int Char_SP { get; set; }
    public int Char_Atk1 { get; set; }
    public int Char_Atk2 { get; set; }
    public int Char_Atk3 { get; set; }
    // 다른 테이블 참조를 위한 ID (단일 문자열로 저장)
    public int Char_Atk4 { get; set; }
    public int Char_AtkRange { get; set; }
    public float Char_AtkSpeed { get; set; }
    public float Char_MoveSpeed { get; set; }
    public int Char_JumpPower { get; set; }
    public int Char_DashRange { get; set; }
    public int Char_DashCooldown { get; set; }
    public int Char_Invitime { get; set; }
}