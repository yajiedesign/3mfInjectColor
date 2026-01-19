using Newtonsoft.Json.Linq;
using ThreeMFInjectColor.Models;

namespace ThreeMFInjectColor.Updaters;

/// <summary>
/// 配置更新器：安全地更新project_settings.config，确保所有相关数组长度一致
/// </summary>
public class ProjectSettingsUpdater
{
    /// <summary>
    /// 扩展filament数组到目标长度
    /// </summary>
    /// <param name="settings">project_settings配置对象</param>
    /// <param name="targetCount">目标挤出机数量</param>
    /// <param name="newExtruderColors">新挤出机颜色映射 {extruderId: colorCode}</param>
    public void ExtendFilamentArrays(JObject settings, int targetCount, Dictionary<int, string> newExtruderColors)
    {
        Console.WriteLine($"扩展挤出机配置到 {targetCount} 个...");

        // 遍历所有以 filament_ 开头的属性
        foreach (var property in settings.Properties().ToList())
        {
            if (property.Name.StartsWith("filament_") && property.Value is JArray array)
            {
                // 仅处理一维数组（简单判断：元素不是数组）
                if (array.Count > 0 && !(array[0] is JArray))
                {
                    ExtendArray(array, targetCount);
                }
            }
        }

        // 单独修正颜色
        UpdateColorArrays(settings, newExtruderColors);

        Console.WriteLine($"配置扩展完成");
    }

    /// <summary>
    /// 扩展数组到目标长度，复制第一个元素的值
    /// </summary>
    private void ExtendArray(JArray array, int targetCount)
    {
        if (array.Count >= targetCount)
        {
            return;
        }

        var templateValue = array[0]; // 复制第一个挤出机的设置

        while (array.Count < targetCount)
        {
            array.Add(templateValue.DeepClone());
        }
    }

    /// <summary>
    /// 更新颜色数组
    /// </summary>
    private void UpdateColorArrays(JObject settings, Dictionary<int, string> newExtruderColors)
    {
        var colors = settings["filament_colour"] as JArray;
        var multiColors = settings["filament_multi_colour"] as JArray;

        if (colors == null || multiColors == null)
        {
            throw new InjectionException("SETTINGS_002",
                "filament_colour or filament_multi_colour array not found in project_settings.config");
        }

        foreach (var kvp in newExtruderColors)
        {
            int index = kvp.Key - 1; // 转换为0-based索引
            if (index < colors.Count && index < multiColors.Count)
            {
                colors[index] = kvp.Value;
                multiColors[index] = kvp.Value;
            }
        }
    }
}
