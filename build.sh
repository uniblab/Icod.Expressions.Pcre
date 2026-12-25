#!/usr/bin/env sh
set -eu

cd "$(dirname "$0")"
pwsh -NoLogo -NoProfile -File ./build.ps1 -Section "${1-all}"
