#!/bin/bash
# Push the working tree to the build VM and run the Windows tests or the ISO build there, in the background of the VM.
# Usage: NODE=root@host build-remote.sh test|iso
# The Windows media must be extracted in C:\work\iso. The ISO is written to C:\work\ws\tiny10.iso.
set -Eeuo pipefail
HERE=$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)
JOB=${1:-}
case "$JOB" in
  test) COMMAND='test tests\Tiny10Builder.Core.Tests -c Release --nologo' ;;
  iso) COMMAND='run --project src\Tiny10Builder.Cli -c Release -- build --recipe docs\recipe.proxmox-core.json --iso C:\work\iso --workspace C:\work\ws --verbose' ;;
  *) echo "usage: $0 test|iso" >&2; exit 2 ;;
esac
guest() { TIMEOUT=170 bash "$HERE/buildhost.sh" run "$1"; }

guest 'if (Get-CimInstance Win32_Process | Where-Object { $_.CommandLine -like "*C:\work\job-*.cmd*" }) { throw "A build or test is already running on the VM" }; $global:LASTEXITCODE = 0'
bash "$HERE/buildhost.sh" push
if [ "$JOB" = iso ]; then
  guest 'if (-not (Test-Path C:\work\iso\sources\install.wim)) { throw "C:\work\iso has no Windows media" }
if (@(Get-WindowsImage -Mounted).Count -gt 0) { throw "An image is still mounted on the VM" }
Get-ChildItem C:\work\ws -Directory -Filter "tiny11-*" -ErrorAction SilentlyContinue | ForEach-Object { cmd /c rd /s /q $_.FullName }
Remove-Item C:\work\ws\tiny10.iso, C:\work\ws\report.json -ErrorAction SilentlyContinue; $global:LASTEXITCODE = 0'
fi
guest "Remove-Item C:\\work\\job-$JOB.exit -ErrorAction SilentlyContinue
Set-Content C:\\work\\job-$JOB.cmd @'
set TEMP=C:\\work\\tmp
set TMP=C:\\work\\tmp
cd /d C:\\work\\tiny10
\"C:\\Program Files\\dotnet\\dotnet.exe\" $COMMAND > C:\\work\\job-$JOB.log 2>&1
>C:\\work\\job-$JOB.exit echo %ERRORLEVEL%
'@
\$started = ([wmiclass]'Win32_Process').Create('cmd.exe /c C:\\work\\job-$JOB.cmd').ReturnValue
\$global:LASTEXITCODE = \$started"

echo "Running '$JOB' on the build VM"
for _ in $(seq 1 180); do
  sleep 30
  STATUS=$(guest "if (Test-Path C:\\work\\job-$JOB.exit) { 'exit=' + (Get-Content C:\\work\\job-$JOB.exit) } else { Get-Content C:\\work\\job-$JOB.log -Tail 1 }; \$global:LASTEXITCODE = 0" 2>/dev/null) || STATUS='VM is busy'
  case "$STATUS" in
    exit=*) break ;;
    *) printf '%s %.150s\n' "$(date +%H:%M:%S)" "$STATUS" ;;
  esac
done
guest "Select-String -Path C:\\work\\job-$JOB.log -Pattern '^\\s+Failed ' | ForEach-Object { \$_.Line.Trim() }; Get-Content C:\\work\\job-$JOB.log -Tail 4; \$global:LASTEXITCODE = 0"
case "$STATUS" in exit=0*) ;; *) echo "'$JOB' failed or timed out; log: C:\\work\\job-$JOB.log on the build VM" >&2; exit 1 ;; esac
