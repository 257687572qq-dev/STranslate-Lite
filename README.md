# STranslate 桌面快捷翻译器 v1.0.0

**STranslate-Lite · Windows 桌面翻译 + OCR 工具 · 解压即用 · 极简、极速、纯便携**  
当前版本：**v1.0.0**

STranslate 桌面快捷翻译器（项目/仓库名 **STranslate-Lite**）是一个面向 Windows 的即用型翻译与文字识别工具：输入文字、选中文本或框选屏幕区域，即可用大模型或 OCR 完成翻译。本分支聚焦三个目标：

- **便携**：绿色免安装，配置与历史保存在程序目录的 `PortableConfig`，删掉文件夹即卸载，不写系统目录、不写注册表。
- **轻量**：预装插件 21 → 2（只保留 OpenAI 兼容翻译与 Windows 内置 OCR），发布包 16.20 MB，解压后 23.39 MB（官方完整版约 85 MB）。
- **极速**：OCR 由外置的微信 OCR 子进程改为 Windows 系统内置 OCR（进程内），截图翻译热路径实测约 0.56–0.59 秒（旧基线约 1.67 秒）。

默认接入 **DeepSeek**（`deepseek-chat`，OpenAI 兼容接口，流式输出）做翻译，OCR 使用 **Windows 系统内置引擎**（离线、免 API Key、无第三方二进制）。

---

## 功能特性

- **大模型翻译**：OpenAI 兼容插件接入 DeepSeek，可自填任意兼容的 API Key；流式显示译文。
- **截图翻译（`Alt + S`）**：框选屏幕 → Windows OCR 识别 → DeepSeek 翻译，一步完成。
- **划词翻译（`Alt + D`）**：选中任意软件中的文本后按热键翻译。
- **文本识别 OCR（`Alt + Shift + S`）**、**图片翻译（`Alt + Shift + X`）**。
- **输入框一键清空**：输入框有内容时，底部工具栏末尾显示垃圾桶图标「清空」按钮，点击清空输入并重置译文与语言识别状态；输入框为空时按钮自动隐藏。
- **多语言界面与热键**：`Alt + G` 打开主窗口，`Alt + S` 截图翻译，`Alt + D` 划词翻译，`Alt + Shift + S` OCR，默认目标语言「自动」（英文→中文、中文→英文）。
- **干净无打扰**：移除 Velopack 启动钩子与自动更新，不接入官方更新流程，不会在后台拉取更新或覆盖本地版本。

## 下载与校验

前往 [Releases](https://github.com/257687572qq-dev/STranslate-Lite/releases/latest) 下载：

| 文件 | 大小 | SHA256 |
| --- | --- | --- |
| `STranslate-Lite-v1.0.0-win-x64.zip` | 16.21 MB | `13D0994A6E5454316C544F20B4E08DE88902F3B8F02A4047C05329D60316BEBA` |

压缩包内包含完整可运行程序、`LICENSE`、`README.txt`、`docs/`（优化规划、实测报告、补丁），以及**空的** `PortableConfig` 目录。**不包含任何用户配置、历史记录或 API Key**。

## 运行要求

- Windows 10 / 11 x64
- [.NET 10 Desktop Runtime (x64)](https://dotnet.microsoft.com/en-us/download/dotnet/10.0)
- 已安装至少一个 Windows OCR 语言包：打开 **设置 → 时间和语言 → 语言和区域 → 语言选项 → 可选功能** 添加“光学字符识别”。
  - 当前开发机可用：**简体中文（zh-Hans-CN）**，可识别中英混排文本；如需日语、韩语、繁体中文等，请安装对应语言包。

## 快速开始

1. 解压 `STranslate-Lite-v1.0.0-win-x64.zip` 到任意目录。
2. 运行 `STranslate.exe`（首次启动会最小化到托盘；按 `Alt + G` 打开主窗口）。
3. 托盘图标右键 → **设置 → 翻译服务 → DeepSeek**，填入你的 DeepSeek API Key（[platform.deepseek.com](https://platform.deepseek.com) 获取）。
4. 完成。按 `Alt + S` 框选屏幕文字即可截图翻译；`Alt + D` 划词翻译；输入框有文字时底部工具栏末尾的垃圾桶按钮可一键清空。

> 配置文件均保存在程序目录 `PortableConfig\` 下（`Settings\`、`Cache\history.db`、`Logs\` 等）。换机器时连同整个程序目录一起拷贝即可迁移；分享程序前请删除 `PortableConfig` 内的个人配置与 API Key。

## 版本说明

- 项目名称：**STranslate 桌面快捷翻译器**（仓库/简称：**STranslate-Lite**）；本项目使用独立版本号：**v1.0.0**（首个正式发布）。
- 代码基线/对比对象为上游 STranslate v2.0.12（见文末「基于 STranslate 项目开发」）。

## 相对上游的优化

| 项目 | 上游完整版 v2.0.12 | 本便携轻量版 |
| --- | --- | --- |
| 程序目录（不含配置） | 84.5 MB | **23.39 MB（−72.3%）** |
| 发布 zip | 51.3 MB | **16.20 MB（−68.4%）** |
| 预装插件 | 21 个 / 62.17 MB | **2 个 / 约 86 KB** |
| OCR 引擎 | 微信 OCR（外置 WeChatOCR.exe + 模型） | Windows 内置 OCR（进程内） |
| 插件加载（3 次中位数） | 133 ms | 97 ms |
| 截图翻译 OCR 开销（热） | ≈1155 ms | **≈174 ms（约 6.6×）** |
| 截图翻译端到端（热） | 1670 ms | 556–585 ms（约 3×） |
| 总启动（3 次中位数） | 1234 ms | 1292 ms（基本持平，耗时主要在 WPF 宿主初始化） |
| 内存 Working Set | 353 MB | 349 MB（−1.2%） |

本版主要改动：

1. **新增 `Windows OCR (Built-in)` 插件**：基于 `Windows.Media.Ocr`，进程内离线识别、零额外二进制；输出行级文本与像素坐标框（截图/图片翻译可用）；自动归一化中文词间空格与版本号小数点。
2. **Lite 发行版只带 2 个插件**：`STranslate.Plugin.Translate.OpenAI` 与 `STranslate.Plugin.Ocr.WindowsBuiltIn`；其余 19 个插件源码保留在 `src/Plugins/`，可按需编译装回。
3. **插件共享依赖按需加载**：`PluginAssemblyLoader` 在插件目录缺少共享程序集时回退默认上下文加载，复用宿主 Costura 内嵌的 `Microsoft.Windows.SDK.NET.dll` 与 `WinRT.Runtime.dll`，插件目录无需携带 25 MB 投影程序集。
4. **输入框一键清空**：`InputControl` 新增 `ClearCommand`，工具栏按钮绑定 `InputClearCommand`。
5. **独立便携化**：移除 `VelopackApp` 启动钩子与自动更新、无注册表项、配置全部位于 `PortableConfig`。

完整过程与数据见 [`docs/optimization-plan.md`](docs/optimization-plan.md) 与 [`docs/optimization-report.md`](docs/optimization-report.md)。

## 从源码构建

需要 .NET 10 SDK（x64），在仓库根目录运行：

```powershell
.\scripts\build-lite.ps1 -Dotnet <你的 dotnet.exe 路径> -Version 1.0.0
```

脚本会编译主程序与两个插件、按白名单组装 Lite 目录（不含用户配置）、生成 zip 并输出 SHA256。所有改动也以补丁形式保留在 `patches/`（`00-input-clear-button`、`01-lightweight-windows-ocr`、`02-remove-velopack-startup-hook`），可依次重放到上游 v2.0.12 源码。

## 已知限制

- Windows OCR 的语言取决于系统已安装的 OCR 语言包；当前测试环境仅简体中文，其他语言需自行安装语言包。如需微信 OCR 或其他官方插件，可从 `src/Plugins` 重新编译装回。
- 15px 极小字号下 Windows OCR 偶有笔画误识（正常屏幕字号表现稳定，翻译通常仍能理解）；如追求微信 OCR 的精简版识别效果可装回微信 OCR。
- 启动总耗时与内存相对完整版改善有限（主要耗时在 WPF 宿主初始化），本版的轻量化收益集中在体积、OCR 链路与冷盘 I/O。
- 上游锁定的传递依赖包存在 NuGet 安全公告（NU1903）；为保持行为稳定本次未升级依赖，建议后续单独评估。

## 基于 STranslate 项目开发

本项目基于 [STranslate](https://github.com/STranslate/STranslate) **v2.0.12**（作者 zggsong，MIT License）修改开发：在输入框一键清空、Windows 内置 OCR 插件、插件依赖按需加载与轻量化构建等方面做了修改与重构。上游版权归原作者所有，本项目遵循 MIT 许可证，详见 [`LICENSE`](LICENSE)。
