# STranslate 桌面快捷翻译器 v1.0.0（STranslate-Lite）

这是 **STranslate 桌面快捷翻译器（STranslate-Lite）** 的 **v1.0.0** 正式版本（独立版本号；代码基线为上游 STranslate v2.0.12）。STranslate 桌面快捷翻译器是一个面向 Windows 的即用型翻译与 OCR 工具：输入文字、划选文本或框选屏幕区域即可完成翻译。本版专为「便携、轻量、极速」打造：绿色免安装、配置跟随程序目录，仅保留 DeepSeek 大模型翻译（OpenAI 兼容接口）与 Windows 内置 OCR 两个插件，开箱即用。

## 本版亮点

- **超轻**：发布包 **16.20 MB**，解压后 **23.39 MB**（上游完整版约 85 MB）；预装插件 21 → 2（移除 61 MB 微信 OCR 与 19 个非必需插件）。
- **极速 OCR**：OCR 改为 Windows 系统内置引擎（`Windows.Media.Ocr`，进程内离线运行、无第三方二进制）；截图翻译 OCR 开销从约 1155 ms 降到约 **174 ms**（约 6.6×），端到端热路径约 0.56–0.59 秒（旧基线约 1.67 秒）。
- **输入框一键清空**：有内容时底部工具栏显示垃圾桶图标「清空」按钮，一键清空并重置翻译状态。
- **纯便携**：配置/历史保存在程序目录 `PortableConfig`，压缩包内仅含空目录；不含任何 API Key；删文件夹即卸载。
- **干净独立**：移除 Velopack 启动钩子与自动更新、无注册表项，不受官方版本更新影响。
- **既有功能完整保留**：DeepSeek 流式翻译、截图翻译（`Alt+S`）、划词翻译（`Alt+D`）、OCR（`Alt+Shift+S`）、图片翻译（`Alt+Shift+X`）、主窗口（`Alt+G`）、多语言界面。

## 下载文件

- `STranslate-Lite-v1.0.0-win-x64.zip`（16.21 MB）
- SHA256：`13D0994A6E5454316C544F20B4E08DE88902F3B8F02A4047C05329D60316BEBA`

## 运行要求

- Windows 10 / 11 x64；.NET 10 Desktop Runtime (x64)。
- 已安装至少一个 Windows OCR 语言包（测试环境：简体中文 zh-Hans-CN，可识别中英混排；其他语言在 Windows 设置 → 语言选项中安装“光学字符识别”）。
- 解压后运行 `STranslate.exe`，在 设置 → 翻译服务 中填入自己的 DeepSeek API Key。

## 验证摘要

- 启动日志：`插件加载完成: 总计 2 个插件，成功 2 个，失败 0 个`，0 错误 0 警告。
- 截图翻译端到端（OCR → DeepSeek → 历史记录）实测成功；包内 `STranslate.dll` 与本地运行文件哈希一致。
- 发布包只含空 `PortableConfig` 目录，不含任何配置、历史记录或 API Key。

## 已知限制

- Windows OCR 语言覆盖受系统语言包限制；15px 极小字号偶有笔画误识。
- 启动总耗时（中位数 1292 ms vs 1234 ms）与内存（349 vs 353 MB）与完整版基本持平，详见仓库 `docs/optimization-report.md`。
- 上游传递依赖包有 NU1903 安全公告提示（Microsoft.Bcl.Cryptography 10.0.2、SQLitePCLRaw.lib.e_sqlite3 2.1.11），本次未升级依赖。

## 基于 STranslate 项目开发

本项目基于 [STranslate](https://github.com/STranslate/STranslate) **v2.0.12**（作者 zggsong，MIT License）修改开发，遵循 MIT 许可证（见压缩包内 `LICENSE` 与仓库 `LICENSE`）。上游版权归原作者所有。
