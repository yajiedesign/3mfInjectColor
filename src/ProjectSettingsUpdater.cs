using Newtonsoft.Json.Linq;

namespace ThreeMFInjectColor;

/// <summary>
/// 配置更新器：安全地更新project_settings.config，确保所有相关数组长度一致
/// </summary>
public class ProjectSettingsUpdater
{
    /// <summary>
    /// 更新挤出机颜色配置
    /// </summary>
    /// <param name="settings">project_settings配置对象</param>
    /// <param name="extruderColors">挤出机颜色映射 {extruderId: colorCode}</param>
    public void UpdateExtruderColors(JObject settings, Dictionary<int, string> extruderColors)
    {
        var colors = settings["filament_colour"] as JArray;
        var multiColors = settings["filament_multi_colour"] as JArray;

        if (colors == null)
        {
            throw new InjectionException("SETTINGS_002",
                "project_settings.config 中未找到 filament_colour 数组");
        }

        if (multiColors == null)
        {
            throw new InjectionException("SETTINGS_003",
                "project_settings.config 中未找到 filament_multi_colour 数组");
        }

        Console.WriteLine($"现有材料数量: {colors.Count}");

        foreach (var kvp in extruderColors)
        {
            int index = kvp.Key - 1; // 转换为0-based索引

            // 验证索引有效性
            if (index < 0 || index >= colors.Count)
            {
                throw new InjectionException("EXTRUDER_003",
                    $"挤出机 ID {kvp.Key} (索引 {index}) 超出范围。 " +
                    $"有效范围: 1-{colors.Count}");
            }

            string oldColor = colors[index]?.ToString() ?? "(empty)";
            colors[index] = kvp.Value;

            if (multiColors.Count > index)
            {
                multiColors[index] = kvp.Value;
                Console.WriteLine($"  挤出机 {kvp.Key}: {oldColor} -> {kvp.Value}");
            }
        }

        Console.WriteLine($"已更新 {extruderColors.Count} 个挤出机的颜色");
    }
}
