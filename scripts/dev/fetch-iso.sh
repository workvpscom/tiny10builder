#!/bin/bash
# Copy C:\work\ws\tiny10.iso from the build VM to the ISO storage of the node and check its SHA-256.
# Usage: NODE=root@host fetch-iso.sh <version>
set -Eeuo pipefail
NODE=${NODE:?set NODE in .env.local, e.g. NODE=root@pve.example}
HERE=$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)
VERSION=${1:?usage: fetch-iso.sh <version>}
case "$VERSION" in *[!A-Za-z0-9.-]*) echo "invalid version '$VERSION'" >&2; exit 2 ;; esac
HOST=${NODE#*@}
PORT=18099
TOKEN=$(openssl rand -hex 16)
ISO=/var/lib/vz/template/iso/tiny10-core-proxmox-win10-$VERSION.iso
UNVERIFIED=$ISO.unverified
RECEIVER=/root/tiny10-receive.py
node() { ssh -o BatchMode=yes "$NODE" "$@"; }

guest() { TIMEOUT=170 bash "$HERE/buildhost.sh" run "$1"; }

node "[ ! -e $ISO ] || { echo '$ISO already exists' >&2; exit 1; }"
EXPECTED=$(guest '(Get-FileHash C:\work\ws\tiny10.iso -ErrorAction Stop).Hash.ToLower(); $global:LASTEXITCODE = 0' | tr -d '[:space:]')
[ "${#EXPECTED}" -eq 64 ] || { echo "cannot read the SHA-256 of the ISO on the build VM" >&2; exit 1; }
scp -q -o BatchMode=yes "$HERE/../proxmox/receive_file.py" "$NODE:$RECEIVER"
trap 'node "rm -f $RECEIVER $UNVERIFIED $UNVERIFIED.partial; pkill -f $TOKEN" || true' EXIT
node "nohup timeout 900 python3 $RECEIVER $HOST $PORT $TOKEN $UNVERIFIED >/dev/null 2>&1 </dev/null &"
sleep 2
node "ss -Hltn 'sport = :$PORT' | grep -q ." || { echo "the receiver did not start; NODE must contain the LAN address of the node" >&2; exit 1; }
# The guest agent can stop answering during the transfer, so the VM uploads in the background and the node waits.
guest "\$global:LASTEXITCODE = ([wmiclass]'Win32_Process').Create('curl.exe -sSf -T C:\\work\\ws\\tiny10.iso http://$HOST:$PORT/$TOKEN').ReturnValue"
node "for _ in \$(seq 1 180); do [ ! -e $UNVERIFIED ] || exit 0; sleep 5; done; echo 'the ISO did not arrive' >&2; exit 1"
ACTUAL=$(node "sha256sum $UNVERIFIED | cut -d' ' -f1")
[ "$EXPECTED" = "$ACTUAL" ] || { echo "SHA-256 mismatch; the copy was deleted" >&2; exit 1; }
node "mv -n $UNVERIFIED $ISO"
echo "$ACTUAL  $ISO"
