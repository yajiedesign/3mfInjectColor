using System.Globalization;
using System.IO.Compression;
using Newtonsoft.Json.Linq;
using ThreeMFInjectColor.Models;

namespace ThreeMFInjectColor.Readers;

/// <summary>
/// 读取3MF文件，提取project_settings.config和层高配置
/// </summary>
public class ThreeMFReader
{
    /// <summary>
    /// 读取3MF文件，返回元数据
    /// </summary>
    /// <param name="threeMfPath">3MF文件路径</param>
    /// <returns>3MF元数据</returns>
    public ThreeMFMetadata Read(string threeMfPath)
    {
        if (!File.Exists(threeMfPath))
        {
            throw new InjectionException("INPUT_005",
                $"3MF file not found at: {threeMfPath}");
        }

        using var fileStream = File.OpenRead(threeMfPath);
        using var zipArchive = new ZipArchive(fileStream, ZipArchiveMode.Read);

        // 读取 project_settings.config
        var projectSettingsEntry = zipArchive.GetEntry("Metadata/project_settings.config");
        if (projectSettingsEntry == null)
        {
            throw new InjectionException("INPUT_006",
                "project_settings.config not found in 3MF file");
        }

        using var projectSettingsStream = projectSettingsEntry.Open();
        using var projectSettingsReader = new StreamReader(projectSettingsStream);
        var projectSettingsJson = projectSettingsReader.ReadToEnd();
        var projectSettings = JObject.Parse(projectSettingsJson);

        // 读取层高配置
        double initialLayerHeight = 0.24; // 默认值
        double layerHeight = 0.04;       // 默认值

        // 从 project_settings 读取初始层高
        var initialLayerHeightToken = projectSettings["initial_layer_print_height"];
        if (initialLayerHeightToken != null)
        {
            var heightStr = initialLayerHeightToken.ToString();
            if (!string.IsNullOrEmpty(heightStr))
            {
                initialLayerHeight = double.Parse(heightStr, CultureInfo.InvariantCulture);
            }
        }
        else
        {
            Console.WriteLine($"警告: project_settings.config 中缺少 initial_layer_print_height，使用默认值 {initialLayerHeight}mm");
        }

        // 从 project_settings 读取标准层高
        var layerHeightToken = projectSettings["layer_height"];
        if (layerHeightToken != null)
        {
            var heightStr = layerHeightToken.ToString();
            if (!string.IsNullOrEmpty(heightStr))
            {
                layerHeight = double.Parse(heightStr, CultureInfo.InvariantCulture);
            }
        }
        else
        {
            Console.WriteLine($"警告: project_settings.config 中缺少 layer_height，使用默认值 {layerHeight}mm");
        }

        return new ThreeMFMetadata
        {
            ProjectSettings = projectSettings,
            InitialLayerHeight = initialLayerHeight,
            LayerHeight = layerHeight
        };
    }
}
