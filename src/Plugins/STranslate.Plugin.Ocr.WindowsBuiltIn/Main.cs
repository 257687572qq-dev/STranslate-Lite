using STranslate.Plugin;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Controls;
using Windows.Globalization;
using Windows.Graphics.Imaging;
using Windows.Storage.Streams;
using WinOcrEngine = Windows.Media.Ocr.OcrEngine;

namespace STranslate.Plugin.Ocr.WindowsBuiltIn;

/// <summary>
/// 基于 Windows.Media.Ocr 的轻量离线 OCR 插件（进程内调用，无额外二进制依赖）。
/// </summary>
public sealed class Main : IOcrPlugin
{
    // Windows OCR 会把中文按“词”用空格拆开（如“截 图 翻 译”），这里合并 CJK 字符间的空格。
    private static readonly Regex CjkSpaces = new(
        @"(?<=[\u2E80-\u9FFF\uF900-\uFAFF\u3000-\u303F\uFF00-\uFFEF])\s+(?=[\u2E80-\u9FFF\uF900-\uFAFF\u3000-\u303F\uFF00-\uFFEF])",
        RegexOptions.Compiled);

    // 版本号/小数中的点常被识别为间隔号并带空格（如“2 · 0 · 12”），归一化为“2.0.12”。
    private static readonly Regex DigitSeparator = new(
        @"(?<=\d)\s*[·•・‧．]\s*(?=\d)",
        RegexOptions.Compiled);

    public IEnumerable<LangEnum> SupportedLanguages { get; } =
    [
        LangEnum.Auto,
        LangEnum.ChineseSimplified,
        LangEnum.ChineseTraditional,
        LangEnum.English,
    ];

    public bool SupportBoxPoints() => true;

    public void Init(IPluginContext context)
    {
        // 无需保存配置：识别引擎完全使用系统能力。
    }

    public void Dispose()
    {
    }

    public Control GetSettingUI()
    {
        var languages = string.Join("、", WinOcrEngine.AvailableRecognizerLanguages.Select(l => l.DisplayName));
        if (string.IsNullOrEmpty(languages))
            languages = "未安装任何 OCR 语言包";

        var text = "使用 Windows 系统内置 OCR 引擎（Windows.Media.Ocr），离线运行，无需 API Key。\n"
                 + "系统当前可用的 OCR 语言：" + languages + "。\n"
                 + "如需识别其他语言，请在 Windows 设置中安装对应语言包。";

        return new UserControl
        {
            Content = new TextBlock
            {
                Margin = new Thickness(4, 2, 4, 2),
                Text = text,
                TextWrapping = TextWrapping.Wrap,
            },
        };
    }

    public async Task<OcrResult> RecognizeAsync(OcrRequest request, CancellationToken cancellationToken = default)
    {
        var result = new OcrResult();
        if (request.ImageData is null || request.ImageData.Length == 0)
            return result.Fail("Image data is empty.");

        cancellationToken.ThrowIfCancellationRequested();

        try
        {
            var engine = CreateEngine(request.Language);
            if (engine is null)
                return result.Fail("Windows OCR engine is not available. Install an OCR language pack in Windows Settings.");

            var stream = new InMemoryRandomAccessStream();
            try
            {
                var writer = new DataWriter(stream);
                writer.WriteBytes(request.ImageData);
                await writer.StoreAsync();
                await writer.FlushAsync();
                writer.DetachStream();
                writer.Dispose();

                stream.Seek(0);
                var decoder = await BitmapDecoder.CreateAsync(stream);

                var maxDim = (double)WinOcrEngine.MaxImageDimension;
                // 保持原始分辨率识别（实测放大反而会让英文单词被拆开、准确率下降）；
                // 仅在超过引擎上限时等比缩小，并把坐标还原回原图像素。
                var scale = 1.0;
                var needScale = decoder.PixelWidth > maxDim || decoder.PixelHeight > maxDim;
                if (needScale)
                    scale = maxDim / Math.Max(decoder.PixelWidth, decoder.PixelHeight);

                SoftwareBitmap bitmap;
                if (needScale)
                {
                    var transform = new BitmapTransform
                    {
                        ScaledWidth = (uint)Math.Max(1, Math.Round(decoder.PixelWidth * scale)),
                        ScaledHeight = (uint)Math.Max(1, Math.Round(decoder.PixelHeight * scale)),
                        InterpolationMode = BitmapInterpolationMode.Fant,
                    };
                    bitmap = await decoder.GetSoftwareBitmapAsync(
                        BitmapPixelFormat.Bgra8,
                        BitmapAlphaMode.Premultiplied,
                        transform,
                        ExifOrientationMode.RespectExifOrientation,
                        ColorManagementMode.DoNotColorManage);
                }
                else
                {
                    bitmap = await decoder.GetSoftwareBitmapAsync(
                        BitmapPixelFormat.Bgra8,
                        BitmapAlphaMode.Premultiplied);
                }

                cancellationToken.ThrowIfCancellationRequested();

                using (bitmap)
                {
                    var ocr = await engine.RecognizeAsync(bitmap);
                    var inverseScale = 1.0 / scale;

                    foreach (var line in ocr.Lines)
                    {
                        var text = NormalizeLine(line.Text);
                        if (string.IsNullOrEmpty(text))
                            continue;

                        var left = double.MaxValue;
                        var top = double.MaxValue;
                        var right = double.MinValue;
                        var bottom = double.MinValue;
                        foreach (var word in line.Words)
                        {
                            var rect = word.BoundingRect;
                            if (rect.Width <= 0 || rect.Height <= 0)
                                continue;

                            left = Math.Min(left, rect.X);
                            top = Math.Min(top, rect.Y);
                            right = Math.Max(right, rect.X + rect.Width);
                            bottom = Math.Max(bottom, rect.Y + rect.Height);
                        }

                        var content = new OcrContent { Text = text };
                        if (right > left && bottom > top)
                        {
                            var x1 = (float)(left * inverseScale);
                            var y1 = (float)(top * inverseScale);
                            var x2 = (float)(right * inverseScale);
                            var y2 = (float)(bottom * inverseScale);
                            content.BoxPoints.Add(new BoxPoint(x1, y1));
                            content.BoxPoints.Add(new BoxPoint(x2, y1));
                            content.BoxPoints.Add(new BoxPoint(x2, y2));
                            content.BoxPoints.Add(new BoxPoint(x1, y2));
                        }

                        result.OcrContents.Add(content);
                    }

                    result.Language = engine.RecognizerLanguage.LanguageTag;
                }
            }
            finally
            {
                stream.Dispose();
            }

            return result;
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception ex)
        {
            return result.Fail($"Windows OCR failed: {ex.Message}");
        }
    }

    private static WinOcrEngine? CreateEngine(LangEnum language)
    {
        var tag = language switch
        {
            LangEnum.ChineseSimplified => "zh-Hans-CN",
            LangEnum.ChineseTraditional => "zh-Hant-TW",
            LangEnum.English => "en-US",
            _ => null,
        };

        if (!string.IsNullOrEmpty(tag))
        {
            try
            {
                var engine = WinOcrEngine.TryCreateFromLanguage(new Language(tag));
                if (engine is not null)
                    return engine;
            }
            catch
            {
                // 语言包不可用时回退到系统用户语言配置。
            }
        }

        var profileEngine = WinOcrEngine.TryCreateFromUserProfileLanguages();
        if (profileEngine is not null)
            return profileEngine;

        foreach (var available in WinOcrEngine.AvailableRecognizerLanguages)
        {
            var engine = WinOcrEngine.TryCreateFromLanguage(available);
            if (engine is not null)
                return engine;
        }

        return null;
    }

    private static string NormalizeLine(string? text)
    {
        if (string.IsNullOrWhiteSpace(text))
            return string.Empty;

        var normalized = CjkSpaces.Replace(text.Trim(), string.Empty);
        normalized = DigitSeparator.Replace(normalized, ".");
        return normalized;
    }
}
