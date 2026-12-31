#!/usr/bin/env bash
# SoloVoice AI — Native Linux Package Builder (.deb, .rpm, .AppImage)
# Builds graphical Software Center packages from "Linux Source Code" on Ubuntu / Debian / CI.
# License: MIT

set -euo pipefail

SCRIPT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
LINUX_SRC_DIR="$(cd "${SCRIPT_DIR}/.." && pwd)"
REPO_ROOT="$(cd "${LINUX_SRC_DIR}/.." && pwd)"
OUT_DIR="${1:-${REPO_ROOT}/dist-linux}"

VERSION=$(grep -oPm1 '(?<=<Version>)[^<]+' "${LINUX_SRC_DIR}/SoloVoice.Linux.csproj" || echo "1.0.19")
echo "=== Building SoloVoice AI v${VERSION} for Linux (x86_64) ==="

mkdir -p "${OUT_DIR}"
WORK_DIR="$(mktemp -d)"
trap 'rm -rf "${WORK_DIR}"' EXIT

PUB_DIR="${WORK_DIR}/publish"
dotnet publish "${LINUX_SRC_DIR}/SoloVoice.Linux.csproj" \
    -c Release \
    -r linux-x64 \
    --self-contained true \
    -o "${PUB_DIR}"

chmod 0755 "${PUB_DIR}/SoloVoice"

# Self-test DSP + ONNX + RNNoise engine
"${PUB_DIR}/SoloVoice" --check

# Run pure-C# cross-platform .deb + .rpm + .AppImage packager
dotnet run --project "${SCRIPT_DIR}/PackageBuilder/SoloVoice.LinuxPackager.csproj" -c Release -- \
    --version "${VERSION}" \
    --publish-dir "${PUB_DIR}" \
    --packaging-dir "${SCRIPT_DIR}" \
    --output-dir "${OUT_DIR}"

# Generate SHA-256 sidecar files for verified auto-updates
(
    cd "${OUT_DIR}"
    for pkg in "SoloVoice_AI_v${VERSION}_amd64.deb" \
               "SoloVoice_AI_v${VERSION}_x86_64.rpm" \
               "SoloVoice_AI_v${VERSION}_x86_64.AppImage"; do
        if [ -f "$pkg" ]; then
            sha256sum "$pkg" > "${pkg}.sha256"
            echo "Built: ${OUT_DIR}/${pkg}"
        fi
    done
)
