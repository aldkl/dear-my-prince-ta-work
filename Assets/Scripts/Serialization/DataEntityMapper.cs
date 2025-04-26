using System;
using System.Collections.Generic;
using System.Reflection;
using System.Linq;

public class DataEntityMapper
{
    // 기본 타입 파서 딕셔너리
    private readonly Dictionary<Type, Func<string, object>> _parsers = new Dictionary<Type, Func<string, object>>
    {
        { typeof(int), s => int.Parse(s) },
        { typeof(float), s => float.Parse(s) },
        { typeof(double), s => double.Parse(s) },
        { typeof(bool), s => bool.Parse(s) },
        { typeof(string), s => s },
    };
    
    // 매핑 정보 캐시
    private class MappingInfo
    {
        public PropertyInfo Property { get; set; }
        public Func<string, object> Parser { get; set; }
    }
    
    // 타입별 매핑 캐시
    private readonly Dictionary<Type, Dictionary<string, MappingInfo>> _mappingCache = 
        new Dictionary<Type, Dictionary<string, MappingInfo>>();
    
    public List<T> MapToEntities<T>(string[] headers, List<string[]> rows) where T : new()
    {
        // 매핑 정보 캐싱 (초기 1회만 리플렉션 사용)
        var entityType = typeof(T);
        if (!_mappingCache.TryGetValue(entityType, out var mappings))
        {
            mappings = BuildMappings<T>(headers);
            if(mappings.Count == 0)
                throw new Exception("no mapping found");
            _mappingCache[entityType] = mappings;
        }
        
        List<T> entities = new List<T>(rows.Count);
        
        // 행별 데이터 처리
        for (int i = 0; i < rows.Count; i++)
        {
            var row = rows[i];
            T entity = new T();
            
            try
            {
                for (int j = 0; j < headers.Length && j < row.Length; j++)
                {
                    string header = headers[j];
                    string value = row[j];
                    
                    if (string.IsNullOrEmpty(value))
                        continue;
                        
                    if (mappings.TryGetValue(header, out var mapping))
                    {
                        try
                        {
                            object parsedValue = mapping.Parser(value);
                            mapping.Property.SetValue(entity, parsedValue);
                        }
                        catch (Exception ex)
                        {
                            throw new Exception($"Failed to convert '{value}' to {mapping.Property.PropertyType.Name} for '{header}': {ex.Message}");
                        }
                    }
                }
                
                entities.Add(entity);
            }
            catch (Exception ex)
            {
                throw new Exception($"Error mapping row {i + 3} (including header and comment): {ex.Message}");
            }
        }
        
        return entities;
    }
    
    // 매핑 정보 초기 구성 (리플렉션 사용 부분)
    private Dictionary<string, MappingInfo> BuildMappings<T>(string[] headers) where T : new()
    {
        var result = new Dictionary<string, MappingInfo>(StringComparer.OrdinalIgnoreCase);
        var type = typeof(T);
        
        // 프로퍼티 정보 수집
        var properties = type.GetProperties()
            .ToDictionary(p => p.Name);
            
        foreach (var header in headers)
        {
            if (properties.TryGetValue(header, out var property))
            {
                Func<string, object> parser;
                
                if (_parsers.TryGetValue(property.PropertyType, out var registeredParser))
                {
                    parser = registeredParser;
                }
                else if (property.PropertyType.IsEnum)
                {
                    // 열거형 타입 처리
                    parser = s => Enum.Parse(property.PropertyType, s, true);
                }
                else
                {
                    // 지원되지 않는 타입은 건너뛰기
                    continue;
                }
                
                result[header] = new MappingInfo { 
                    Property = property, 
                    Parser = parser 
                };
            }
        }
        
        return result;
    }
    
    // 추가 타입 파서 등록
    public void RegisterParser<T>(Func<string, T> parser)
    {
        _parsers[typeof(T)] = s => parser(s);
    }
}