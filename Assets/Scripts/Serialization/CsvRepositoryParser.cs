using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

public class CsvRepositoryParser
{
    public (string comment, string[] headers, List<string[]> rows) ParseCsvRepository(string csvContent)
    {
        // 줄바꿈 통일
        csvContent = csvContent.Replace("\r\n", "\n").Replace("\r", "\n");

        List<string[]> parsedLines = new List<string[]>();
        StringBuilder logicalLine = new StringBuilder();
        bool inQuotes = false;
        
        // 전체 내용을 한 줄씩 처리
        string[] allLines = csvContent.Split('\n');
        
        for (int i = 0; i < allLines.Length; i++)
        {
            if (logicalLine.Length > 0)
                logicalLine.Append('\n');
                
            logicalLine.Append(allLines[i]);
            
            // 큰따옴표 개수 기준으로 필드 닫힘 여부 확인
            int quoteCount = CountQuotes(logicalLine.ToString());
            inQuotes = quoteCount % 2 != 0;
            
            if (!inQuotes)
            {
                parsedLines.Add(ParseCsvLine(logicalLine.ToString()));
                logicalLine.Clear();
            }
        }
        
        if (logicalLine.Length > 0)
        {
            parsedLines.Add(ParseCsvLine(logicalLine.ToString()));
        }
        
        if (parsedLines.Count < 3)
            throw new Exception("CSV must contain at least comment, headers, and one data row.");
            
        // 첫 번째 행은 코멘트로 처리 (이미 CSV 파싱된 상태)
        string comment = string.Join(",", parsedLines[0]);
        var headers = parsedLines[1];
        var rows = parsedLines.GetRange(2, parsedLines.Count - 2);
        
        return (comment, headers, rows);
    }

    private int CountQuotes(string line)
    {
        int count = 0;
        foreach (var c in line)
        {
            if (c == '"') count++;
        }
        return count;
    }

    private string[] ParseCsvLine(string line)
    {
        List<string> result = new List<string>();
        StringBuilder field = new StringBuilder();
        bool inQuotes = false;

        for (int i = 0; i < line.Length; i++)
        {
            char c = line[i];

            if (c == '"')
            {
                if (inQuotes && i + 1 < line.Length && line[i + 1] == '"')
                {
                    // 이스케이프된 따옴표
                    field.Append('"');
                    i++;
                }
                else
                {
                    inQuotes = !inQuotes;
                }
            }
            else if (c == ',' && !inQuotes)
            {
                result.Add(field.ToString());
                field.Clear();
            }
            else
            {
                field.Append(c);
            }
        }

        result.Add(field.ToString()); // 마지막 필드

        return result.ToArray();
    }
}