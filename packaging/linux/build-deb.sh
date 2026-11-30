#!/usr/bin/env bash
set -euo pipefail

ROOT="$(cd "$(dirname "${BASH_SOURCE[0]}")/../.." && pwd)"
PUBLISH_DIR="${1:-$ROOT/artifacts/GoT-Player-linux-x64-framework-dependent}"
PACKAGE_ROOT="$(mktemp -d)"
PACKAGE_DIR="$PACKAGE_ROOT/got-player"
VERSION="${PACKAGE_VERSION:-1.0.0}"
dpkg --validate-version "$VERSION"
OUTPUT="${2:-$ROOT/artifacts/GoT-Player_${VERSION}_amd64.deb}"
trap 'rm -rf "$PACKAGE_ROOT"' EXIT

if [[ ! -x "$PUBLISH_DIR/GoTPlayer.Linux" ]]; then
  printf 'Missing Linux publish. Run bash run-linux.sh publish first.\n' >&2
  exit 1
fi

install -d "$PACKAGE_DIR/DEBIAN" "$PACKAGE_DIR/opt/got-player" \
  "$PACKAGE_DIR/usr/bin" "$PACKAGE_DIR/usr/share/applications"
cp -a "$PUBLISH_DIR/." "$PACKAGE_DIR/opt/got-player/"
install -m 0644 "$ROOT/packaging/linux/DEBIAN/control" "$PACKAGE_DIR/DEBIAN/control"
sed -i "s/^Version: .*/Version: $VERSION/" "$PACKAGE_DIR/DEBIAN/control"
install -m 0755 "$ROOT/packaging/linux/usr-bin-got-player" "$PACKAGE_DIR/usr/bin/got-player"
install -m 0644 "$ROOT/packaging/linux/got-player.desktop" \
  "$PACKAGE_DIR/usr/share/applications/got-player.desktop"

mkdir -p "$(dirname "$OUTPUT")"
dpkg-deb --root-owner-group --build "$PACKAGE_DIR" "$OUTPUT"
printf 'Local install package created: %s\n' "$OUTPUT"