param(
    [string]$Dotnet = 'D:\Apps\dotnet-sdk\dotnet.exe',
    [string]$Version = '1.0.0',
    [string]$OutputZip = ''
)

$ErrorActionPreference = 'Stop'
$repo = Split-Path -Parent $PSScriptRoot
$src = Join-Path $repo 'src'
if (-not (Test-Path $Dotnet)) { throw "dotnet SDK not found: $Dotnet" }
if (-not $OutputZip) { $OutputZip = Join-Path $repo ("dist\STranslate-$Version-Portable-Lite-win-x64.zip") }
$outDir = Split-Path -Parent $OutputZip
New-Item -ItemType Directory -Path $outDir -Force | Out-Null
$env:DOTNET_CLI_TELEMETRY_OPTOUT = '1'
$env:DOTNET_NOLOGO = '1'

Set-Location $src
$mainProj = 'STranslate\STranslate.csproj'
$openAiProj = 'Plugins\STranslate.Plugin.Translate.OpenAI\STranslate.Plugin.Translate.OpenAI.csproj'
$winOcrProj = 'Plugins\STranslate.Plugin.Ocr.WindowsBuiltIn\STranslate.Plugin.Ocr.WindowsBuiltIn.csproj'
$verArgs = @("/p:Version=$Version", "/p:PackageVersion=$Version", "/p:InformationalVersion=$Version")
foreach ($proj in @($mainProj, $openAiProj, $winOcrProj)) {
    Write-Host "==> building $proj"
    & $Dotnet build $proj -c Release @verArgs -v minimal
    if ($LASTEXITCODE -ne 0) { throw "build failed: $proj" }
}

$art = Join-Path $src '.artifacts\Release'
$stage = Join-Path $outDir '.stage-lite'
if (Test-Path $stage) { Remove-Item -Recurse -Force $stage }
New-Item -ItemType Directory -Path $stage | Out-Null

# 主程序文件与资源（白名单：Costura 已把依赖内嵌进 STranslate.dll，构建目录里其他松散 DLL 都是冗余）
$mainFiles = @(
    'STranslate.exe', 'STranslate.dll', 'STranslate.deps.json', 'STranslate.runtimeconfig.json',
    'STranslate.Plugin.dll', 'STranslate.Plugin.deps.json', 'STranslate.Plugin.xml',
    'e_sqlite3.dll', 'z_stranslate_host.exe'
)
foreach ($f in $mainFiles) {
    Copy-Item (Join-Path $art $f) (Join-Path $stage $f) -Force
}
foreach ($d in 'Images', 'Languages') {
    if (Test-Path (Join-Path $art $d)) { Copy-Item (Join-Path $art $d) (Join-Path $stage $d) -Recurse -Force }
}

# 仅 2 个插件：OpenAI 翻译插件（去除宿主已有程序集）与 Windows OCR 插件（不携带 25MB WinRT 投影）
$plugins = Join-Path $stage 'Plugins'
$pOpenAI = Join-Path $plugins 'STranslate.Plugin.Translate.OpenAI'
New-Item -ItemType Directory -Path $pOpenAI -Force | Out-Null
Get-ChildItem (Join-Path $art 'Plugins\STranslate.Plugin.Translate.OpenAI') -Force |
    Where-Object { $_.Name -notin 'STranslate.Plugin.dll', 'STranslate.Plugin.xml' } |
    ForEach-Object { Copy-Item -LiteralPath $_.FullName -Destination $pOpenAI -Recurse -Force }

$pWin = Join-Path $plugins 'STranslate.Plugin.Ocr.WindowsBuiltIn'
New-Item -ItemType Directory -Path $pWin -Force | Out-Null
foreach ($n in 'STranslate.Plugin.Ocr.WindowsBuiltIn.dll', 'STranslate.Plugin.Ocr.WindowsBuiltIn.deps.json', 'plugin.json', 'icon.png') {
    Copy-Item (Join-Path $art "Plugins\STranslate.Plugin.Ocr.WindowsBuiltIn\$n") (Join-Path $pWin $n) -Force
}

# 许可证、说明、文档与补丁
Copy-Item (Join-Path $repo 'LICENSE') (Join-Path $stage 'LICENSE') -Force
Copy-Item (Join-Path $repo 'packaging\README.txt') (Join-Path $stage 'README.txt') -Force
$docs = Join-Path $stage 'docs'
New-Item -ItemType Directory -Path $docs -Force | Out-Null
foreach ($n in 'optimization-plan.md', 'optimization-report.md') {
    $p = Join-Path $repo "docs\$n"
    if (Test-Path $p) { Copy-Item $p (Join-Path $docs $n) -Force }
}
$patchDir = Join-Path $docs 'patches'
New-Item -ItemType Directory -Path $patchDir -Force | Out-Null
if (Test-Path (Join-Path $repo 'patches')) {
    Get-ChildItem (Join-Path $repo 'patches') -File | ForEach-Object { Copy-Item $_.FullName (Join-Path $patchDir $_.Name) -Force }
}

# 空的 PortableConfig：解压即默认便携模式且不带任何配置
New-Item -ItemType Directory -Path (Join-Path $stage 'PortableConfig') -Force | Out-Null

if (Test-Path $OutputZip) { Remove-Item -LiteralPath $OutputZip -Force }
Add-Type -AssemblyName System.IO.Compression.FileSystem
[System.IO.Compression.ZipFile]::CreateFromDirectory($stage, $OutputZip, [System.IO.Compression.CompressionLevel]::Optimal, $false)
Remove-Item -Recurse -Force $stage

$size = (Get-Item $OutputZip).Length / 1MB
$hash = (Get-FileHash $OutputZip -Algorithm SHA256).Hash
Write-Host ("output: {0}" -f $OutputZip)
Write-Host ("size: {0:N2} MB" -f $size)
Write-Host ("sha256: {0}" -f $hash)
