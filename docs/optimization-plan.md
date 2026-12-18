# STranslate 自定义版：优化重构规划（轻量化 · 极速化）

日期：2026-12-18　本项目版本：v1.0.0（STranslate 桌面快捷翻译器 / STranslate-Lite）　基线版本：上游 STranslate v2.0.12（MIT）+ 既有补丁（输入框一键清空）

## 1. 背景与现状基线（实测）

| 项目 | 基线值 |
| --- | --- |
| 本地独立运行目录 | 84.7 MB（`D:\Apps\STranslate`，含配置 0.21 MB） |
| 发布 zip | 51.3 MB（`STranslate-2.0.12-ClearButton-win-x64-portable.zip`） |
| 预装插件 | 21 个，Plugins 目录 62.17 MB |
| 其中微信 OCR 插件 | 61.26 MB（WeChatOCR.exe 34.9 MB + 模型/运行库约 26 MB） |
| 主程序 | STranslate.dll 17.85 MB（Costura 合并依赖）、e_sqlite3 1.7 MB、host 1.77 MB |
| 启动耗时（日志 Begin→End） | 约 3.0–6.0 s，其中插件加载约 0.6–4.1 s（冷启动/磁盘抖动） |
| 内存 | Working Set ≈ 366 MB，Private ≈ 254 MB |
| OCR 链路 | 微信 OCR：每次识别启动外置 WeChatOCR.exe 并加载模型，插件体积大、依赖外部二进制 |
| 更新 | 已关闭自动更新，独立便携模式（配置在 `PortableConfig`） |

## 2. 目标与非目标

**Phase 1 目标（本次交付，必须可量化验收）**
1. 运行目录体积从 84.7 MB 降到 ≤ 26 MB；发布 zip 从 51.3 MB 降到 ≤ 26 MB。
2. 预装插件从 21 个降到 2 个：OpenAI 兼容翻译插件（DeepSeek）+ 新增 Windows 内置 OCR 插件。
3. 用零第三方二进制的 `Windows.Media.Ocr` 插件替代 61 MB 的微信 OCR 插件，同时保留输出像素坐标框（截图/图片翻译可用）。
4. 启动插件加载耗时与总启动耗时均下降（同一机器、同口径日志计时对比）。
5. 既有功能不回退：DeepSeek 翻译、划词翻译、截图翻译（OCR→DeepSeek）、输入框一键清空、菜单/热键/历史记录/配置全部保留。
6. 所有改动可用 patches 重现，保留 MIT LICENSE 与版权声明，二进制包不含任何用户配置或 API Key。

**非目标（留到后续阶段，不在本次范围）**
- 不重写 WPF UI 架构、不替换翻译后端、不引入安装器/自动更新。
- 不修改上游业务逻辑（除注册新插件所需的最小改动）。
- 不把未使用的 19 个插件从上游源码中删除（保留在源码仓库，可按需装回）。

## 3. 方案

### 3.1 轻量化
- **新建 `STranslate.Plugin.Ocr.WindowsBuiltIn` 插件**：调用 Windows 10/11 系统自带 OCR（`Windows.Media.Ocr.OcrEngine`），进程内运行，无额外二进制/模型，包体只有几十 KB。
  - 输入：PNG/JPEG/BMP 字节流（与宿主截图链路一致），自动处理超过 `OcrEngine.MaxImageDimension` 的图片缩放与坐标还原。
  - 输出：`OcrContents`（每行文本 + 4 点包围盒像素坐标），支持 `SupportBoxPoints() == true`。
  - 语言：优先按请求语言（简中 `zh-Hans-CN`、繁中 `zh-Hant-TW`、英文 `en-US`）创建识别器；系统缺少对应语言包时回退到用户语言配置 / 已安装识别器。当前机器已安装 `zh-Hans-CN`（可识别中英混合）。
- **Lite 发行版**只保留 2 个预装插件（`STranslate.Plugin.Translate.OpenAI`、`STranslate.Plugin.Ocr.WindowsBuiltIn`），其余插件源码保留在仓库。
- 每个插件的多语言资源/说明文件保持原样，不再额外携带未用资源。

### 3.2 极速化
- 预装插件 21 → 2：减少程序集加载、类型扫描与反射开销（PluginManager 逐个加载全部插件程序集）。
- OCR 由“拉起外置 WeChatOCR.exe + 加载模型”改为系统进程内 WinRT API，消除子进程启动与模型冷加载时间。
- 翻译保持 DeepSeek 流式输出（首 token 直出），不改协议；共享 `IHttpService` 连接复用。
- 不增加后台检查：`AutoCheckUpdate=false`，无网络启动依赖。

### 3.3 重构与工程化
- 源码仓库：`D:\桌面\STranslate-Custom`，基于上游 v2.0.12，改动以 `patches/*.patch` 归档。
- 新增 `scripts/build-lite.ps1`：构建主程序 + 新 OCR 插件、组装 Lite 目录、打 zip、算 SHA256。
- 本地 `D:\Apps\STranslate` 保持独立便携形态；构建用 SDK/NuGet 缓存在发布后清理。

## 4. 验收指标与测量方式

| 指标 | 基线 | 目标 | 实测方式 |
| --- | --- | --- | --- |
| 运行目录体积 | 84.7 MB | ≤ 26 MB | `Measure-Object Length -Sum` |
| 发布 zip | 51.3 MB | ≤ 26 MB | 文件大小 |
| 预装插件数 | 21 | 2 | 启动日志“插件加载完成: 总计 N 个插件” |
| 插件加载耗时 | 0.6–4.1 s | < 1 s | Begin/Begin 后首条“插件加载完成”时间差 |
| 启动 Begin→End | 3.0–6.0 s | 降 ≥ 30% | 日志时间戳差（连续 3 次取中位数） |
| 内存 Working Set | 366 MB | 下降 | `Get-Process` |
| 截图翻译 | 微信 OCR→DeepSeek | 等价 + 更快 | 测试图 + 历史记录条目（OCR 文本 + 译文成功） |

## 5. 里程碑与交付物

| 里程碑 | 内容 | 状态 |
| --- | --- | --- |
| M1 | 基线测量、方案定稿（本文件） | 完成 |
| M2 | 新增 Windows OCR 插件源码 + 注册（slnx / PrePluginIDs） |  — |
| M3 | 构建主程序 + 插件，组装 Lite；切换本地配置（DeepSeek + Windows OCR）并验证截图翻译 |  — |
| M4 | 启动/内存/OCR 基准对比测试，填报告 |  — |
| M5 | 打 Lite zip（含 LICENSE/README/docs）、清理构建缓存与旧包、最终校验 |  — |

交付物：Lite 安装目录（`D:\Apps\STranslate`）、Lite zip（桌面）、本规划、`optimization-report.md`（实测前后对比）、`patches/`、`scripts/build-lite.ps1`。

## 6. 风险、约束与回退

- **语言覆盖**：当前系统只有 `zh-Hans-CN` OCR 语言包，可识别简中 + 英文（中英混排）；如需日韩/繁中，需要在 Windows 设置里安装对应语言包或装回微信 OCR 插件（源码保留，旧包可回退）。
- **识别精度**：Windows OCR 与微信 OCR 的排版/换行策略可能略有差异；验收以实际截图的中英文识别与翻译成功为准。
- **回退**：保留原有微信 OCR 插件源码与 `ServiceSettings.json` 备份（可重新加回 OcrSvcDatas 并启用该服务）；或使用旧版完整包。
- **上游升级**：不启用官方自动更新；升级时按 `patches/` 重放并重新构建。
- **许可**：保留 MIT LICENSE 与上游版权声明；微信 OCR 等第三方二进制不再进入 Lite 包。
