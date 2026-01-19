using System.Globalization;

namespace ThreeMFInjectColor.Utilities;

/// <summary>
/// 层高计算器
/// </summary>
public static class LayerHeightCalculator
{
    /// <summary>
    /// 计算指定层号的Z高度
    /// </summary>
    /// <param name="layerNumber">层号（1-based）</param>
    /// <param name="layerHeight">标准层高（毫米）</param>
    /// <param name="initialLayerHeight">初始层高（毫米）</param>
    /// <returns>Z高度（毫米）</returns>
    public static double CalculateZHeight(int layerNumber, double layerHeight, double initialLayerHeight)
    {
        if (layerNumber == 1)
        {
            // 第一层使用初始层高
            return initialLayerHeight;
        }
        else
        {
            // 后续层使用标准层高
            return initialLayerHeight + (layerNumber - 1) * layerHeight;
        }
    }
}
