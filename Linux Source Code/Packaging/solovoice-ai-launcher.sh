#!/usr/bin/env bash
# SoloVoice AI — Smart Linux Launcher & Pre-Flight Dependency Checker
# License: MIT

set -u

APP_DIR="/opt/solovoice-ai"
SELF_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
if [ -n "${APPDIR:-}" ] && [ -x "${APPDIR}/opt/solovoice-ai/SoloVoice" ]; then
    APP_DIR="${APPDIR}/opt/solovoice-ai"
elif [ -x "${SELF_DIR}/opt/solovoice-ai/SoloVoice" ]; then
    APP_DIR="${SELF_DIR}/opt/solovoice-ai"
fi
APP_BIN="${APP_DIR}/SoloVoice"
export LD_LIBRARY_PATH="${APP_DIR}${LD_LIBRARY_PATH:+:$LD_LIBRARY_PATH}"

has_icu_lib() {
    if ls /usr/lib*/libicuuc.so.* /usr/lib/*-linux-gnu/libicuuc.so.* /lib*/libicuuc.so.* >/dev/null 2>&1; then
        return 0
    fi
    if command -v ldconfig >/dev/null 2>&1 && ldconfig -p 2>/dev/null | grep -qF "libicuuc.so"; then
        return 0
    fi
    return 1
}

# Headless CLI flags enable automatic ICU fallback immediately before bypassing GUI pre-flight checks
if ! has_icu_lib; then
    export DOTNET_SYSTEM_GLOBALIZATION_INVARIANT=1
fi

# Sub-3ms Unix domain socket fast-path for GNOME/Wayland global hotkeys (avoids spawning a second .NET runtime)
if [ "${1:-}" = "--hotkey" ] && [ -n "${2:-}" ]; then
    SOCK_PATH="${XDG_RUNTIME_DIR:-/tmp}/solovoice_ai_ipc.sock"
    if [ ! -S "$SOCK_PATH" ]; then
        SOCK_PATH="/tmp/solovoice_ai_ipc_${USER:-default}.sock"
    fi
    if [ -S "$SOCK_PATH" ] && command -v python3 >/dev/null 2>&1; then
        case "$(printf '%s' "$2" | tr '[:upper:]' '[:lower:]')" in
            toggle|toggleisolation) IPC_CMD="HOTKEY:ToggleIsolation" ;;
            max|presetmax)          IPC_CMD="HOTKEY:PresetMax" ;;
            balanced|presetbalanced) IPC_CMD="HOTKEY:PresetBalanced" ;;
            soft|presetsoft)        IPC_CMD="HOTKEY:PresetSoft" ;;
            *)                      IPC_CMD="" ;;
        esac
        if [ -n "$IPC_CMD" ]; then
            if python3 -c "import socket,sys; s=socket.socket(socket.AF_UNIX); s.settimeout(0.5); s.connect(sys.argv[1]); s.sendall(sys.argv[2].encode()); s.close()" "$SOCK_PATH" "$IPC_CMD" >/dev/null 2>&1; then
                exit 0
            fi
        fi
    fi
fi

# Headless CLI flags bypass GUI pre-flight checks
for arg in "$@"; do
    case "$arg" in
        --check|--restore-mic|--export-icons|--hotkey|--hide-tray)
            exec "$APP_BIN" "$@"
            ;;
    esac
done

has_lib() {
    local soname="$1"
    if command -v ldconfig >/dev/null 2>&1; then
        if ldconfig -p 2>/dev/null | grep -qF "$soname"; then
            return 0
        fi
    fi
    for dir in /usr/lib/x86_64-linux-gnu /lib/x86_64-linux-gnu /usr/lib64 /lib64 /usr/lib /lib; do
        if [ -e "${dir}/${soname}" ]; then
            return 0
        fi
    done
    return 1
}

MISSING_DESC=()
APT_PKGS=()
DNF_PKGS=()
PAC_PKGS=()
ZYP_PKGS=()
APK_PKGS=()

check_comp() {
    local ok="$1" label="$2" apt_p="$3" dnf_p="$4" pac_p="$5" zyp_p="$6" apk_p="$7"
    if [ "$ok" != "0" ]; then
        MISSING_DESC+=("$label")
        [ -n "$apt_p" ] && APT_PKGS+=("$apt_p")
        [ -n "$dnf_p" ] && DNF_PKGS+=("$dnf_p")
        [ -n "$pac_p" ] && PAC_PKGS+=("$pac_p")
        [ -n "$zyp_p" ] && ZYP_PKGS+=("$zyp_p")
        [ -n "$apk_p" ] && APK_PKGS+=("$apk_p")
    fi
}

has_lib "libX11.so.6";          check_comp "$?" "X11 Core (libX11)"             "libx11-6"          "libX11"            "libx11"        "libX11-6"          "libx11"
has_lib "libXi.so.6";           check_comp "$?" "XInput2 Hotkeys (libXi)"       "libxi6"            "libXi"             "libxi"         "libXi6"            "libxi"
has_lib "libICE.so.6";          check_comp "$?" "X11 ICE Session (libICE)"      "libice6"           "libICE"            "libice"        "libICE6"           "libice"
has_lib "libSM.so.6";           check_comp "$?" "X11 Session Mgmt (libSM)"      "libsm6"            "libSM"             "libsm"         "libSM6"            "libsm"
has_lib "libfontconfig.so.1";   check_comp "$?" "Fontconfig (libfontconfig)"    "libfontconfig1"    "fontconfig"        "fontconfig"    "libfontconfig1"    "fontconfig"
has_lib "libpulse-simple.so.0"; check_comp "$?" "PulseAudio / PipeWire Client"  "libpulse0"         "pulseaudio-libs"   "libpulse"      "libpulse0"         "libpulse"
command -v pactl >/dev/null 2>&1; check_comp "$?" "Audio Router CLI (pactl)"    "pulseaudio-utils"  "pulseaudio-utils"  "libpulse"      "pulseaudio-utils"  "pulseaudio-utils"

if ! has_icu_lib; then
    APT_ICU_PKG=""
    if command -v apt-cache >/dev/null 2>&1; then
        APT_ICU_PKG=$(apt-cache --names-only search '^libicu[0-9]+$' 2>/dev/null | awk '{print $1}' | sort -V | tail -n1)
    fi
    ZYP_ICU_PKG="libicu"
    if command -v zypper >/dev/null 2>&1; then
        DET_ZYP=$(zypper --non-interactive search -s libicu 2>/dev/null | grep -oE 'libicu[0-9_]+' | sort -V | tail -n1 || true)
        [ -n "$DET_ZYP" ] && ZYP_ICU_PKG="$DET_ZYP"
    fi
    check_comp "1" "Unicode Globalization (libicu)" "${APT_ICU_PKG}" "libicu" "icu" "${ZYP_ICU_PKG}" "icu-libs"
fi

ask_install_dialog() {
    local msg="$1"
    if command -v zenity >/dev/null 2>&1; then
        zenity --question --title="SoloVoice AI — Missing Linux Components" \
               --width=480 \
               --ok-label="Download & Install Automatically" \
               --cancel-label="Try Launching Anyway" \
               --text="$msg"
        return $?
    elif command -v kdialog >/dev/null 2>&1; then
        kdialog --title "SoloVoice AI — Missing Linux Components" \
                --yes-label "Download & Install Automatically" \
                --no-label "Try Launching Anyway" \
                --yesno "$msg"
        return $?
    elif command -v xmessage >/dev/null 2>&1; then
        xmessage -center -title "SoloVoice AI" -buttons "Install Automatically:0,Skip:1" "$msg"
        return $?
    fi
    return 0
}

show_error_dialog() {
    local msg="$1"
    if command -v zenity >/dev/null 2>&1; then
        zenity --error --title="SoloVoice AI" --width=460 --text="$msg"
    elif command -v kdialog >/dev/null 2>&1; then
        kdialog --title "SoloVoice AI" --error "$msg"
    elif command -v xmessage >/dev/null 2>&1; then
        xmessage -center -title "SoloVoice AI" "$msg"
    else
        echo "$msg" >&2
    fi
}

if [ "${#MISSING_DESC[@]}" -gt 0 ]; then
    LIST_TEXT=$(printf "  • %s\n" "${MISSING_DESC[@]}")
    PROMPT_MSG="SoloVoice AI detected missing system components required on your Linux distribution:

${LIST_TEXT}
Would you like SoloVoice AI to download and install them automatically from your distribution's official repositories?"

    if ask_install_dialog "$PROMPT_MSG"; then
        INSTALL_CMD=""
        if command -v apt-get >/dev/null 2>&1 && [ "${#APT_PKGS[@]}" -gt 0 ]; then
            UNIQ_PKGS=$(printf "%s\n" "${APT_PKGS[@]}" | sort -u | tr '\n' ' ')
            INSTALL_CMD="DEBIAN_FRONTEND=noninteractive apt-get update && DEBIAN_FRONTEND=noninteractive apt-get install -y ${UNIQ_PKGS}"
        elif command -v dnf >/dev/null 2>&1 && [ "${#DNF_PKGS[@]}" -gt 0 ]; then
            UNIQ_PKGS=$(printf "%s\n" "${DNF_PKGS[@]}" | sort -u | tr '\n' ' ')
            INSTALL_CMD="dnf install -y ${UNIQ_PKGS}"
        elif command -v pacman >/dev/null 2>&1 && [ "${#PAC_PKGS[@]}" -gt 0 ]; then
            UNIQ_PKGS=$(printf "%s\n" "${PAC_PKGS[@]}" | sort -u | tr '\n' ' ')
            INSTALL_CMD="pacman -Sy --noconfirm --needed ${UNIQ_PKGS}"
        elif command -v zypper >/dev/null 2>&1 && [ "${#ZYP_PKGS[@]}" -gt 0 ]; then
            UNIQ_PKGS=$(printf "%s\n" "${ZYP_PKGS[@]}" | sort -u | tr '\n' ' ')
            INSTALL_CMD="zypper --non-interactive install ${UNIQ_PKGS}"
        elif command -v apk >/dev/null 2>&1 && [ "${#APK_PKGS[@]}" -gt 0 ]; then
            UNIQ_PKGS=$(printf "%s\n" "${APK_PKGS[@]}" | sort -u | tr '\n' ' ')
            INSTALL_CMD="apk add --no-cache ${UNIQ_PKGS}"
        fi

        if [ -n "$INSTALL_CMD" ] && command -v pkexec >/dev/null 2>&1; then
            if ! pkexec /bin/sh -c "$INSTALL_CMD"; then
                show_error_dialog "Automatic installation was cancelled or failed. You can also install missing components from inside SoloVoice AI if the window opens."
            fi
        else
            show_error_dialog "Could not run graphical package installer (pkexec). Please install the missing packages via your distribution's Software Center."
        fi
    fi
fi

# Ensure PipeWire-Pulse or PulseAudio user daemon is active
if command -v pactl >/dev/null 2>&1; then
    if ! pactl info >/dev/null 2>&1; then
        if command -v systemctl >/dev/null 2>&1; then
            systemctl --user start pipewire.service pipewire-pulse.service wireplumber.service >/dev/null 2>&1 || true
        fi
        if ! pactl info >/dev/null 2>&1 && command -v pulseaudio >/dev/null 2>&1; then
            pulseaudio --start >/dev/null 2>&1 || true
        fi
    fi
fi

exec "$APP_BIN" "$@"
