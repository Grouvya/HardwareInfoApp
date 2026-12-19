import json
import tempfile
import unittest
from pathlib import Path

import hardware_info


class HardwareInfoTests(unittest.TestCase):
    def test_collection_and_report(self):
        with tempfile.TemporaryDirectory() as directory:
            root = Path(directory)
            for name in ("proc", "sys/class/drm/card0/device", "sys/class/net/eth0", "etc"):
                (root / name).mkdir(parents=True)
            (root / "proc/cpuinfo").write_text("model name : Test CPU\n", encoding="utf-8")
            (root / "proc/meminfo").write_text("MemTotal: 1024 kB\nMemAvailable: 256 kB\n", encoding="utf-8")
            (root / "etc/os-release").write_text('PRETTY_NAME="Test Linux"\n', encoding="utf-8")
            (root / "sys/class/drm/card0/device/vendor").write_text("0x1234", encoding="utf-8")
            (root / "sys/class/net/eth0/operstate").write_text("up", encoding="utf-8")
            result = hardware_info.collect(root / "proc", root / "sys", root / "etc", root)
            self.assertEqual(result["System"]["Operating system"], "Test Linux")
            self.assertEqual(result["Processor"]["Model"], "Test CPU")
            self.assertEqual(result["Memory"]["Used"], "768.0 KiB")
            self.assertIn("0x1234", result["Graphics"]["Devices"])
            self.assertEqual(result["Network"]["Interfaces"], "eth0: up")
            self.assertIn("Test CPU", hardware_info.format_text(result))
            self.assertEqual(json.loads(json.dumps(result)), result)

    def test_missing_sources_are_reported(self):
        with tempfile.TemporaryDirectory() as directory:
            root = Path(directory)
            result = hardware_info.collect(root, root, root, root / "missing")
            self.assertEqual(result["Memory"]["Total"], "Unavailable")
            self.assertEqual(result["Storage"]["Root filesystem free"], "Unavailable")
            self.assertEqual(result["Graphics"]["Devices"], "Unavailable")


if __name__ == "__main__":
    unittest.main()
