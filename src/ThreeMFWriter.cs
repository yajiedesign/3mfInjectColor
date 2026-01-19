using System.Globalization;
using System.IO.Compression;
using System.Text;
using System.Xml.Linq;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using ThreeMFInjectColor.Models;

namespace ThreeMFInjectColor.Writers;

/// <summary>
/// 3MF文件写入器：输出新的3MF文件
/// </summary>
public class ThreeMFWriter
{
    /// <summary>
    /// 写入3MF文件
    /// </summary>
    /// <param name="sourcePath">源3MF文件路径</param>
    /// <param name="destPath">目标3MF文件路径</param>
    /// <param name="settings">更新后的project_settings</param>
    /// <param name="customGcodeXml">custom_gcode_per_layer.xml文档</param>
    public void Write(string sourcePath, string destPath, JObject settings, XDocument customGcodeXml)
    {
        Console.WriteLine($"写入3MF文件: {destPath}");

        // 确保目标目录存在
        var destDir = Path.GetDirectoryName(destPath);
        if (!string.IsNullOrEmpty(destDir) && !Directory.Exists(destDir))
        {
            Directory.CreateDirectory(destDir);
        }

        // 打开源文件
        using var sourceStream = File.OpenRead(sourcePath);
        using var sourceArchive = new ZipArchive(sourceStream, ZipArchiveMode.Read);

        // 创建目标文件
        using var destStream = File.Create(destPath);
        using var destArchive = new ZipArchive(destStream, ZipArchiveMode.Create);

        // 复制所有文件，并更新特定文件
        foreach (var entry in sourceArchive.Entries)
        {
            var newEntry = destArchive.CreateEntry(entry.FullName);

            using var entryStream = entry.Open();
            using var newEntryStream = newEntry.Open();

            if (entry.FullName == "Metadata/project_settings.config")
            {
                // 写入更新后的 project_settings
                var json = settings.ToString(Formatting.None);
                using var writer = new StreamWriter(newEntryStream);
                writer.Write(json);
                Console.WriteLine($"  更新: {entry.FullName}");
            }
            else if (entry.FullName == "Metadata/custom_gcode_per_layer.xml")
            {
                // 写入新的 custom_gcode_per_layer.xml
                customGcodeXml.Save(newEntryStream);
                Console.WriteLine($"  更新: {entry.FullName}");
            }
            else if (entry.FullName == ".rels")
            {
                // .rels 需要添加 custom_gcode_per_layer.xml 的关系
                var content = new StreamReader(entry.Open()).ReadToEnd();
                content = AddRelationship(content);
                using var writer = new StreamWriter(newEntryStream);
                writer.Write(content);
                Console.WriteLine($"  更新: {entry.FullName}");
            }
            else if (entry.FullName.StartsWith("Metadata/") && entry.FullName.EndsWith(".rels"))
            {
                // Metadata/*.rels 需要添加 custom_gcode_per_layer.xml 的关系
                var content = new StreamReader(entry.Open()).ReadToEnd();
                content = AddRelationship(content);
                using var writer = new StreamWriter(newEntryStream);
                writer.Write(content);
                Console.WriteLine($"  更新: {entry.FullName}");
            }
            else
            {
                // 直接复制其他文件
                entryStream.CopyTo(newEntryStream);
            }
        }

        // 检查是否需要添加 custom_gcode_per_layer.xml（如果源文件中没有）
        if (!sourceArchive.Entries.Any(e => e.FullName == "Metadata/custom_gcode_per_layer.xml"))
        {
            var customGcodeEntry = destArchive.CreateEntry("Metadata/custom_gcode_per_layer.xml");
            using var customGcodeStream = customGcodeEntry.Open();
            customGcodeXml.Save(customGcodeStream);
            Console.WriteLine($"  添加: Metadata/custom_gcode_per_layer.xml");
        }

        Console.WriteLine($"3MF文件写入完成");
    }

    /// <summary>
    /// 添加 custom_gcode_per_layer.xml 的关系
    /// </summary>
    private string AddRelationship(string content)
    {
        // 检查是否已经包含 custom_gcode_per_layer.xml 的关系
        const string relationship = "http://schemas.microsoft.com/3dmanufacturing/2013/01/relationships/custom_gcode_per_layer";

        if (content.Contains(relationship))
        {
            return content;
        }

        // 找到最后一个 </Relationship> 标签的位置
        var lastRelationshipIndex = content.LastIndexOf("</Relationship>");
        if (lastRelationshipIndex < 0)
        {
            return content;
        }

        // 在最后一个 </Relationship> 后面添加新的关系
        var newRelationship = $@"
      <Relationship Target=""/Metadata/custom_gcode_per_layer.xml"" Type=""{relationship}"" />";

        var insertPosition = lastRelationshipIndex + "</Relationship>".Length;
        content = content.Insert(insertPosition, newRelationship);

        return content;
    }
}
