#!/usr/bin/env bash
# Runs smoke.sh from Git Bash on Windows.
# curl.exe re-encodes command-line arguments, which corrupts Vietnamese text in request bodies,
# so this wrapper sends every -d body through stdin instead.
# Usage: scripts/smoke-windows.sh [base-url]
curl() {
  local args=() data='' has_data=''
  while [ $# -gt 0 ]; do
    if [ "$1" = -d ]; then data="$2"; has_data=1; shift 2
    else args+=("$1"); shift; fi
  done
  if [ -n "$has_data" ]; then printf '%s' "$data" | command curl "${args[@]}" --data-binary @-
  else command curl "${args[@]}"; fi
}
export -f curl
exec bash "$(dirname "$0")/smoke.sh" "$@"
