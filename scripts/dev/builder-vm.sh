#!/bin/bash
# Start or stop the Windows build VM 9200. Usage: NODE=root@host builder-vm.sh start|stop
set -Eeuo pipefail
NODE=${NODE:?set NODE in .env.local, e.g. NODE=root@pve.example}
VMID=9200
case "${1:-}" in
  start)
    ssh -o BatchMode=yes "$NODE" "[ \"\$(qm status $VMID)\" = 'status: running' ] || qm start $VMID
      ready=0
      for _ in \$(seq 1 60); do
        if timeout 8 qm agent $VMID ping >/dev/null 2>&1; then ready=\$((ready + 1)); else ready=0; fi
        [ \$ready -lt 6 ] || { echo 'VM $VMID is ready'; exit 0; }
        sleep 5
      done
      echo 'VM $VMID has no guest agent' >&2; exit 1"
    ;;
  stop) ssh -o BatchMode=yes "$NODE" "qm shutdown $VMID --timeout 180 && qm status $VMID" ;;
  *) echo "usage: $0 start|stop" >&2; exit 2 ;;
esac
