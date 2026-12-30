"""Decide whether the output of acceptance-body.ps1 passes. Usage: check_acceptance.py <qm-guest-exec.json>"""
import json
import sys


def evaluate(result):
    """Return (failures, warnings) as lists of messages for one acceptance result."""
    def section(name):
        return result.get(name) or {}

    checks = {
        'administrator password is accepted': section('OwnCredential').get('Success') is True,
        'wrong password is rejected with 1326': section('WrongCredential').get('Win32Error') == 1326,
        'vioscsi is running': section('VioScsi').get('State') == 'Running',
        'cloud-init state is applied and access is ready':
            section('AppliedState').get('result') == 'Applied' and section('AppliedState').get('access_ready') is True,
        'Remote Desktop is forced by policy': result.get('RDPForcedByPolicy') is True,
        'TCP 3389 is listening': bool(result.get('RDPListener')),
        'NLA is required': section('RDPCertificateBinding').get('UserAuthenticationRequired') == 1,
        'account lockout is off': result.get('LockoutThreshold') == 'Never',
        'no removed component is left': section('CleanupLeftovers').get('Passed') is True,
        'Edge is installed': section('EdgeProbe').get('Exists') is True,
    }
    failures = [name for name, passed in checks.items() if not passed]
    warnings = []
    if section('EdgeProbe').get('Exists') and not section('EdgeProbe').get('Passed'):
        warnings.append('Edge headless probe failed as SYSTEM; open Edge in an Administrator session')
    return failures, warnings


def main(path):
    with open(path, encoding='utf-8') as stream:
        output = json.load(stream).get('out-data', '')
    lines = [line for line in output.splitlines() if line.startswith('{')]
    if not lines:
        print('FAIL no acceptance result')
        return 1
    failures, warnings = evaluate(json.loads(lines[-1]))
    for message in warnings:
        print('WARN', message)
    for message in failures:
        print('FAIL', message)
    if not failures:
        print('ACCEPTANCE_PASS')
    return 1 if failures else 0


if __name__ == '__main__':
    sys.exit(main(sys.argv[1]))
