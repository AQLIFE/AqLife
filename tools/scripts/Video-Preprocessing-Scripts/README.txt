# 视频预处理脚本

包含 Windows PowerShell 和 Ubuntu Bash 两个平台的两个脚本：

- `Trim-Video.ps1` / `trim-video.sh`：删除最后 2 秒，不重新编码。
- `Sanitize-Video.ps1` / `sanitize-video.sh`：清除容器级、流级和章节元数据，不重新编码。

## Ubuntu 安装依赖

```bash
sudo apt update
sudo apt install ffmpeg
```

## Ubuntu 运行

先赋予执行权限（只需执行一次）：

```bash
chmod +x trim-video.sh sanitize-video.sh
```

运行：

```bash
./trim-video.sh "/path/to/input video.mp4"
./sanitize-video.sh "/path/to/input video.mp4"
```

## Windows 运行

确保 FFmpeg 已安装，且 `ffmpeg.exe`、`ffprobe.exe` 所在的 `bin` 目录已加入 PATH。

```powershell
.\Trim-Video.ps1 "D:\Videos\input video.mp4"
.\Sanitize-Video.ps1 "D:\Videos\input video.mp4"
```

如果执行策略阻止脚本，可对单次调用使用：

```powershell
powershell -ExecutionPolicy Bypass -File ".\Trim-Video.ps1" "D:\Videos\input video.mp4"
powershell -ExecutionPolicy Bypass -File ".\Sanitize-Video.ps1" "D:\Videos\input video.mp4"
```

## 输出命名

- 裁剪：`原文件名.trimmed.扩展名`
- 脱敏：`原文件名.cleaned.扩展名`

输出与输入位于同一目录。若输出文件已存在，脚本会停止，不会覆盖。

## 建议流程

```text
原视频
  -> trim-video / Trim-Video
  -> *.trimmed.mp4
  -> sanitize-video / Sanitize-Video
  -> *.trimmed.cleaned.mp4
  -> FFprobe 检查 + 实际播放检查
  -> 上传最终文件
```

如果不需要裁剪，直接对原视频运行脱敏脚本即可。

## 元数据清理范围与限制

脚本使用 FFmpeg 的 stream copy，并禁用全局元数据、流级元数据和章节元数据的复制：

- `-map_metadata -1`：不复制全局元数据。
- `-map_metadata:s -1`：不复制流级元数据。
- `-map_chapters -1`：不复制章节信息。
- `-c copy`：不重新编码音视频流。

这通常可以清除 MP4/MOV 等容器元数据中的位置标签（例如 QuickTime location/GPS 标签），无需识别画面内容。

但它不是对所有媒体格式和所有隐藏数据的绝对保证：
- 编码数据内部的 SEI、厂商私有数据或其他非容器标签信息，不一定会被清除。
- `-map 0` 会保留输入中的所有流，包括字幕、数据流和附件流；附件文件自身若包含位置或个人信息，脚本不会深入修改附件内容。
- 画面中可见的 GPS、地图、地址、车牌、水印，以及语音中说出的地点，不属于元数据清理范围。
- FFmpeg 可能会写入新的 `encoder` 标记；这属于处理软件信息，不是原始拍摄位置。

因此，处理后建议用 FFprobe 检查 `format.tags`、`streams[].tags` 和章节，并实际播放确认画面、声音、字幕和时长。对高隐私要求的素材，应针对具体格式和流类型做额外检查。
