param(
    [Parameter(Mandatory = $true, Position = 0)]
    [string]$InputVideo
)

$ErrorActionPreference = "Stop"

if (-not (Get-Command ffmpeg -ErrorAction SilentlyContinue)) {
    throw "找不到 ffmpeg。请安装 FFmpeg，并将 bin 目录添加到 PATH。"
}
if (-not (Test-Path -LiteralPath $InputVideo -PathType Leaf)) {
    throw "找不到视频文件：$InputVideo"
}

$inputPath = (Resolve-Path -LiteralPath $InputVideo).Path
$directory = Split-Path -Parent $inputPath
$fileName = [System.IO.Path]::GetFileNameWithoutExtension($inputPath)
$extension = [System.IO.Path]::GetExtension($inputPath)
$outputPath = Join-Path $directory "$fileName.cleaned$extension"

if (Test-Path -LiteralPath $outputPath) {
    throw "输出文件已存在，不会覆盖：$outputPath"
}

Write-Host "正在清除容器、流和章节元数据..."
Write-Host "输入：$inputPath"
Write-Host "输出：$outputPath"

& ffmpeg -hide_banner -n -i $inputPath `
    -map 0 `
    -map_metadata -1 `
    -map_metadata:s -1 `
    -map_chapters -1 `
    -c copy `
    $outputPath

if ($LASTEXITCODE -ne 0) {
    if (Test-Path -LiteralPath $outputPath) {
        Remove-Item -LiteralPath $outputPath -Force
    }
    throw "元数据清理失败。请查看 FFmpeg 错误信息。"
}

Write-Host "元数据清理完成：$outputPath" -ForegroundColor Green
Write-Host "提示：FFmpeg 可能会在输出文件中写入自己的 encoder 标记。"
