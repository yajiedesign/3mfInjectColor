using Newtonsoft.Json.Linq;
using ThreeMFInjectColor.Models;

namespace ThreeMFInjectColor.Managers;

/// <summary>
/// 挤出机管理器：解析映射表，并为每个换色指令分配正确的Extruder ID
/// </summary>
public class ExtruderManager
{
    private const int MaxExtruderCount = 16;

    /// <summary>
    /// 为换色指令分配挤出机ID
    /// </summary>
    /// <param name="instructions">换色指令列表</param>
    /// <param name="colorNameToHexMap">颜色名称到颜色代码的映射表</param>
    /// <param name="settings">project_settings配置对象</param>
    /// <returns>分配后的指令列表</returns>
    public List<SwapInstruction> AssignExtruderIds(
        List<SwapInstruction> instructions,
        Dictionary<string, string> colorNameToHexMap,
        JObject settings)
    {
        // 获取现有挤出机颜色配置
        var existingExtruderColors = GetExistingExtruderColors(settings);

        // 1. 建立现有挤出机反向索引: {#HEX: ID}
        var colorToExtruderMap = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        for (int i = 0; i < existingExtruderColors.Count; i++)
        {
            if (!string.IsNullOrEmpty(existingExtruderColors[i]))
            {
                colorToExtruderMap[existingExtruderColors[i]] = i + 1; // 1-based ID
            }
        }

        int nextNewExtruderId = existingExtruderColors.Count + 1;
        var newAssignedColors = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);

        foreach (var instruction in instructions)
        {
            // 2. 查找颜色代码
            if (!colorNameToHexMap.TryGetValue(instruction.ColorName, out string? hexCode))
            {
                throw new InjectionException("COLOR_001",
                    $"Color '{instruction.ColorName}' not found in materials.csv");
            }
            instruction.ColorCode = hexCode;

            // 3. 分配 ID
            if (colorToExtruderMap.TryGetValue(hexCode, out int existingId))
            {
                // 复用现有挤出机
                instruction.ExtruderId = existingId;
            }
            else if (newAssignedColors.TryGetValue(hexCode, out int assignedId))
            {
                // 使用已分配的新挤出机
                instruction.ExtruderId = assignedId;
            }
            else
            {
                // 分配新的挤出机
                if (nextNewExtruderId > MaxExtruderCount)
                {
                    throw new InjectionException("EXTRUDER_001",
                        $"Max extruder limit ({MaxExtruderCount}) exceeded. " +
                        $"Cannot assign extruder {nextNewExtruderId} for color {hexCode}");
                }

                instruction.ExtruderId = nextNewExtruderId;
                newAssignedColors[hexCode] = nextNewExtruderId;
                nextNewExtruderId++;
            }
        }

        Console.WriteLine($"挤出机分配结果:");
        foreach (var kvp in colorToExtruderMap)
        {
            Console.WriteLine($"  挤出机 {kvp.Value}: {kvp.Key} (现有)");
        }
        foreach (var kvp in newAssignedColors)
        {
            Console.WriteLine($"  挤出机 {kvp.Value}: {kvp.Key} (新增)");
        }

        return instructions;
    }

    /// <summary>
    /// 从project_settings中获取现有挤出机颜色列表
    /// </summary>
    private List<string> GetExistingExtruderColors(JObject settings)
    {
        var colorsArray = settings["filament_colour"] as JArray;
        if (colorsArray == null)
        {
            throw new InjectionException("SETTINGS_001",
                "filament_colour array not found in project_settings.config");
        }

        var colors = new List<string>();
        foreach (var color in colorsArray)
        {
            colors.Add(color?.ToString() ?? string.Empty);
        }

        return colors;
    }

    /// <summary>
    /// 获取需要添加的新挤出机颜色映射
    /// </summary>
    public Dictionary<int, string> GetNewExtruderColors(List<SwapInstruction> instructions)
    {
        var newColors = new Dictionary<int, string>();

        foreach (var instruction in instructions)
        {
            if (!newColors.ContainsKey(instruction.ExtruderId))
            {
                newColors[instruction.ExtruderId] = instruction.ColorCode;
            }
        }

        return newColors;
    }
}
