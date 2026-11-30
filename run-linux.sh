#!/usr/bin/env bash
set -euo pipefail

ROOT="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
PROJECT="$ROOT/src/GoTPlayer.Linux/GoTPlayer.Linux.csproj"
PUBLISH_DIR="$ROOT/artifacts/GoT-Player-linux-x64-framework-dependent"
MODE="${1:-run}"

case "$MODE" in
  run)
    shift || true
    if [[ -x "$PUBLISH_DIR/GoTPlayer.Linux" ]]; then
      exec "$PUBLISH_DIR/GoTPlayer.Linux" "$@"
    fi
    exec dotnet run --project "$PROJECT" -c Release -- "$@"
    ;;
  publish)
    dotnet publish "$PROJECT" -c Release -r linux-x64 --self-contained false -o "$PUBLISH_DIR"
    printf 'Framework-dependent player created at %s/GoTPlayer.Linux\n' "$PUBLISH_DIR"
    ;;
  package)
    PACKAGE_PUBLISH_DIR="$(mktemp -d)"
    trap 'rm -rf "$PACKAGE_PUBLISH_DIR"' EXIT
    dotnet publish "$PROJECT" -c Release -r linux-x64 --self-contained false -o "$PACKAGE_PUBLISH_DIR"
    bash "$ROOT/packaging/linux/build-deb.sh" "$PACKAGE_PUBLISH_DIR"
    ;;
  smoke)
    dotnet run --project "$PROJECT" -c Release -- --smoke-test
    ;;
  *)
    printf 'Usage: %s [run|publish|smoke]\n' "$0" >&2
    exit 2
    ;;
esac