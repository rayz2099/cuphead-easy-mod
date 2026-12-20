#!/usr/bin/env bash
set -euo pipefail

# 标准 bash：构建 Release 并打包 Windows 与 Linux/Proton 两个开箱即用的发布包。
SCRIPT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
PROJECT_DIR="$(cd "${SCRIPT_DIR}/.." && pwd)"
CSPROJ="${PROJECT_DIR}/CupheadEasyMod.csproj"

VERSION_ARG="${1:-}"
if [[ -n "${VERSION_ARG}" ]]; then
  VERSION="${VERSION_ARG}"
else
  RAW_VER="$(grep -m1 '<Version>' "${CSPROJ}" | sed -E 's/.*<Version>([^<]+)<\/Version>.*/\1/')"
  VERSION="v${RAW_VER}"
fi

if command -v dotnet >/dev/null 2>&1; then
  DOTNET_BIN="$(command -v dotnet)"
else
  DOTNET_BIN="/Users/linran/.dotnet/dotnet"
  export DOTNET_ROOT="/Users/linran/.dotnet"
fi

if [[ ! -x "${DOTNET_BIN}" ]]; then
  echo "ERROR: dotnet SDK not found (${DOTNET_BIN})" >&2
  exit 1
fi

cd "${PROJECT_DIR}"
BUILD_ARGS=(-c Release --nologo)
if [[ "${USE_GAME_STUBS:-false}" == "true" ]]; then
  BUILD_ARGS+=("-p:UseGameStubs=true")
fi
"${DOTNET_BIN}" build "${CSPROJ}" "${BUILD_ARGS[@]}"

DLL_PATH="${PROJECT_DIR}/bin/Release/net35/CupheadEasyMod.dll"
ASSET_DIR="${PROJECT_DIR}/assets"
if [[ ! -f "${DLL_PATH}" ]]; then
  echo "ERROR: missing build output: ${DLL_PATH}" >&2
  exit 1
fi

for png in kitty_head.png kitty_paw.png kitty_ex.png kitty_heart.png; do
  if [[ ! -f "${ASSET_DIR}/${png}" ]]; then
    echo "ERROR: missing sprite asset: ${ASSET_DIR}/${png}" >&2
    exit 1
  fi
done

DIST_DIR="${PROJECT_DIR}/dist"
STAGE_ROOT="${DIST_DIR}/stage"
rm -rf "${DIST_DIR}"
mkdir -p "${STAGE_ROOT}"

# ---------- 1. Windows Package ----------
WIN_NAME="CupheadEasyMod-${VERSION}-windows"
WIN_STAGE="${STAGE_ROOT}/${WIN_NAME}"
WIN_MOD_DIR="${WIN_STAGE}/BepInEx/plugins/CupheadEasyMod"
mkdir -p "${WIN_MOD_DIR}/assets"
cp "${DLL_PATH}" "${WIN_MOD_DIR}/CupheadEasyMod.dll"
cp "${ASSET_DIR}"/*.png "${WIN_MOD_DIR}/assets/"

cat > "${WIN_STAGE}/install-windows.bat" <<'BAT'
@echo off
chcp 65001 >nul
setlocal enabledelayedexpansion

echo === CupheadEasyMod Windows Installer ===
set "SCRIPT_DIR=%~dp0"
set "GAME_DIR="

for %%P in (
  "C:\Program Files (x86)\Steam\steamapps\common\Cuphead"
  "C:\Program Files\Steam\steamapps\common\Cuphead"
  "D:\SteamLibrary\steamapps\common\Cuphead"
  "E:\SteamLibrary\steamapps\common\Cuphead"
) do (
  if exist "%%~P\Cuphead.exe" (
    set "GAME_DIR=%%~P"
    goto :found
  )
)

:ask
set /p "GAME_DIR=Enter your Cuphead folder path (contains Cuphead.exe): "
set "GAME_DIR=%GAME_DIR:"=%"
if not exist "%GAME_DIR%\Cuphead.exe" (
  echo [ERROR] Cuphead.exe not found in: %GAME_DIR%
  goto :ask
)

:found
echo Found Cuphead at: %GAME_DIR%
if not exist "%GAME_DIR%\winhttp.dll" (
  echo [WARNING] winhttp.dll not found next to Cuphead.exe.
  echo Please install BepInEx 5 (win_x64) first:
  echo   https://github.com/BepInEx/BepInEx/releases
)

xcopy /E /I /Y "%SCRIPT_DIR%BepInEx\plugins\CupheadEasyMod" "%GAME_DIR%\BepInEx\plugins\CupheadEasyMod" >nul
echo.
echo [DONE] Installed to: %GAME_DIR%\BepInEx\plugins\CupheadEasyMod
echo Launch Cuphead and equip the default Peashooter!
pause
BAT

cat > "${WIN_STAGE}/README-INSTALL.txt" <<EOF
CupheadEasyMod ${VERSION} - Windows Installation
================================================

1. Install BepInEx 5 (win_x64) into your Cuphead folder (where Cuphead.exe lives):
   https://github.com/BepInEx/BepInEx/releases
   Ensure winhttp.dll and doorstop_config.ini sit right next to Cuphead.exe.

2. Install this mod (choose either method):
   - Easy: Double-click install-windows.bat
   - Manual: Copy the "BepInEx" folder into your Cuphead folder and merge.

3. Launch Cuphead and equip the default Peashooter!
   - Toggle Menu: L3+R3 (or LB+RB+Select), keyboard ~ / F8
   - Combat: X = Kitty shots (20 hits = +1 HP), B (1-4 cards) = 8 Golden Kitties, B (5 cards) = Mega Laser

Docs: https://github.com/rayz2099/cuphead-easy-mod
EOF

(cd "${STAGE_ROOT}" && zip -rq "${DIST_DIR}/${WIN_NAME}.zip" "${WIN_NAME}")

# ---------- 2. Linux / Steam Proton Package ----------
LNX_NAME="CupheadEasyMod-${VERSION}-linux-proton"
LNX_STAGE="${STAGE_ROOT}/${LNX_NAME}"
LNX_MOD_DIR="${LNX_STAGE}/BepInEx/plugins/CupheadEasyMod"
mkdir -p "${LNX_MOD_DIR}/assets" "${LNX_STAGE}/bin"
cp "${DLL_PATH}" "${LNX_MOD_DIR}/CupheadEasyMod.dll"
cp "${ASSET_DIR}"/*.png "${LNX_MOD_DIR}/assets/"
cp "${PROJECT_DIR}/scripts/cuphead-mod" "${LNX_STAGE}/bin/cuphead-mod"
chmod +x "${LNX_STAGE}/bin/cuphead-mod"

cat > "${LNX_STAGE}/install-linux.sh" <<'SH'
#!/usr/bin/env bash
set -euo pipefail

# 自动探测 Linux / Steam Deck (Proton) 上的 Cuphead 安装目录并部署 Mod 与 cuphead-mod CLI。
SCRIPT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"

find_cuphead_dir() {
  local candidates=(
    "${HOME}/.local/share/Steam"
    "${HOME}/.steam/steam"
    "${HOME}/.var/app/com.valvesoftware.Steam/.local/share/Steam"
  )

  for root in "${candidates[@]}"; do
    if [[ -f "${root}/steamapps/common/Cuphead/Cuphead.exe" ]]; then
      echo "${root}/steamapps/common/Cuphead"
      return 0
    fi
    local vdf="${root}/steamapps/libraryfolders.vdf"
    if [[ -f "${vdf}" ]]; then
      while IFS= read -r lib_path; do
        if [[ -f "${lib_path}/steamapps/common/Cuphead/Cuphead.exe" ]]; then
          echo "${lib_path}/steamapps/common/Cuphead"
          return 0
        fi
      done < <(grep -E '"path"' "${vdf}" | sed -E 's/.*"path"[[:space:]]+"([^"]+)".*/\1/')
    fi
  done
  return 1
}

GAME_DIR="${1:-}"
if [[ -z "${GAME_DIR}" ]]; then
  if GAME_DIR="$(find_cuphead_dir)"; then
    echo "Detected Cuphead: ${GAME_DIR}"
  else
    read -r -p "Enter Cuphead folder path (contains Cuphead.exe): " GAME_DIR
  fi
fi

if [[ ! -f "${GAME_DIR}/Cuphead.exe" ]]; then
  echo "ERROR: Cuphead.exe not found in: ${GAME_DIR}" >&2
  exit 1
fi

if [[ ! -f "${GAME_DIR}/winhttp.dll" ]]; then
  echo "WARNING: winhttp.dll not found next to Cuphead.exe."
  echo "Please extract BepInEx_win_x64_5.4.x.zip (NOT linux build!) into:"
  echo "  ${GAME_DIR}"
  echo "Download: https://github.com/BepInEx/BepInEx/releases"
fi

TARGET_DIR="${GAME_DIR}/BepInEx/plugins/CupheadEasyMod"
mkdir -p "${TARGET_DIR}"
cp -rf "${SCRIPT_DIR}/BepInEx/plugins/CupheadEasyMod/." "${TARGET_DIR}/"

# 安装并自动对齐 cuphead-mod CLI 的游戏路径
mkdir -p "${HOME}/.local/bin"
CLI_DEST="${HOME}/.local/bin/cuphead-mod"
cp -f "${SCRIPT_DIR}/bin/cuphead-mod" "${CLI_DEST}"
python3 - "${CLI_DEST}" "${GAME_DIR}" <<'PY'
import sys
cli_path, game_dir = sys.argv[1:3]
with open(cli_path, "r", encoding="utf-8") as f:
    text = f.read()
old_base = "/data1/SteamLibrary/steamapps/common/Cuphead"
text = text.replace(old_base, game_dir.rstrip("/"))
with open(cli_path, "w", encoding="utf-8") as f:
    f.write(text)
PY
chmod +x "${CLI_DEST}"

echo ""
echo "[DONE] Mod installed to: ${TARGET_DIR}"
echo "[DONE] CLI installed to: ${CLI_DEST}"
echo ""
echo "IMPORTANT - Set this Steam Launch Option for Cuphead (Properties -> Launch Options):"
echo '  WINEDLLOVERRIDES="winhttp=n,b" %command%'
SH
chmod +x "${LNX_STAGE}/install-linux.sh"

cat > "${LNX_STAGE}/README-INSTALL.txt" <<EOF
CupheadEasyMod ${VERSION} - Linux / Steam Deck (Proton) Installation
===================================================================

1. Extract BepInEx_win_x64_5.4.x.zip (MUST be win_x64, NOT linux build!)
   into your Cuphead folder (where Cuphead.exe lives):
   https://github.com/BepInEx/BepInEx/releases

2. Add this Steam Launch Option (Right-click Cuphead -> Properties -> Launch Options):
   WINEDLLOVERRIDES="winhttp=n,b" %command%

3. Install this mod (choose either method):
   - Easy: bash install-linux.sh
   - Manual: Copy "BepInEx/plugins/CupheadEasyMod" into your Cuphead folder.

4. Launch Cuphead and equip the default Peashooter!
   - Toggle Menu: L3+R3 (or LB+RB+Select), keyboard ~ / F8
   - CLI (hot-reload): cuphead-mod status | dmg 2.0 | speed 0.85 | kitty on|off
   - Combat: X = Kitty shots (20 hits = +1 HP), B (1-4 cards) = 8 Golden Kitties, B (5 cards) = Mega Laser

Docs: https://github.com/rayz2099/cuphead-easy-mod
EOF

(cd "${STAGE_ROOT}" && zip -rq "${DIST_DIR}/${LNX_NAME}.zip" "${LNX_NAME}")

rm -rf "${STAGE_ROOT}"

# ---------- 3. SHA256 Checksums ----------
if command -v sha256sum >/dev/null 2>&1; then
  (cd "${DIST_DIR}" && sha256sum "${WIN_NAME}.zip" "${LNX_NAME}.zip" > SHA256SUMS.txt)
else
  (cd "${DIST_DIR}" && shasum -a 256 "${WIN_NAME}.zip" "${LNX_NAME}.zip" > SHA256SUMS.txt)
fi

ls -lh "${DIST_DIR}"
cat "${DIST_DIR}/SHA256SUMS.txt"
