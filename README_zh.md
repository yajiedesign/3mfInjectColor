# AutoForge 3MF Inject Color

从 AutoForge 生成的 `swap_instructions.txt` 文件中读取层换色信息，注入到 Bambu Studio 导出的 3MF 文件中，生成支持多色打印的 3MF 文件。

[简体中文](README_zh.md) | English

## 使用方法

```bash
dotnet run -- <3MF文件> <swap_instructions.txt> <materials.csv> [输出文件]
```

### 示例

使用示例文件运行：

```bash
dotnet run -- example/final_model.3mf example/swap_instructions.txt example/materials.csv
```

指定输出文件：

```bash
dotnet run -- example/final_model.3mf example/swap_instructions.txt example/materials.csv output.3mf
```

## 文件格式

### swap_instructions.txt

AutoForge 生成

换色指令文件格式：

```
At layer #2 (0.28mm) swap to BambuLab Basic - Pink
At layer #6 (0.44mm) swap to BambuLab Basic - Blue
```

### materials.csv

于AutoForge使用的材料设定文件相同

材料映射文件格式：

```csv
Brand, Name, Color, TD, Owned
BambuLab Basic, Pink, #f55a74, 8.1, false
BambuLab Basic, Blue, #000e5b, 3.8, false
```

## 构建和运行

### 构建项目

```bash
dotnet build
```

### 运行项目

```bash
dotnet run -- <参数>
```

### 发布单文件可执行程序

```bash
dotnet publish -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true
```

## 技术特性

- **顺序挤出机分配**：按颜色出现顺序依次分配挤出机 ID（从1开始）
- **配置安全更新**：同步更新 `filament_colour` 和 `filament_multi_colour` 数组，保持配置一致性
- **层高自动计算**：从 `project_settings.config` 读取层高配置，精确计算换色 Z 高度
- **起始层智能处理**：自动识别起始层颜色，不生成换色指令
- **中文错误提示**：所有错误信息均为中文，易于理解
- **最大支持**：支持最多 16 色打印

## 许可证

MIT
