# AutoForge 3MF Inject Color

[![GitHub License](https://img.shields.io/github/license/yourusername/3mfInjectColor)](LICENSE)
[![GitHub Release](https://img.shields.io/github/v/release/yourusername/3mfInjectColor)](https://github.com/yourusername/3mfInjectColor/releases)

Read layer color swap information from AutoForge generated `swap_instructions.txt` file and inject it into Bambu Studio exported 3MF files, generating multi-color printing ready 3MF files.

[简体中文](README_zh.md) | English
 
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
 
## License

MIT License

## Contributing

Contributions are welcome! Please feel free to submit a Pull Request.

## Acknowledgments

- [AutoForge](https://github.com/hvoss-techfak/AutoForge) - For generating color swap instructions

## Version

Current version: v1.0

