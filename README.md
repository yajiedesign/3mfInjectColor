# 3MF Inject Color

[![GitHub License](https://img.shields.io/github/license/yourusername/3mfInjectColor)](LICENSE)
[![GitHub Release](https://img.shields.io/github/v/release/yourusername/3mfInjectColor)](https://github.com/yourusername/3mfInjectColor/releases)

Read layer color swap information from AutoForge-generated `swap_instructions.txt` file and inject it into Bambu Studio exported 3MF files, generating multi-color printing ready 3MF files.

[简体中文](README_zh.md) | English

## Features

- Parse `swap_instructions.txt` color swap instruction file
- Parse `materials.csv` material mapping file
- Read `project_settings.config` and layer height configuration from 3MF files
- Sequential extruder ID assignment (starting from 1)
- Update `project_settings.config` configuration file
- Generate `custom_gcode_per_layer.xml`
- Output multi-color printing ready 3MF files

## Usage

```bash
dotnet run -- <3MF file> <swap_instructions.txt> <materials.csv> [output file]
```

### Examples

Run with example files:

```bash
dotnet run -- example/final_model.3mf example/swap_instructions.txt example/materials.csv
```

Specify output file:

```bash
dotnet run -- example/final_model.3mf example/swap_instructions.txt example/materials.csv output.3mf
```

## File Formats

### swap_instructions.txt

AutoForge generated color swap instruction file format:

```
At layer #2 (0.28mm) swap to BambuLab Basic - Pink
At layer #6 (0.44mm) swap to BambuLab Basic - Blue
```

### materials.csv

Material mapping file format (same as AutoForge material settings):

```csv
Brand, Name, Color, TD, Owned
BambuLab Basic, Pink, #f55a74, 8.1, false
BambuLab Basic, Blue, #000e5b, 3.8, false
```

## Build and Run

### Build Project

```bash
dotnet build
```

### Run Project

```bash
dotnet run -- <parameters>
```

### Publish Single File Executable

```bash
dotnet publish -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true
```

## Technical Features

- **Sequential Extruder Assignment**: Assign extruder IDs sequentially based on color appearance order (starting from 1)
- **Safe Configuration Update**: Synchronously update `filament_colour` and `filament_multi_colour` arrays to maintain configuration consistency
- **Automatic Layer Height Calculation**: Read layer height configuration from `project_settings.config` for precise color swap Z-height calculation
- **Smart Start Layer Handling**: Automatically detect start layer color without generating swap instruction
- **Chinese Error Messages**: All error messages are in Chinese for easy understanding
- **Maximum Support**: Supports up to 16-color printing

## Requirements

- .NET 9.0
- Windows x64
- Bambu Studio (for source 3MF files)

## Project Structure

```
3mfInjectColor/
├── src/
│   ├── Program.cs                      # Main entry point
│   ├── SwapInstructionParser.cs        # Parse swap instructions
│   ├── MaterialMapper.cs               # Parse material mapping
│   ├── ExtruderManager.cs              # Extruder management and assignment
│   ├── ProjectSettingsUpdater.cs       # Update project settings
│   ├── CustomGcodeGenerator.cs         # Generate custom G-code XML
│   ├── ThreeMFReader.cs                # Read 3MF files
│   ├── ThreeMFWriter.cs                # Write 3MF files
│   ├── LayerHeightCalculator.cs        # Calculate layer heights
│   └── DataModels.cs                   # Data models
├── arc/
│   └── 软件设计文档.md                 # Software design documentation (Chinese)
├── example/                            # Example files
├── README.md                           # This file
└── README_zh.md                        # Chinese documentation
```

## Workflow

```
swap_instructions.txt ──► SwapInstructionParser ──► SwapInstructions[]
                                                              │
materials.csv ─────────────► MaterialMapper ──────────────────┼
                                                              │
3MF file ────────────────► ThreeMFReader ────────────────────┼
                                                              ▼
                                                      ExtruderManager
                                                              │
                              ┌───────────────────────────────┴───────────────────────────────┐
                              ▼                                                                   ▼
                    ProjectSettingsUpdater                                        CustomGcodeGenerator
                              │                                                                   │
                              ▼                                                                   ▼
                    Updated project_settings                                   custom_gcode_per_layer.xml
                              │                                                                   │
                              └───────────────────────────────┬───────────────────────────────┘
                                                              ▼
                                                         ThreeMFWriter
                                                              │
                                                              ▼
                                                        Output 3MF file
```

## License

MIT License - see [LICENSE](LICENSE) for details.

## Contributing

Contributions are welcome! Please feel free to submit a Pull Request.

## Acknowledgments

- [AutoForge](https://github.com/Autodesk/AutoForge) - For generating color swap instructions
- [Bambu Studio](https://bambulab.com/en/download) - For 3D printing and 3MF file generation
- [3MF Consortium](https://3mf.io/) - For 3D Manufacturing File Format specification

## Version

Current version: v1.0

See [CHANGELOG.md](CHANGELOG.md) for version history and changes.
