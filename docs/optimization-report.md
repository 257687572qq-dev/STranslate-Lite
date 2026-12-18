# STranslate 自定义版：优化重构交付报告

日期：2026-12-18　本项目版本：**v1.0.0**（独立版本号）　基线：上游 STranslate v2.0.12（MIT）+ 输入框一键清空补丁　平台：Windows x64（.NET 10.0.16）

## 1. 交付摘要

| 项目 | 优化前 | 优化后（Lite） | 变化 |
| --- | --- | --- | --- |
| 程序目录（不含配置） | 84.5 MB | 23.39 MB | −72.3% |
| 发布 zip | 51.3 MB | 16.21 MB | −68.4% |
| 预装插件 | 21 个 / 62.17 MB | 2 个 / 约 86 KB | 移除 19 个非必需插件与 61 MB 微信 OCR |
| OCR 引擎 | 微信 OCR（外置 WeChatOCR.exe + 模型） | Windows 内置 OCR（Windows.Media.Ocr，进程内） | 零外部二进制、离线 |
| 插件加载中位数（热启动） | 133 ms | 97 ms | −27% |
| 总启动中位数（Begin→End） | 1234 ms | 1292 ms | 持平（差值在抖动范围内） |
| 内存中位数（Working Set / Private） | 353.4 / 233.7 MB | 349.1 / 229.0 MB | −1.2% / −2.0% |
| 截图翻译：OCR 开销（热路径） | 约 1155 ms | 约 174 ms | 约 6.6× 加速 |
| 截图翻译端到端（热路径） | 1670 ms（翻译 515 ms） | 556–585 ms（翻译 382–428 ms） | 约 3× 加速 |

> 说明：启动总耗时的主要成本是 WPF 宿主与主窗口/DI 初始化（约 1.1 s），与插件数量关系不大；轻量化的主要收益在包体、OCR 链路、冷盘 I/O 与无用插件加载。内存收益有限，如实列出。

## 2. 改动清单（相对上游 v2.0.12）

### 2.1 保留的既有改动（patch 00）
- `Controls/InputControl.cs|.xaml`、`Views/MainWindow.xaml`：输入框有内容时显示「清空」按钮，绑定 `InputClearCommand`。
- `SolutionAssemblyInfo.cs`：保持 1.0.0 —— 即本项目独立发布版本号 **v1.0.0**（上游对比基线仍为 v2.0.12）。

### 2.2 本次轻量化/极速化改动（patch 01）
- **新增插件 `src/Plugins/STranslate.Plugin.Ocr.WindowsBuiltIn/`**（`Main.cs`、`plugin.json`、`.csproj`、`icon.png`）：
  - `IOcrPlugin` 实现：`Windows.Media.Ocr.OcrEngine` 进程内识别；支持 `SupportBoxPoints()==true`（行级文本框像素坐标，供截图/图片翻译使用）。
  - 解码 PNG/JPEG/BMP 字节流为 `SoftwareBitmap`；超过 `MaxImageDimension` 自动等比缩小并还原坐标。
  - 语言：简中 `zh-Hans-CN`、繁中 `zh-Hant-TW`、英文 `en-US`，缺失时回退到用户语言配置 / 已安装识别器；当前机器实测可用 `zh-Hans-CN`。
  - 文本归一化：去掉 Windows OCR 在 CJK 字符/标点间插入的空格；把数字间的 `· • ・ ‧ ．` 归一化为 `.`（如 `2 · 0 · 12` → `2.0.12`）。
  - 识别保持原始分辨率（实测 2× 放大反而导致英文被拆词，故放弃）。
- `Core/PluginAssemblyLoader.cs`：插件目录缺少共享依赖时回退 `Assembly.Load` 到默认上下文，按需复用宿主 Costura 已内嵌的 `Microsoft.Windows.SDK.NET.dll`（25 MB 投影）与 `WinRT.Runtime.dll`；插件目录无需携带 25 MB 投影程序集，且不拖慢启动（首次调用 OCR 时才加载）。
- `src/STranslate.slnx`、`Core/Constant.cs`：注册新插件工程与 PluginID（`d3f6a8c2e4b14f7a9c5d8e2b6a1f0c3e`）。
- `App.xaml.cs`（patch 02）：移除 `VelopackApp.Build()...Run()` 启动钩子，独立版启动不再在 `%LOCALAPPDATA%\velopack` 写日志、不接入官方更新流程；更新服务仍保留代码但 `AutoCheckUpdate=false` 不会自动运行。
- 发行版（Lite）裁剪：`Plugins/` 仅保留 `STranslate.Plugin.Translate.OpenAI` 与 `STranslate.Plugin.Ocr.WindowsBuiltIn`；其余插件保留在源码仓库中，需要时可装回。

### 2.3 配置迁移（本地）
- `PortableConfig/Settings/ServiceSettings.json`：OCR 服务由「微信 OCR」切换为「Windows OCR」并设为图片翻译 OCR；DeepSeek 翻译服务保持不变。
- `AutoCheckUpdate=false`，独立便携模式（配置全部位于 `D:\Apps\STranslate\PortableConfig`，不再使用 `%APPDATA%\STranslate`）。

## 3. 截图翻译端到端验证

测试方式：临时开启应用自身的外部调用端口，对测试图 POST `/translate_ocr`（与截图翻译共用 `ScreenshotTranslateHandlerAsync` 链路：OCR → DeepSeek 翻译 → 历史记录落库），测量请求到历史记录写入耗时并核对 OCR 文本与译文；测试后关闭端口。

| 项目 | 微信 OCR（优化前） | Windows OCR（优化后） |
| --- | --- | --- |
| 26px 混合文本识别 | 识别成功（中文词间带空格，行被合并） | 识别成功，归一化后中英文清晰（`截图翻译测试：系统内置 OCR 极速识别`，`2.0.12`） |
| 15px 小字号 | — | 基本可读，偶有笔画错误（`识另刂/氵则`、`Verslon`），翻译仍成功 |
| 端到端耗时 | 1670 ms（TransDuration 515 ms） | 冷首次 885–1128 ms；热路径 556–585 ms（TransDuration 382–428 ms） |
| OCR+调度开销（端到端−翻译耗时） | ≈1155 ms | 冷首次 ≈476–544 ms；热路径 ≈157–174 ms |

说明：翻译耗时随 DeepSeek 网络波动；OCR 开销差值稳定。测试图含中英混排 3 行与数字版本号；全部返回 `IsSuccess=True` 并写入历史记录。

## 4. 启动/内存基准（各 3 次，热启动，同机同日）

| 运行 | 优化前插件加载 / 总启动 (ms) | 优化后插件加载 / 总启动 (ms) | 优化前 WS / Private (MB) | 优化后 WS / Private (MB) |
| --- | --- | --- | --- | --- |
| 1 | 186 / 1234 | 97 / 1177（热） | 353.4 / 232.5 | 348.5 / 229.0 |
| 2 | 133 / 1360 | 95 / 1292（热） | 355.3 / 234.2 | 349.1 / 229.0 |
| 3 | 124 / 1199 | 394 / 1597（首次冷启动） | 352.9 / 233.7 | 358.0 / 237.2（冷） |
| 中位数 | 133 / 1234 | 97 / 1292 | 353.4 / 233.7 | 349.1 / 229.0 |

（优化后第 4 次最终重启：插件加载 141 ms，总启动 1385 ms，日志 0 错误 0 警告，2/2 插件成功。）

## 5. 验收结果

- [x] 运行目录 84.5 → 23.39 MB（≤26 MB 目标达成）；zip 51.3 → 16.21 MB（≤26 MB 达成）。
- [x] 预装插件 21 → 2，启动日志确认「总计 2 个插件，成功 2 个，失败 0 个」。
- [x] DeepSeek 翻译保持正常（流式，OpenAI 兼容插件未改协议）。
- [x] 截图翻译链路（Windows OCR → DeepSeek）端到端成功，历史记录落库；输入框一键清空功能保留。
- [x] 本地独立便携化，不含 Velopack 依赖与注册表项；自动更新关闭；`PortableConfig` 独立保存配置、历史与 API Key。
- [x] 发布包不含配置/历史/API Key（仅有空 `PortableConfig` 目录、LICENSE、README、docs、patches）。

## 6. 已知取舍与风险

1. **Windows OCR 语言覆盖受限于系统语言包**：当前仅 `zh-Hans-CN`，擅长简中+英文混排；日/韩/繁中需在 Windows 安装对应 OCR 语言包（繁中会先尝试 `zh-Hant-TW`，缺失则回退系统语言）。
2. **小字号/特殊字体精度**：15px 下偶有错误；26px 及以上表现良好。对精度极敏感场景可装回微信 OCR（源码保留在 `src/Plugins/STranslate.Plugin.Ocr.WeChatBuiltIn`）。
3. **启动总耗时**：优化后中位数 1292 ms 对 1234 ms，差异在噪声范围内，未达“明显更快”；主要耗时在宿主 WPF/依赖注入/主窗口加载。若需进一步压缩启动，需要更大的架构级懒加载（列为 Phase 2，不在本次范围）。
4. **内存**：Working Set 仅下降约 1–2%，无显著收益（如实记录）。
5. **依赖告警**：上游锁定的传递包 `Microsoft.Bcl.Cryptography 10.0.2`、`SQLitePCLRaw.lib.e_sqlite3 2.1.11` 在构建时有 NU1903 漏洞提示；本次未升级依赖以避免行为回归，建议后续单独评估升级。
6. **许可**：保留上游 MIT LICENSE 与版权声明；Lite 包不再分发微信 OCR 的第三方二进制。

## 7. 复现

```powershell
# 源码已包含全部改动：D:\桌面\STranslate-Custom
# patches/00-input-clear-button.patch、01-lightweight-windows-ocr.patch、02-remove-velopack-startup-hook.patch
# 可依次重放到上游 v2.0.12
powershell -File D:\桌面\STranslate-Custom\scripts\build-lite.ps1 -Dotnet D:\Apps\dotnet-sdk\dotnet.exe -Version 1.0.0
```

产物：`D:\桌面\STranslate-Custom\dist\STranslate-1.0.0-Portable-Lite-win-x64.zip`（SHA256 见交付说明）；本地独立安装：`D:\Apps\STranslate`（便携配置在 `PortableConfig`）。
