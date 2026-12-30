"""check_acceptance.py: which acceptance results pass, fail or only warn."""
import copy
import pathlib
import sys
import unittest

sys.path.insert(0, str(pathlib.Path(__file__).resolve().parents[1]))
from check_acceptance import evaluate

GOOD = {
    'OwnCredential': {'Success': True}, 'WrongCredential': {'Success': False, 'Win32Error': 1326},
    'VioScsi': {'State': 'Running'}, 'AppliedState': {'result': 'Applied', 'access_ready': True},
    'RDPForcedByPolicy': True, 'RDPListener': [{'LocalPort': 3389}],
    'RDPCertificateBinding': {'UserAuthenticationRequired': 1}, 'LockoutThreshold': 'Never',
    'CleanupLeftovers': {'Passed': True}, 'EdgeProbe': {'Exists': True, 'Passed': True},
}


class EvaluateTests(unittest.TestCase):
    def result(self, **changes):
        return evaluate({**copy.deepcopy(GOOD), **changes})

    def test_good_result_passes(self):
        self.assertEqual(self.result(), ([], []))

    def test_each_requirement_can_fail(self):
        for key in GOOD:
            with self.subTest(key):
                failures, _ = self.result(**{key: None})
                self.assertEqual(len(failures), 1)

    def test_edge_probe_failure_is_only_a_warning(self):
        failures, warnings = self.result(EdgeProbe={'Exists': True, 'Passed': False, 'ExitCode': 1002})
        self.assertEqual(failures, [])
        self.assertEqual(len(warnings), 1)


if __name__ == '__main__':
    unittest.main()
