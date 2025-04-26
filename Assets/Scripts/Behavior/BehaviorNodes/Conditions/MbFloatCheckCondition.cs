using System;
using System.Reflection;
using Unity.Behavior;
using UnityEngine;

[Serializable, Unity.Properties.GeneratePropertyBag]
[Condition(name: "MBValueCheck", story: "[self] [propertyName] check [compare] [compareValue]", category: "Conditions", id: "51e25d747d7ceb15547b06e8de3587c2")]
public partial class MbValueCheckCondition : Condition
{
    [SerializeReference] public BlackboardVariable<MonsterBase> self;
    [SerializeReference] public BlackboardVariable<string> propertyName;
    [Comparison(comparisonType: ComparisonType.All)]
    [SerializeReference] public BlackboardVariable<ConditionOperator> compare;
    [SerializeReference] public BlackboardVariable<string> compareValue;

    public override bool IsTrue()
    {
        if (self == null || self.Value == null || string.IsNullOrEmpty(propertyName?.Value) || string.IsNullOrEmpty(compareValue?.Value))
        {
            Debug.LogWarning("MbValueCheckCondition: Missing required values");
            return false;
        }

        try
        {
            // MonsterBase에서 프로퍼티나 필드 값을 가져옴
            var monsterValue = GetValueFromMonster(self.Value, propertyName.Value);
            
            if (monsterValue == null)
            {
                Debug.LogWarning($"Property or field '{propertyName.Value}' not found in MonsterBase");
                return false;
            }

            // 비교 수행
            return CompareValues(monsterValue, compareValue.Value, compare.Value);
        }
        catch (Exception ex)
        {
            Debug.LogError($"Error in MbValueCheckCondition: {ex.Message}");
            return false;
        }
    }

    private object GetValueFromMonster(MonsterBase monster, string propertyName)
    {
        Type type = monster.GetType();

        // 먼저 프로퍼티를 확인
        PropertyInfo property = type.GetProperty(propertyName, 
            BindingFlags.Public | BindingFlags.NonPublic | 
            BindingFlags.Instance | BindingFlags.Static);
        
        if (property != null)
        {
            return property.GetValue(monster);
        }

        // 프로퍼티가 없으면 필드를 확인
        FieldInfo field = type.GetField(propertyName,
            BindingFlags.Public | BindingFlags.NonPublic | 
            BindingFlags.Instance | BindingFlags.Static);
        
        if (field != null)
        {
            return field.GetValue(monster);
        }

        return null;
    }

    private bool CompareValues(object monsterValue, string compareValueStr, ConditionOperator op)
    {
        // 타입에 따른 비교 로직
        if (monsterValue is float floatValue)
        {
            if (float.TryParse(compareValueStr, out float compareFloat))
            {
                return CompareNumbers(floatValue, compareFloat, op);
            }
        }
        else if (monsterValue is int intValue)
        {
            if (int.TryParse(compareValueStr, out int compareInt))
            {
                return CompareNumbers(intValue, compareInt, op);
            }
        }
        else if (monsterValue is bool boolValue)
        {
            if (bool.TryParse(compareValueStr, out bool compareBool))
            {
                return CompareBooleans(boolValue, compareBool, op);
            }
        }

        Debug.LogWarning($"Unsupported value type: {monsterValue.GetType()}");
        return false;
    }

    private bool CompareNumbers<T>(T value1, T value2, ConditionOperator op) where T : IComparable<T>
    {
        int comparisonResult = value1.CompareTo(value2);
        
        switch (op)
        {
            case ConditionOperator.Equal:
                return comparisonResult == 0;
            case ConditionOperator.NotEqual:
                return comparisonResult != 0;
            case ConditionOperator.Greater:
                return comparisonResult > 0;
            case ConditionOperator.GreaterOrEqual:
                return comparisonResult >= 0;
            case ConditionOperator.Lower:
                return comparisonResult < 0;
            case ConditionOperator.LowerOrEqual:
                return comparisonResult <= 0;
            default:
                return false;
        }
    }

    private bool CompareBooleans(bool value1, bool value2, ConditionOperator op)
    {
        switch (op)
        {
            case ConditionOperator.Equal:
                return value1 == value2;
            case ConditionOperator.NotEqual:
                return value1 != value2;
            default:
                Debug.LogWarning($"Operator {op} not supported for boolean values");
                return false;
        }
    }

}