using System.Globalization;
using System.Text.RegularExpressions;
using ThreeMFInjectColor.Models;

namespace ThreeMFInjectColor.Parsers;

/// <summary>
/// 解析swap_instructions.txt文件
/// </summary>
public class SwapInstructionParser
{
    private static readonly Regex SwapInstructionRegex = new(
        @"At layer #(?<layer>\d+)\s*\((?<z>[\d.]+)mm\)\s*swap to\s+(?<color>.+)",
        RegexOptions.Compiled | RegexOptions.IgnoreCase
    );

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

            var match = SwapInstructionRegex.Match(trimmedLine);
            if (match.Success)
            {
                var instruction = new SwapInstruction
                {
                    LayerNumber = int.Parse(match.Groups["layer"].Value, CultureInfo.InvariantCulture),
                    OriginalZ = double.Parse(match.Groups["z"].Value, CultureInfo.InvariantCulture),
                    ColorName = match.Groups["color"].Value.Trim()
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
