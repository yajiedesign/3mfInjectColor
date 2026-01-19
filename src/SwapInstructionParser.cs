using System.Globalization;
using System.Text.RegularExpressions;

namespace ThreeMFInjectColor;

/// <summary>
/// 解析swap_instructions.txt文件
/// </summary>
public class SwapInstructionParser
{
    private static readonly Regex SwapInstructionRegex = new(
        @"At layer #(?<layer>\d+)\s*\((?<z>[\d.]+)mm\)\s*swap to\s+(?<color>.+)",
        RegexOptions.Compiled | RegexOptions.IgnoreCase
    );

    private static readonly Regex StartWithRegex = new(
        @"Start with\s+(?<color>.+?),",
        RegexOptions.Compiled | RegexOptions.IgnoreCase
    );

    /// <summary>
    /// 是否包含起始层指令
    /// </summary>
    public bool HasStartInstruction { get; private set; }

    /// <summary>
    /// 解析swap_instructions.txt文件，返回换色指令列表
    /// </summary>
    /// <param name="filePath">swap_instructions.txt文件路径</param>
    /// <returns>换色指令列表</returns>
    public List<SwapInstruction> Parse(string filePath)
    {
        if (!File.Exists(filePath))
        {
            throw new InjectionException("INPUT_001",
                $"swap_instructions.txt not found at: {filePath}");
        }

        var instructions = new List<SwapInstruction>();
        var lines = File.ReadAllLines(filePath);

        foreach (var line in lines)
        {
            var trimmedLine = line.Trim();
            if (string.IsNullOrWhiteSpace(trimmedLine) || trimmedLine.StartsWith("#"))
            {
                continue;
            }

            // 解析 "Start with..." 行获取起始颜色
            var startMatch = StartWithRegex.Match(trimmedLine);
            if (startMatch.Success)
            {
                // 将起始颜色转换为 LayerNumber=1 的指令
                var instruction = new SwapInstruction
                {
                    LayerNumber = 1,
                    OriginalZ = 0, // 初始层Z高度
                    ColorName = startMatch.Groups["color"].Value.Trim()
                };
                instructions.Add(instruction);
                HasStartInstruction = true;
                Console.WriteLine($"检测到起始层指令: {instruction.ColorName}");
                continue;
            }

            // 解析 "At layer #X swap to Y" 换色指令
            var swapMatch = SwapInstructionRegex.Match(trimmedLine);
            if (swapMatch.Success)
            {
                var instruction = new SwapInstruction
                {
                    LayerNumber = int.Parse(swapMatch.Groups["layer"].Value, CultureInfo.InvariantCulture),
                    OriginalZ = double.Parse(swapMatch.Groups["z"].Value, CultureInfo.InvariantCulture),
                    ColorName = swapMatch.Groups["color"].Value.Trim()
                };

                instructions.Add(instruction);
            }
            // 忽略不符合格式的行（如说明行）
        }

        if (instructions.Count == 0)
        {
            throw new InjectionException("INPUT_002",
                "No valid swap instructions found in swap_instructions.txt");
        }

        // 按层号排序
        instructions.Sort((a, b) => a.LayerNumber.CompareTo(b.LayerNumber));

        return instructions;
    }
}
