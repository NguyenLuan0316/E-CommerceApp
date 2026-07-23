#!/usr/bin/env bash
set -euo pipefail
repo_root="$(cd "$(dirname "$0")/.." && pwd)"
configuration="${1:-Release}"

for rid in osx-arm64 osx-x64; do
  publish_dir="$repo_root/artifacts/macos/$rid/publish"
  app_dir="$repo_root/artifacts/macos/$rid/EcommerceAnalytics.app"
  contents="$app_dir/Contents"
  rm -rf "$app_dir"
  mkdir -p "$contents/MacOS" "$contents/Resources" "$publish_dir"
  dotnet publish "$repo_root/src/EcommerceAnalytics.Desktop/EcommerceAnalytics.Desktop.csproj" \
    -c "$configuration" -r "$rid" --self-contained true -p:PublishTrimmed=false -o "$publish_dir"
  cp -R "$publish_dir/." "$contents/MacOS/"
  chmod +x "$contents/MacOS/EcommerceAnalytics.Desktop"
  cp "$repo_root/scripts/macos-Info.plist" "$contents/Info.plist"
  (cd "$repo_root/artifacts/macos/$rid" && zip -qry "../EcommerceAnalytics-$rid.zip" "EcommerceAnalytics.app")
  echo "macOS artifact: $app_dir"
done
