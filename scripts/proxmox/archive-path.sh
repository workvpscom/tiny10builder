#!/bin/bash
# Print the archive that backup.sh created. Usage: archive-path.sh <release-dir>
set -Eeuo pipefail
[ $# -eq 1 ] || { echo "usage: archive-path.sh <release-dir>" >&2; exit 2; }
cat "$1"/backup-*/archive.path
