#!/bin/bash
# shellcheck source-path=SCRIPTDIR
# Dry runs of Taskfile.yaml: VERSION and the VMIDs must reach every node command.
set -Eeuo pipefail
# shellcheck source=helpers.sh
. "$(dirname "$0")/helpers.sh"
export NODE=root@pve.example REMOTE=remote:templates
R=/root/tiny10-release/v9
A=$R/vzdump-qemu-windows-10-tiny.vma.zst
dry() { run task -v -y -n -d "$SCRIPTS/../.." "$@"; }

new_case taskfile-step-1
dry vm:create VERSION=v9 SOURCE_VMID=9298
assert_rc 0; assert_out 'boot-source.sh 9298 local:iso/tiny10-core-proxmox-win10-v9.iso'

new_case taskfile-step-2
dry release:finish VERSION=v9 PREVIOUS=v3 ACCEPT_VMID=9299
assert_rc 0
assert_out "seal.sh 9210 $R$"
assert_out "archive-path.sh $R)\" $A$"
assert_out "accept.sh $A 9299 tiny10-accept $R$"
assert_out "publish.sh $A v3 /var/lib/vz/dump "

new_case taskfile-clean
dry clean VERSION=v9
assert_rc 0; assert_out "clean-release.sh $R /var/lib/vz/dump 9210:tiny10-src 9211:tiny10-accept"

new_case taskfile-version-is-required
for t in build vm:create vm:seal dump:compress vm:accept clean; do dry "$t"; assert_rc_nonzero; done

new_case taskfile-rejects-unsafe-versions
for v in '' '../x' 'v4; echo PWNED' 'v4 x'; do
  for t in release:build build vm:create vm:seal dump:compress vm:accept clean; do dry "$t" VERSION="$v"; assert_rc_nonzero; done
  dry dump:publish VERSION=v9 PREVIOUS="$v"; assert_rc_nonzero
  dry release:finish VERSION="$v" PREVIOUS=v3; assert_rc_nonzero
done

summary test_taskfile
