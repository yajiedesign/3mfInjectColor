# Bambu Studio Filament数组验证问题调查报告（最终版）

## 问题描述

当使用 `ProjectSettingsUpdater` 添加挤出头时，所有以 `filament_` 开头的属性都被扩展以匹配新的挤出头数量。然而，当 Bambu Studio 打开修改后的文件时报 "vector too long" 错误，说明并非所有 `filament_` 开头的属性都应该被扩展。

## 根本原因分析

### 核心问题

**主要问题：`flush_volumes_matrix` 没有在添加挤出头时正确更新。**

**次要问题：** 有 variant 支持的 filament 属性（长度为 `filament_count × 2`）被错误扩展。

### 证据

**原始 3MF 文件（4个filament）：**
- `filament_colour`: 4 个元素
- `flush_volumes_matrix`: 16 个元素（4×4×1）
- 第二组属性（有variant支持）: 8 个元素（4×2）

**生成的 3MF 文件（5个filament，使用当前代码）：**
- `filament_colour`: 5 个元素 ✓
- `flush_volumes_matrix`: **16 个元素** ✗（应该是 25）
- 第二组属性（有variant支持）: **8 个元素** ✗（应该是 10）

## Bambu Studio 源码分析

### flush_volumes_matrix 计算公式

从 `src/BambuStudio.cpp` 第 3608 行：

```cpp
std::vector<double> &flush_vol_matrix = m_print_config.option<ConfigOptionFloats>("flush_volumes_matrix", true)->values;
flush_vol_matrix.resize(project_filament_count * project_filament_count * new_extruder_count, 0.f);
```

**公式：**
```
flush_volumes_matrix 大小 = filament_count × filament_count × extruder_count
```

对于 N 个 filament 的单喷嘴打印机（extruder_count = 1）：
```
size = N × N × 1 = N²
```

示例：
- 1 filament: 1×1×1 = 1
- 3 filament: 3×3×1 = 9
- 4 filament: 4×4×1 = 16
- 5 filament: 5×5×1 = 25

### 有variant支持的属性

从 `src/libslic3r/Preset.cpp`，发现了 `filament_options_with_variant` 集合：

```cpp
std::set<std::string> filament_options_with_variant = {
    "filament_flow_ratio",
    "filament_max_volumetric_speed",
    "filament_ramming_volumetric_speed",
    "filament_pre_cooling_temperature",
    "filament_ramming_travel_time",
    // ... 更多属性
};
```

这些属性支持 extruder variant，其长度为：
```
长度 = filament_count × variant_count
```

在示例文件中，variant_count = 2（Direct Drive Standard, Direct Drive High Flow）

示例：
- 1 filament: 1×2 = 2
- 3 filament: 3×2 = 6
- 4 filament: 4×2 = 8
- 5 filament: 5×2 = 10

## 属性分类（基于5个示例文件分析）

### 第一组：应该扩展的属性（28个）

**特征：** 长度 = filament_count

这些属性应该随 filament 数量扩展。

1. filament_adhesiveness_category
2. filament_change_length
3. filament_change_length_nc
4. filament_colour
5. filament_colour_type
6. filament_cost
7. filament_density
8. filament_diameter
9. filament_end_gcode
10. filament_ids
11. filament_is_support
12. filament_map
13. filament_map_2
14. filament_minimal_purge_on_wipe_tower
15. filament_multi_colour
16. filament_nozzle_map（注意：长度固定为4或5，可能需要特殊处理）
17. filament_prime_volume
18. filament_prime_volume_nc
19. filament_printable
20. filament_scarf_gap
21. filament_scarf_height
22. filament_scarf_length
23. filament_scarf_seam_type
24. filament_settings_id
25. filament_shrink
26. filament_soluble
27. filament_start_gcode
28. filament_type
29. filament_vendor
30. filament_volume_map（注意：长度固定为4或5，可能需要特殊处理）

**标量值（不应该扩展）：**
- filament_map_mode
- filament_notes

### 第二组：有variant支持的属性（28个）

**特征：** 长度 = filament_count × variant_count（示例中 variant_count = 2）

这些属性不应该简单扩展到 filament_count，而应该扩展到 filament_count × variant_count。

1. filament_adaptive_volumetric_speed
2. filament_cooling_before_tower
3. filament_deretraction_speed
4. filament_extruder_variant
5. filament_flow_ratio
6. filament_flush_temp
7. filament_flush_volumetric_speed
8. filament_long_retractions_when_cut
9. filament_max_volumetric_speed
10. filament_pre_cooling_temperature
11. filament_pre_cooling_temperature_nc
12. filament_ramming_travel_time
13. filament_ramming_travel_time_nc
14. filament_ramming_volumetric_speed
15. filament_ramming_volumetric_speed_nc
16. filament_retract_before_wipe
17. filament_retract_length_nc
18. filament_retract_restart_extra
19. filament_retract_when_changing_layer
20. filament_retraction_distances_when_cut
21. filament_retraction_length
22. filament_retraction_minimum_travel
23. filament_retraction_speed
24. filament_self_index
25. filament_wipe
26. filament_wipe_distance
27. filament_z_hop
28. filament_z_hop_types

### 不应该扩展的属性（打印机配置）

这些属性与打印机硬件配置相关，不应该随 filament 数量改变：

1. **flush_volumes_matrix**（关键！）
   - 大小：filament_count × filament_count × extruder_count
   - 必须特殊处理

2. **flush_volumes_vector**
   - 有特殊的大小要求

3. **flush_multiplier**
   - 大小 = extruder_count（通常是1）
   - 每个 nozzle 的倍数

4. **nozzle_diameter**
   - 定义物理喷嘴数量
   - 单喷嘴打印机通常为 1

5. **nozzle_flush_dataset**
   - 每个 nozzle 的配置
   - 大小 = extruder_count 或 printer_variant_count

6. **extruder_type**
   - 打印机特定配置

7. **printer_extruder_id**
   - 将逻辑挤出头映射到打印机硬件

8. **printer_extruder_variant**
   - 每个 nozzle 的变体信息
   - 大小 = extruder_count 或 printer_variant_count（示例中为2）

## 推荐的解决方案

### 方案：智能检测 + 特殊属性处理

```csharp
public void ExtendFilamentArrays(JObject settings, int targetCount, Dictionary<int, string> newExtruderColors)
{
    Console.WriteLine($"扩展挤出机配置到 {targetCount} 个...");
    
    // 获取当前 filament count 和 variant count
    int currentFilamentCount = (settings["filament_colour"] as JArray)?.Count ?? 0;
    
    // 检测 variant count（从第二组属性推断）
    int variantCount = DetectVariantCount(settings, currentFilamentCount);
    
    // 第一组：扩展长度 = filament_count 的属性
    foreach (var property in settings.Properties().ToList())
    {
        if (property.Name.StartsWith("filament_") && property.Value is JArray array)
        {
            // 只扩展长度等于当前 filament count 的数组
            if (array.Count == currentFilamentCount && array.Count > 0 && !(array[0] is JArray))
            {
                ExtendArray(array, targetCount);
            }
        }
    }
    
    // 第二组：扩展长度 = filament_count * variant_count 的属性
    ExtendVariantProperties(settings, targetCount, variantCount, currentFilamentCount);
    
    // 单独修正颜色
    UpdateColorArrays(settings, newExtruderColors);
    
    // 特殊处理 flush_volumes_matrix
    UpdateFlushVolumesMatrix(settings, targetCount, currentFilamentCount, 1); // 假设单喷嘴
    
    Console.WriteLine("配置扩展完成");
}

private int DetectVariantCount(JObject settings, int filamentCount)
{
    // 从 filament_flow_ratio 推断 variant count
    var flowRatio = settings["filament_flow_ratio"] as JArray;
    if (flowRatio != null && flowRatio.Count > 0 && filamentCount > 0)
    {
        return flowRatio.Count / filamentCount;
    }
    return 1; // 默认为1
}

private void ExtendVariantProperties(JObject settings, int targetFilamentCount, int variantCount, int oldFilamentCount)
{
    // 第二组属性列表
    var variantProperties = new HashSet<string>
    {
        "filament_adaptive_volumetric_speed",
        "filament_cooling_before_tower",
        "filament_deretraction_speed",
        "filament_extruder_variant",
        "filament_flow_ratio",
        "filament_flush_temp",
        "filament_flush_volumetric_speed",
        "filament_long_retractions_when_cut",
        "filament_max_volumetric_speed",
        "filament_pre_cooling_temperature",
        "filament_pre_cooling_temperature_nc",
        "filament_ramming_travel_time",
        "filament_ramming_travel_time_nc",
        "filament_ramming_volumetric_speed",
        "filament_ramming_volumetric_speed_nc",
        "filament_retract_before_wipe",
        "filament_retract_length_nc",
        "filament_retract_restart_extra",
        "filament_retract_when_changing_layer",
        "filament_retraction_distances_when_cut",
        "filament_retraction_length",
        "filament_retraction_minimum_travel",
        "filament_retraction_speed",
        "filament_self_index",
        "filament_wipe",
        "filament_wipe_distance",
        "filament_z_hop",
        "filament_z_hop_types"
    };
    
    int targetLength = targetFilamentCount * variantCount;
    
    foreach (var property in settings.Properties().ToList())
    {
        if (variantProperties.Contains(property.Name) && property.Value is JArray array)
        {
            ExtendArray(array, targetLength);
        }
    }
}

private void UpdateFlushVolumesMatrix(JObject settings, int filamentCount, int oldFilamentCount, int extruderCount)
{
    var matrix = settings["flush_volumes_matrix"] as JArray;
    if (matrix == null)
        return;
    
    int newSize = filamentCount * filamentCount * extruderCount;
    
    Console.WriteLine($"更新 flush_volumes_matrix: {matrix.Count} -> {newSize}");
    
    // 扩展矩阵到新大小
    while (matrix.Count < newSize)
    {
        matrix.Add(0);
