#!/usr/bin/env bash
set -euo pipefail

repo_root="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)"
sdk_version="$(awk -F'"' '/"version"/ { print $4; exit }' "$repo_root/global.json")"
dotnet_dir="$repo_root/.dotnet"
dotnet_bin="$dotnet_dir/dotnet"

case "$(uname -m)" in
  arm64) dotnet_arch="arm64" ;;
  x86_64) dotnet_arch="x64" ;;
  *) echo "Unsupported macOS architecture: $(uname -m)" >&2; exit 1 ;;
esac

if [[ ! -x "$dotnet_bin" ]] || [[ "$($dotnet_bin --version 2>/dev/null || true)" != "$sdk_version" ]]; then
  command -v curl >/dev/null 2>&1 || { echo "curl is required." >&2; exit 1; }
  install_script="$(mktemp -t pvnext-dotnet-install.XXXXXX.sh)"
  trap 'rm -f "$install_script"' EXIT
  curl --fail --location --silent --show-error \
    https://dot.net/v1/dotnet-install.sh \
    --output "$install_script"
  bash "$install_script" --version "$sdk_version" --architecture "$dotnet_arch" --install-dir "$dotnet_dir"
fi

"$dotnet_bin" restore "$repo_root/PVNext.sln" --locked-mode
"$dotnet_bin" build "$repo_root/PVNext.sln" --configuration Release --no-restore
"$dotnet_bin" test "$repo_root/PVNext.sln" --configuration Release --no-build

echo
echo "PVNext bootstrap completed. Start the Mock UI with:"
echo "  $dotnet_bin run --project $repo_root/src/PVNext.App/PVNext.App.csproj"
