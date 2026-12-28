#!/usr/bin/env bash
# Compiles librnnoise.so (Xiph.Org RNNoise, BSD 3-Clause License) from upstream source on Linux x86_64.
set -euo pipefail
SCRIPT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"

if [[ -f "$SCRIPT_DIR/librnnoise.so" ]]; then
    echo "librnnoise.so is already present in $SCRIPT_DIR"
    exit 0
fi

WORK_DIR="$(mktemp -d)"
trap 'rm -rf "$WORK_DIR"' EXIT

git clone --depth 1 https://github.com/xiph/rnnoise.git "$WORK_DIR/rnnoise"
cd "$WORK_DIR/rnnoise"
./autogen.sh
./configure --disable-examples --disable-doc --with-pic
make -j"$(nproc)"
cp -L .libs/librnnoise.so.0.* "$SCRIPT_DIR/librnnoise.so"
strip --strip-unneeded "$SCRIPT_DIR/librnnoise.so" || true
echo "Built $SCRIPT_DIR/librnnoise.so successfully."
