STranslate 2.0.12 轻量便携版（Portable Lite · 输入框一键清空 + Windows 内置 OCR）
=====================================================================
基于 STranslate v2.0.12 源码修改（MIT License, Copyright (c) 2022 zggsong），非官方版本。
上游项目：https://github.com/STranslate/STranslate

本版特点（便携 · 轻量 · 极速）
1. 极简预装：只带 2 个插件 —— OpenAI 兼容翻译（用于 DeepSeek）与 Windows OCR (Built-in)（新开发）。
2. 体积轻量：解压后约 23 MB（完整版官方 2.0.12 约 85 MB；原微信 OCR 插件 61 MB 已移除）。
3. OCR 使用 Windows 系统内置引擎（Windows.Media.Ocr），进程内运行、离线、无需 API Key、无附加二进制。
4. 输入框有内容时，底部工具栏末尾出现垃圾桶图标「清空」按钮，一键清空输入并重置翻译状态。
5. 便携模式：配置写入程序目录 PortableConfig。本压缩包不含任何配置、历史记录或 API Key。
6. 已关闭自动更新，不受官方版本更新影响。

运行要求
- Windows 10/11 x64；.NET 10 Desktop Runtime (x64)。
- 系统需已安装至少一个 OCR 语言包（Windows 设置 → 时间和语言 → 语言和区域 → 语言选项 →
  可选功能中添加“光学字符识别”）。当前开发机可用：简体中文（zh-Hans-CN），可同时识别中英混排；
  如需日/韩等语言请安装对应语言包。
- 解压后运行 STranslate.exe。首次使用请在 设置 → 翻译服务 中配置自己的 DeepSeek API Key
  （本包不包含任何 Key）。

差异与取舍说明
- 新 Windows OCR 与微信 OCR 的识别结果可能略有差异；实测 26px 中英文本识别准确，
  截图翻译（OCR + DeepSeek）热路径约 0.56s，冷首次约 0.89–1.13s（旧微信 OCR 基线约 1.67s）。
- 15px 小字号下 Windows OCR 偶有笔画错误；正常屏幕字号表现良好。
- 若需要微信 OCR 或其他官方插件：源码完整保留在项目仓库 src/Plugins 下，可按需重新编译/装回。
- 源码改动与构建过程：见 docs/optimization-plan.md、docs/optimization-report.md、docs/patches/。
- 许可证：MIT（见 LICENSE）。
