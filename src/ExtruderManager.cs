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
    /// <param name="instructions">换色指令列表</param>
    /// <param name="colorNameToHexMap">颜色名称到颜色代码的映射表</param>
    /// <param name="settings">project_settings配置对象</param>
    /// <param name="backgroundColorName">起始颜色名称</param>
    /// <param name="requiredExtruderCount">输出参数：计算所需的挤出机数量</param>
    /// <param name="needColorUpdate">输出参数：是否需要更新颜色（用于判断是否需要更新配置）</param>
    /// <param name="assignedBackgroundColor">输出参数：分配的起始颜色代码</param>
    /// <returns>分配后的指令列表</returns>
    public List<SwapInstruction> AssignExtruderIds(
        List<SwapInstruction> instructions,
        Dictionary<string, string> colorNameToHexMap,
        JObject settings,
        string backgroundColorName,
        out int requiredExtruderCount,
        out bool needColorUpdate,
        out string assignedBackgroundColor)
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

        // 删除挤出机1的映射（确保其他颜色不使用挤出机1，因为它将分配给起始颜色）
        if (existingExtruderColors.Count > 0 && !string.IsNullOrEmpty(existingExtruderColors[0]))
        {
            string extruder1Color = existingExtruderColors[0];
            colorToExtruderMap.Remove(extruder1Color);
        }

        // 2. 创建可用挤出机池子（挤出机2开始，因为挤出机1固定给起始颜色）
        var availableExtruders = new Queue<int>();
        for (int i = 2; i <= existingExtruderColors.Count; i++)
        {
            availableExtruders.Enqueue(i);
        }

        // 3. 为新颜色分配挤出机的映射（包括起始颜色）
        var newColorAssignments = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);

        // 4. 处理起始颜色 - 固定分配到挤出机1
        if (!colorNameToHexMap.TryGetValue(backgroundColorName, out string? backgroundHex))
        {
            throw new InjectionException("COLOR_001",
                $"Background color '{backgroundColorName}' not found in materials.csv");
        }
        assignedBackgroundColor = backgroundHex;
        newColorAssignments[backgroundHex] = 1; // 起始颜色固定分配到挤出机1

        // 如果起始颜色在现有配置中，需要调整
        if (colorToExtruderMap.TryGetValue(backgroundHex, out int existingBgId))
        {
            // 如果起始颜色不在挤出机1，需要交换
            if (existingBgId != 1)
            {
                // 起始颜色在挤出机 {existingBgId}
                // 将起始颜色移到挤出机1
                colorToExtruderMap[backgroundHex] = 1;

                // 如果挤出机1有其他颜色，将它移到起始颜色原来的位置
                if (existingExtruderColors.Count > 0 && !string.IsNullOrEmpty(existingExtruderColors[0]))
                {
                    string extruder1Color = existingExtruderColors[0];
                    if (!string.Equals(extruder1Color, backgroundHex, StringComparison.OrdinalIgnoreCase))
                    {
                        colorToExtruderMap[extruder1Color] = existingBgId;
                    }
                }
            }
        }

        // 5. 为换色指令分配挤出机
        foreach (var instruction in instructions)
        {
            // 查找颜色代码
            if (!colorNameToHexMap.TryGetValue(instruction.ColorName, out string? hexCode))
            {
                throw new InjectionException("COLOR_001",
                    $"Color '{instruction.ColorName}' not found in materials.csv");
            }
            instruction.ColorCode = hexCode;

            // 分配 ID
            if (newColorAssignments.TryGetValue(hexCode, out int assignedId))
            {
                // 使用已分配的挤出机（包括起始颜色）
                instruction.ExtruderId = assignedId;
            }
            else if (colorToExtruderMap.TryGetValue(hexCode, out int existingId))
            {
                // 复用相同颜色的现有挤出机
                // 但如果是挤出机1且不是起始颜色，不能复用（挤出机1保留给起始颜色）
                if (existingId == 1 && !string.Equals(hexCode, backgroundHex, StringComparison.OrdinalIgnoreCase))
                {
                    // 不复用挤出机1，进入下面的逻辑分配新挤出机
                    if (availableExtruders.Count == 0)
                    {
                        throw new InjectionException("EXTRUDER_001",
                            $"No available extruders left. Cannot assign extruder for color {hexCode}");
                    }
                    int nextExtruderId = availableExtruders.Dequeue();
                    instruction.ExtruderId = nextExtruderId;
                    newColorAssignments[hexCode] = nextExtruderId;
                }
                else
                {
                    instruction.ExtruderId = existingId;
                    newColorAssignments[hexCode] = existingId;

                    // 如果这个挤出机在可用池中，需要移除（避免重复分配）
                    if (existingId > 1)
                    {
                        var tempQueue = new Queue<int>();
                        while (availableExtruders.Count > 0)
                        {
                            int id = availableExtruders.Dequeue();
                            if (id != existingId)
                            {
                                tempQueue.Enqueue(id);
                            }
                        }
                        availableExtruders = tempQueue;
                    }
                }
            }
            else
            {
                // 分配一个可用的挤出机
                if (availableExtruders.Count == 0)
                {
                    throw new InjectionException("EXTRUDER_001",
                        $"No available extruders left. Cannot assign extruder for color {hexCode}");
                }

                int nextExtruderId = availableExtruders.Dequeue();
                instruction.ExtruderId = nextExtruderId;
                newColorAssignments[hexCode] = nextExtruderId;
            }
        }

        Console.WriteLine($"挤出机分配结果:");
        Console.WriteLine($"  挤出机 1: {assignedBackgroundColor} (起始颜色)");
        foreach (var instruction in instructions.GroupBy(i => i.ExtruderId))
        {
            var firstInst = instruction.First();
            var colorHex = firstInst.ColorCode;
            bool isNewColor = newColorAssignments.ContainsKey(colorHex);
            Console.WriteLine($"  挤出机 {firstInst.ExtruderId}: {colorHex} {(isNewColor ? "(更新颜色)" : "(复用现有)")}");
        }

        // 计算使用的挤出机数量
        var usedExtruders = new HashSet<int> { 1 }; // 起始颜色使用挤出机1
        foreach (var instruction in instructions)
        {
            usedExtruders.Add(instruction.ExtruderId);
        }
        requiredExtruderCount = usedExtruders.Count;

        // 检查是否需要更新颜色
        needColorUpdate = false;
        foreach (var kvp in newColorAssignments)
        {
            string color = kvp.Key;
            int extruderId = kvp.Value;

            // 检查现有配置中这个挤出机是否已经是这个颜色
            int arrayIndex = extruderId - 1;
            if (arrayIndex < 0 || arrayIndex >= existingExtruderColors.Count)
            {
                needColorUpdate = true;
                break;
            }

            string existingColor = existingExtruderColors[arrayIndex] ?? string.Empty;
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
    /// <param name="backgroundColor">起始颜色代码</param>
    /// <returns>挤出机颜色映射 {extruderId: colorCode}</returns>
    public Dictionary<int, string> GetNewExtruderColors(List<SwapInstruction> instructions, string backgroundColor)
    {
        var newColors = new Dictionary<int, string>();

        // 添加起始颜色到挤出机1
        newColors[1] = backgroundColor;

        // 添加换色指令中的颜色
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
    /// <param name="instructions">换色指令列表</param>
    /// <param name="colorNameToHexMap">颜色名称到颜色代码的映射表</param>
    /// <param name="settings">project_settings配置对象</param>
    /// <param name="backgroundColorName">起始颜色名称</param>
    /// <exception cref="InjectionException">当挤出机数量不足时抛出异常</exception>
    public void ValidateExtruderCapacity(
        List<SwapInstruction> instructions,
        Dictionary<string, string> colorNameToHexMap,
        JObject settings,
        string backgroundColorName)
    {
        var existingExtruderColors = GetExistingExtruderColors(settings);
        int currentExtruderCount = existingExtruderColors.Count;

        // 计算需要的颜色数量（包括起始颜色）
        var requiredColors = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        // 添加起始颜色
        if (!string.IsNullOrEmpty(backgroundColorName))
        {
            if (!colorNameToHexMap.TryGetValue(backgroundColorName, out string? backgroundHex))
            {
                throw new InjectionException("COLOR_001",
                    $"Background color '{backgroundColorName}' not found in materials.csv");
            }
            requiredColors.Add(backgroundHex);
            Console.WriteLine($"验证起始颜色: {backgroundColorName} -> {backgroundHex}");
        }

        // 添加换色指令中的颜色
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
