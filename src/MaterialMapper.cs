using System.Globalization;
using ThreeMFInjectColor.Models;

namespace ThreeMFInjectColor.Mappers;

/// <summary>
/// 读取materials.csv，构建"品牌 - 颜色名"到"颜色代码"的映射表
/// </summary>
public class MaterialMapper
{
    /// <summary>
    /// 解析materials.csv文件，返回颜色名称到颜色代码的映射表
    /// </summary>
    /// <param name="filePath">materials.csv文件路径</param>
    /// <returns>映射表: Key格式为"{Brand} - {Name}"，Value为Hex颜色代码</returns>
    public Dictionary<string, string> ParseMaterials(string filePath)
    {
        if (!File.Exists(filePath))
        {
            throw new InjectionException("INPUT_003",
                $"materials.csv not found at: {filePath}");
        }

        var colorMap = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

        var lines = File.ReadAllLines(filePath);

        // 跳过标题行
        if (lines.Length < 2)
        {
            throw new InjectionException("INPUT_004",
                "materials.csv is empty or contains only headers");
        }

        // 从第二行开始解析数据
        for (int i = 1; i < lines.Length; i++)
        {
            var line = lines[i].Trim();
            if (string.IsNullOrWhiteSpace(line) || line.StartsWith("#"))
            {
                continue;
            }

            var parts = line.Split(',');
            if (parts.Length < 3)
            {
                continue; // 跳过不完整的行
            }

            var brand = parts[0].Trim();
            var name = parts[1].Trim();
            var color = parts[2].Trim();

            if (!string.IsNullOrEmpty(brand) && !string.IsNullOrEmpty(name) && !string.IsNullOrEmpty(color))
            {
                // Key格式: "{Brand} - {Name}" (例如 "BambuLab Basic - Pink")
                var key = $"{brand} - {name}";
                colorMap[key] = color;
            }
        }

        if (colorMap.Count == 0)
        {
            throw new InjectionException("INPUT_004",
                "No valid materials found in materials.csv");
        }

        return colorMap;
    }
}
