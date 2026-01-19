using Newtonsoft.Json.Linq;

namespace ThreeMFInjectColor;

/// <summary>
/// 挤出机管理器：解析映射表，并为每个换色指令分配正确的Extruder ID
/// </summary>
public class ExtruderManager
{
    private const int MaxExtruderCount = 16;

    /// <summary>
    /// 为换色指令分配挤出机ID
    /// </summary>
    /// <param name="instructions">换色指令列表（包含LayerNumber=1的起始层指令）</param>
    /// <param name="colorNameToHexMap">颜色名称到颜色代码的映射表</param>
    /// <param name="settings">project_settings配置对象</param>
    /// <param name="requiredExtruderCount">输出参数：计算所需的挤出机数量</param>
    /// <param name="needColorUpdate">输出参数：是否需要更新颜色（用于判断是否需要更新配置）</param>
    /// <returns>分配后的指令列表</returns>
    public List<SwapInstruction> AssignExtruderIds(
        List<SwapInstruction> instructions,
        Dictionary<string, string> colorNameToHexMap,
        JObject settings,
        out int requiredExtruderCount,
        out bool needColorUpdate)
    {
        // 获取现有挤出机颜色配置
        var existingExtruderColors = GetExistingExtruderColors(settings);
        int currentExtruderCount = existingExtruderColors.Count;

        // 1. 按层号排序指令
        var sortedInstructions = instructions.OrderBy(i => i.LayerNumber).ToList();

        // 2. 创建有序颜色表（去重）
        var orderedColors = new List<string>();
        foreach (var instruction in sortedInstructions)
        {
            if (!colorNameToHexMap.TryGetValue(instruction.ColorName, out string? hexCode))
            {
                throw new InjectionException("COLOR_001",
                    $"Color '{instruction.ColorName}' not found in materials.csv");
            }
            instruction.ColorCode = hexCode;

            // 检查颜色是否已存在
            if (!orderedColors.Contains(hexCode, StringComparer.OrdinalIgnoreCase))
            {
                orderedColors.Add(hexCode);
            }
        }

        // 3. 验证材料数量
        if (currentExtruderCount < orderedColors.Count)
        {
            throw new InjectionException("EXTRUDER_002",
                $"现有材料数量不足以支持多色打印。\n" +
                $"当前材料数量: {currentExtruderCount}\n" +
                $"需要颜色数量: {orderedColors.Count}\n" +
                $"缺少 {orderedColors.Count - currentExtruderCount} 个材料\n" +
                $"请使用 Bambu Studio 添加足够的材料，然后重新运行此程序。");
        }

        // 4. 按顺序分配挤出机ID（从1开始）
        var colorToExtruderMap = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        for (int i = 0; i < orderedColors.Count; i++)
        {
            colorToExtruderMap[orderedColors[i]] = i + 1; // 1-based ID
        }

        // 5. 为每个指令分配挤出机ID
        foreach (var instruction in sortedInstructions)
        {
            instruction.ExtruderId = colorToExtruderMap[instruction.ColorCode];
        }

        // 6. 输出分配结果
        Console.WriteLine($"挤出机分配结果:");
        foreach (var color in orderedColors)
        {
            int extruderId = colorToExtruderMap[color];
            Console.WriteLine($"  挤出机 {extruderId}: {color}");
        }

        // 计算使用的挤出机数量
        requiredExtruderCount = orderedColors.Count;

        // 检查是否需要更新颜色
        needColorUpdate = false;
        for (int i = 0; i < orderedColors.Count; i++)
        {
            string color = orderedColors[i];
            string existingColor = existingExtruderColors[i] ?? string.Empty;
            if (!string.Equals(existingColor, color, StringComparison.OrdinalIgnoreCase))
            {
                needColorUpdate = true;
                break;
            }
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
    /// <param name="instructions">换色指令列表</param>
    /// <returns>挤出机颜色映射 {extruderId: colorCode}</returns>
    public Dictionary<int, string> GetNewExtruderColors(List<SwapInstruction> instructions)
    {
        var newColors = new Dictionary<int, string>();

        // 从指令中提取唯一的颜色映射
        foreach (var instruction in instructions)
        {
            if (!newColors.ContainsKey(instruction.ExtruderId))
            {
                newColors[instruction.ExtruderId] = instruction.ColorCode;
            }
        }

        return newColors;
    }

    /// <summary>
    /// 验证现有挤出机容量是否足够
    /// </summary>
    /// <param name="instructions">换色指令列表（包含起始层指令）</param>
    /// <param name="colorNameToHexMap">颜色名称到颜色代码的映射表</param>
    /// <param name="settings">project_settings配置对象</param>
    /// <exception cref="InjectionException">当挤出机数量不足时抛出异常</exception>
    public void ValidateExtruderCapacity(
        List<SwapInstruction> instructions,
        Dictionary<string, string> colorNameToHexMap,
        JObject settings)
    {
        var existingExtruderColors = GetExistingExtruderColors(settings);
        int currentExtruderCount = existingExtruderColors.Count;

        // 计算需要的颜色数量
        var requiredColors = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        foreach (var instruction in instructions)
        {
            if (!colorNameToHexMap.TryGetValue(instruction.ColorName, out string? hexCode))
            {
                throw new InjectionException("COLOR_001",
                    $"Color '{instruction.ColorName}' not found in materials.csv");
            }
            requiredColors.Add(hexCode);
        }

        int requiredExtruderCount = requiredColors.Count;

        // 检查挤出机数量是否足够
        if (currentExtruderCount < requiredExtruderCount)
        {
            throw new InjectionException("EXTRUDER_002",
                $"现有材料数量不足以支持多色打印。\n" +
                $"当前材料数量: {currentExtruderCount}\n" +
                $"需要颜色数量: {requiredExtruderCount}\n" +
                $"缺少 {requiredExtruderCount - currentExtruderCount} 个材料\n" +
                $"请使用 Bambu Studio 添加足够的材料，然后重新运行此程序。");
        }
    }
}
