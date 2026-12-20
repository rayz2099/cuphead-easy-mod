#!/usr/bin/env bash
set -euo pipefail

# 标准 bash：Mac 本地执行，完成构建、同步源码与贴图到 lewis、部署 DLL/assets 并注册 cuphead-mod 软链。
SCRIPT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
PROJECT_DIR="$(cd "${SCRIPT_DIR}/.." && pwd)"
DOTNET_BIN="/Users/linran/.dotnet/dotnet"
REMOTE_HOST="lewis"
REMOTE_PLUGIN_DIR="/data1/SteamLibrary/steamapps/common/Cuphead/BepInEx/plugins/CupheadEasyMod"
REMOTE_PROJECT_DIR="workspace/game/cuphead-easy-mod"
DLL_PATH="${PROJECT_DIR}/bin/Release/net35/CupheadEasyMod.dll"

cd "${PROJECT_DIR}"
DOTNET_ROOT="/Users/linran/.dotnet" "${DOTNET_BIN}" build -c Release --nologo

if [[ ! -f "${DLL_PATH}" ]]; then
  echo "ERROR: build output not found: ${DLL_PATH}" >&2
  exit 1
fi

ssh -o BatchMode=yes "${REMOTE_HOST}" "mkdir -p '${REMOTE_PLUGIN_DIR}/assets' ~/'${REMOTE_PROJECT_DIR}' ~/.local/bin"
rsync -avz "${DLL_PATH}" "${REMOTE_HOST}:${REMOTE_PLUGIN_DIR}/CupheadEasyMod.dll"
rsync -avz --delete --include='*.png' --exclude='*' "${PROJECT_DIR}/assets/" "${REMOTE_HOST}:${REMOTE_PLUGIN_DIR}/assets/"
rsync -avz --delete \
  --exclude 'bin/' \
  --exclude 'obj/' \
  --exclude 'libs/' \
  --exclude '.vs/' \
  --exclude '.git/' \
  --exclude '.local/' \
  --exclude '.nuget/' \
  --exclude 'assets/raw/' \
  "${PROJECT_DIR}/" "${REMOTE_HOST}:~/${REMOTE_PROJECT_DIR}/"
ssh -o BatchMode=yes "${REMOTE_HOST}" "chmod +x ~/'${REMOTE_PROJECT_DIR}/scripts/cuphead-mod' && ln -sfn \$HOME/'${REMOTE_PROJECT_DIR}/scripts/cuphead-mod' ~/.local/bin/cuphead-mod"

echo "DEPLOYED DLL:    ${REMOTE_HOST}:${REMOTE_PLUGIN_DIR}/CupheadEasyMod.dll"
echo "DEPLOYED ASSETS: ${REMOTE_HOST}:${REMOTE_PLUGIN_DIR}/assets/"
echo "SYNCED SRC:      ${REMOTE_HOST}:~/${REMOTE_PROJECT_DIR}/"
echo "LINKED CLI:      ${REMOTE_HOST}:~/.local/bin/cuphead-mod -> ~/${REMOTE_PROJECT_DIR}/scripts/cuphead-mod"
