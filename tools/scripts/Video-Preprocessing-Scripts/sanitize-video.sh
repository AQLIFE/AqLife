#!/usr/bin/env bash
set -euo pipefail

if [[ $# -ne 1 ]]; then
  echo "用法: $0 <原视频路径>" >&2
  exit 2
fi

input=$1
if [[ ! -f "$input" ]]; then
  echo "找不到视频文件: $input" >&2
  exit 1
fi

command -v ffmpeg >/dev/null 2>&1 || {
  echo "找不到 ffmpeg。请先安装: sudo apt install ffmpeg" >&2
  exit 1
}

input_dir=$(dirname -- "$input")
base=$(basename -- "$input")
if [[ "$base" == *.* ]]; then
  stem=${base%.*}
  ext=.${base##*.}
else
  stem=$base
  ext=
fi
output="${input_dir}/${stem}.cleaned${ext}"

if [[ -e "$output" ]]; then
  echo "输出文件已存在，不会覆盖: $output" >&2
  exit 1
fi

echo "正在清除容器、流和章节元数据..."
echo "输入: $input"
echo "输出: $output"

ffmpeg -hide_banner -n -i "$input" \
  -map 0 \
  -map_metadata -1 \
  -map_metadata:s -1 \
  -map_chapters -1 \
  -c copy \
  "$output"

echo "元数据清理完成: $output"
echo "提示: FFmpeg 可能会在输出文件中写入自己的 encoder 标记。"
