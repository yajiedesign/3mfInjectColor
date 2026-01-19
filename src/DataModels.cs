using Newtonsoft.Json.Linq;

namespace ThreeMFInjectColor.Models;

/// <summary>
/// 换色指令
/// </summary>
public class SwapInstruction
{
    /// <summary>
    /// 层号
    /// </summary>
    public int LayerNumber { get; set; }

    /// <summary>
    /// 颜色名称（例如 "BambuLab Basic - Pink"）
    /// </summary>
    public string ColorName { get; set; } = string.Empty;

    /// <summary>
    /// 颜色代码（Hex格式，例如 "#F55A74"）
    /// </summary>
    public string ColorCode { get; set; } = string.Empty;

    /// <summary>
    /// 挤出机ID（1-based）
    /// </summary>
    public int ExtruderId { get; set; }

    /// <summary>
    /// 计算出的Z高度（用于注入XML）
    /// </summary>
    public double CalculatedZ { get; set; }

    /// <summary>
    /// swap_instructions.txt中的原始Z高度（用于验证）
    /// </summary>
    public double OriginalZ { get; set; }
}

/// <summary>
/// 3MF元数据
/// </summary>
public class ThreeMFMetadata
{
    /// <summary>
    /// project_settings.config的JSON对象
    /// </summary>
    public JObject ProjectSettings { get; set; } = null!;

    /// <summary>
    /// 初始层高（毫米）
    /// </summary>
    public double InitialLayerHeight { get; set; }

    /// <summary>
    /// 标准层高（毫米）
    /// </summary>
    public double LayerHeight { get; set; }
}

/// <summary>
/// 自定义异常类，用于注入过程中的错误处理
/// </summary>
public class InjectionException : Exception
{
    /// <summary>
    /// 错误代码
    /// </summary>
    public string ErrorCode { get; }

    public InjectionException(string errorCode, string message) : base(message)
    {
        ErrorCode = errorCode;
    }

    public InjectionException(string errorCode, string message, Exception innerException)
        : base(message, innerException)
    {
        ErrorCode = errorCode;
    }
}
