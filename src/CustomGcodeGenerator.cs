using System.Globalization;
using System.Xml.Linq;

namespace ThreeMFInjectColor;

/// <summary>
/// 自定义G代码生成器：生成custom_gcode_per_layer.xml
/// </summary>
public class CustomGcodeGenerator
{
    private const int PlateId = 1;

    /// <summary>
    /// 生成custom_gcode_per_layer.xml
    /// </summary>
    /// <param name="instructions">换色指令列表</param>
    /// <returns>XML文档</returns>
    public XDocument GenerateXml(List<SwapInstruction> instructions)
    {
        Console.WriteLine($"生成 custom_gcode_per_layer.xml...");

        var root = new XElement("custom_gcodes_per_layer");
        var plate = new XElement("plate");

        // 添加 plate_info
        var plateInfo = new XElement("plate_info");
        plateInfo.SetAttributeValue("id", PlateId.ToString());
        plate.Add(plateInfo);

        // 添加每一层的指令（跳过起始层，LayerNumber=1）
        int layerInstructionCount = 0;
        foreach (var instruction in instructions)
        {
            // 跳过起始层（LayerNumber=1），不生成换色指令
            if (instruction.LayerNumber == 1)
            {
                Console.WriteLine($"  跳过起始层（Layer 1），不生成换色指令");
                continue;
            }

            var layer = new XElement("layer");
            layer.SetAttributeValue("top_z", instruction.CalculatedZ.ToString("F6", CultureInfo.InvariantCulture));
            layer.SetAttributeValue("type", "2"); // type=2 表示换色
            layer.SetAttributeValue("extruder", instruction.ExtruderId.ToString());
            layer.SetAttributeValue("color", instruction.ColorCode);
            layer.SetAttributeValue("extra", "");
            layer.SetAttributeValue("gcode", "tool_change");

            plate.Add(layer);
            layerInstructionCount++;
        }

        root.Add(plate);

        Console.WriteLine($"XML生成完成，共 {layerInstructionCount} 条换色指令");

        return new XDocument(
            new XDeclaration("1.0", "UTF-8", "yes"),
            root
        );
    }
}
