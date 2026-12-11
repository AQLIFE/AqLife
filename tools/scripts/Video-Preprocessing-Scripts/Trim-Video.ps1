param(
    [Parameter(Mandatory = $true, Position = 0)]
    [string]$InputVideo
)

$ErrorActionPreference = "Stop"

if (-not (Get-Command ffmpeg -ErrorAction SilentlyContinue)) {
    throw "找不到 ffmpeg。请安装 FFmpeg，并将 bin 目录添加到 PATH。"
}
if (-not (Get-Command ffprobe -ErrorAction SilentlyContinue)) {
    throw "找不到 ffprobe。请安装 FFprobe，并将 bin 目录添加到 PATH。"
}
if (-not (Test-Path -LiteralPath $InputVideo -PathType Leaf)) {
    throw "找不到视频文件：$InputVideo"
}

$inputPath = (Resolve-Path -LiteralPath $InputVideo).Path
$directory = Split-Path -Parent $inputPath
$fileName = [System.IO.Path]::GetFileNameWithoutExtension($inputPath)
$extension = [System.IO.Path]::GetExtension($inputPath)
$outputPath = Join-Path $directory "$fileName.trimmed$extension"

if (Test-Path -LiteralPath $outputPath) {
    throw "输出文件已存在，不会覆盖：$outputPath"
}

Write-Host "正在读取视频时长..."
$durationText = & ffprobe -v error -show_entries format=duration `
    -of default=noprint_wrappers=1:nokey=1 $inputPath

if ($LASTEXITCODE -ne 0 -or [string]::IsNullOrWhiteSpace(($durationText -join ""))) {
    throw "无法读取视频时长。"
}

$culture = [System.Globalization.CultureInfo]::InvariantCulture
$duration = 0.0
if (-not [double]::TryParse(
    (($durationText -join "").Trim()),
    [System.Globalization.NumberStyles]::Float,
    $culture,
    [ref]$duration
)) {
    throw "无法解析视频时长：$durationText"
}

$targetDuration = $duration - 2.0
if ($targetDuration -le 0) {
    throw "视频时长不足 2 秒，无法删除最后 2 秒。"
}

$targetText = $targetDuration.ToString("0.########", $culture)
Write-Host "原视频时长：$duration 秒"
Write-Host "目标时长：$targetText 秒"
Write-Host "输出文件：$outputPath"

& ffmpeg -hide_banner -n -i $inputPath -t $targetText -map 0 -c copy $outputPath
if ($LASTEXITCODE -ne 0) {
    if (Test-Path -LiteralPath $outputPath) {
        Remove-Item -LiteralPath $outputPath -Force
    }
    throw "裁剪失败。请查看 FFmpeg 错误信息；某些容器/附加流可能不兼容。"
}

Write-Host "裁剪完成：$outputPath" -ForegroundColor Green
