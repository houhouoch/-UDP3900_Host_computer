#!/usr/bin/env bash
set -euo pipefail

repo_root="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)"
dotnet_bin="$repo_root/.dotnet/dotnet"

case "$(uname -m)" in
  arm64) runtime="osx-arm64" ;;
  x86_64) runtime="osx-x64" ;;
  *) echo "Unsupported macOS architecture: $(uname -m)" >&2; exit 1 ;;
esac

if [[ ! -x "$dotnet_bin" ]]; then
  echo "Run scripts/bootstrap-macos.sh first." >&2
  exit 1
fi

publish_root="$repo_root/artifacts/publish"
output_dir="$publish_root/$runtime"
case "$output_dir" in
  "$publish_root"/*) ;;
  *) echo "Refusing to clean unexpected output path: $output_dir" >&2; exit 1 ;;
esac

rm -rf "$output_dir"
mkdir -p "$output_dir"

"$dotnet_bin" publish "$repo_root/src/PVNext.App/PVNext.App.csproj" \
  --configuration Release \
  --runtime "$runtime" \
  --self-contained true \
  -p:PublishSingleFile=true \
  --output "$output_dir"

echo "Published to $output_dir"
echo "This local build is not code-signed or notarized for distribution."
