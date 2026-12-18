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

for cmd in ffmpeg ffprobe awk; do
  command -v "$cmd" >/dev/null 2>&1 || {
    echo "找不到命令: $cmd。请先安装 ffmpeg。" >&2
    exit 1
  }
done

input_dir=$(dirname -- "$input")
base=$(basename -- "$input")
if [[ "$base" == *.* ]]; then
  stem=${base%.*}
  ext=.${base##*.}
else
  stem=$base
  ext=
fi
output="${input_dir}/${stem}.trimmed${ext}"

if [[ -e "$output" ]]; then
  echo "输出文件已存在，不会覆盖: $output" >&2
  exit 1
fi

echo "正在读取视频时长..."
duration=$(ffprobe -v error -show_entries format=duration \
  -of default=noprint_wrappers=1:nokey=1 "$input")

if [[ -z "$duration" ]]; then
  echo "无法读取视频时长。" >&2
  exit 1
fi

target=$(awk -v d="$duration" 'BEGIN {
  t = d - 2.0
  if (t <= 0) exit 1
  printf "%.8f", t
}') || {
  echo "视频时长不足 2 秒，无法删除最后 2 秒。" >&2
  exit 1
}

echo "原视频时长: $duration 秒"
echo "目标时长: $target 秒"
echo "输出文件: $output"

ffmpeg -hide_banner -n -i "$input" -t "$target" -map 0 -c copy "$output"
echo "裁剪完成: $output"
