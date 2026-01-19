using System.Globalization;

namespace ThreeMFInjectColor;

/// <summary>
/// 主程序入口
/// </summary>
class Program
{
    static int Main(string[] args)
    {
        Console.WriteLine("3MF Inject Color v1.0");
        Console.WriteLine("=".PadRight(50, '='));

        try
        {
            // 检查参数
            if (args.Length < 3)
            {
                Console.WriteLine("用法:");
                Console.WriteLine("  ThreeMFInjectColor <3MF文件> <swap_instructions.txt> <materials.csv> [输出文件]");
                Console.WriteLine();
                Console.WriteLine("示例:");
                Console.WriteLine("  ThreeMFInjectColor example/final_model.3mf example/swap_instructions.txt example/materials.csv");
                Console.WriteLine("  ThreeMFInjectColor example/final_model.3mf example/swap_instructions.txt example/materials.csv output.3mf");
                return 1;
            }

            var threeMfPath = args[0];
            var swapInstructionsPath = args[1];
            var materialsPath = args[2];
            var outputPath = args.Length >= 4 ? args[3] : Path.ChangeExtension(threeMfPath, ".injected.3mf");

            Console.WriteLine($"输入3MF文件: {threeMfPath}");
            Console.WriteLine($"换色指令文件: {swapInstructionsPath}");
            Console.WriteLine($"材料映射文件: {materialsPath}");
            Console.WriteLine($"输出文件: {outputPath}");
            Console.WriteLine();

            // 1. 解析 swap_instructions.txt
            var swapInstructionParser = new SwapInstructionParser();
            var instructions = swapInstructionParser.Parse(swapInstructionsPath);
            Console.WriteLine($"读取到 {instructions.Count} 条换色指令");
            Console.WriteLine();

            // 2. 解析 materials.csv
            var materialMapper = new MaterialMapper();
            var colorNameToHexMap = materialMapper.ParseMaterials(materialsPath);
            Console.WriteLine($"读取到 {colorNameToHexMap.Count} 种材料");
            Console.WriteLine();

            // 3. 读取3MF文件
            var threeMFReader = new ThreeMFReader();
            var metadata = threeMFReader.Read(threeMfPath);
            Console.WriteLine($"初始层高: {metadata.InitialLayerHeight}mm");
            Console.WriteLine($"标准层高: {metadata.LayerHeight}mm");
            Console.WriteLine();

            // 4. 分配挤出机ID
            var extruderManager = new ExtruderManager();

            // 获取起始颜色
            string backgroundColorName = swapInstructionParser.BackgroundColor;
            if (string.IsNullOrEmpty(backgroundColorName))
            {
                throw new InjectionException("INPUT_003",
                    "No background color (Start with...) found in swap_instructions.txt");
            }

            extruderManager.ValidateExtruderCapacity(
                instructions, colorNameToHexMap, metadata.ProjectSettings, backgroundColorName);

            var assignedInstructions = extruderManager.AssignExtruderIds(
                instructions, colorNameToHexMap, metadata.ProjectSettings, backgroundColorName,
                out int requiredExtruderCount, out bool needColorUpdate, out string assignedBackgroundColor);
            Console.WriteLine();

            // 5. 计算Z高度
            Console.WriteLine("计算Z高度...");
            var zHeightMismatches = 0;
            foreach (var instruction in assignedInstructions)
            {
                instruction.CalculatedZ = LayerHeightCalculator.CalculateZHeight(
                    instruction.LayerNumber, metadata.LayerHeight, metadata.InitialLayerHeight);

                // 检查计算值与原始值的差异
                var diff = Math.Abs(instruction.CalculatedZ - instruction.OriginalZ);
                if (diff > 0.1) // 差异超过0.1mm时发出警告
                {
                    Console.WriteLine($"  警告: 层#{instruction.LayerNumber} - 计算值 {instruction.CalculatedZ:F6}mm 与文件值 {instruction.OriginalZ:F6}mm 不符 (差异: {diff:F3}mm)");
                    zHeightMismatches++;
                }
            }
            if (zHeightMismatches > 0)
            {
                Console.WriteLine($"  共 {zHeightMismatches} 处Z高度差异，将使用计算值");
            }
            else
            {
                Console.WriteLine($"  所有Z高度验证通过");
            }
            Console.WriteLine();

            // 6. 更新配置文件
            var settingsUpdater = new ProjectSettingsUpdater();
            var newExtruderColors = extruderManager.GetNewExtruderColors(assignedInstructions, assignedBackgroundColor);
            if (newExtruderColors.Count > 0)
            {
                settingsUpdater.UpdateExtruderColors(metadata.ProjectSettings, newExtruderColors);
            }
            else
            {
                Console.WriteLine("所有颜色都已匹配现有材料，无需更新配置");
            }
            Console.WriteLine();

            // 7. 生成XML
            var xmlGenerator = new CustomGcodeGenerator();
            var customGcodeXml = xmlGenerator.GenerateXml(assignedInstructions);
            Console.WriteLine();

            // 8. 写入3MF文件
            var threeMFWriter = new ThreeMFWriter();
            threeMFWriter.Write(threeMfPath, outputPath, metadata.ProjectSettings, customGcodeXml);
            Console.WriteLine();

            Console.WriteLine("=".PadRight(50, '='));
            Console.WriteLine("成功！3MF文件已生成，支持多色打印。");
            Console.WriteLine($"输出文件: {outputPath}");
            return 0;
        }
        catch (InjectionException ex)
        {
            Console.WriteLine();
            Console.WriteLine($"错误 [{ex.ErrorCode}]: {ex.Message}");
            return 1;
        }
        catch (Exception ex)
        {
            Console.WriteLine();
            Console.WriteLine($"未预期的错误: {ex.Message}");
            Console.WriteLine($"堆栈跟踪: {ex.StackTrace}");
            return 1;
        }
    }
}
