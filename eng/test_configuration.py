"""验证配置检查器能拒绝反例，临时目录内只使用虚构值。"""
import tempfile
import unittest
from pathlib import Path
from unittest.mock import patch

import check_configuration as checker


class ConfigurationChecks(unittest.TestCase):
    def test_invalid_configuration(self):
        with tempfile.TemporaryDirectory() as folder:
            root = Path(folder)
            (root / "docs").mkdir()
            (root / "src").mkdir()
            (root / "docs/04-配置说明.md").write_text("", encoding="utf8")
            (root / "src/Example.cs").write_text('var mode = "GetPostOnly";', encoding="utf8")
            (root / "src/appsettings.json").write_text("""
{
  "Api": {
    // 请求方法。默认 Rest，重启生效。
    "HttpMethodMode": "Rest"
  },
  // 密码。默认留空。
  "Password": "probe-value"
}
""", encoding="utf8")
            with patch.object(checker, "ROOT", root):
                messages = list(checker.check())
            for rule in ("AP025", "AP026", "AP027", "AP029", "AP030", "AP031"):
                self.assertTrue(any(rule in line for line in messages), rule)
            self.assertNotIn("probe-value", "\n".join(messages))


if __name__ == "__main__":
    unittest.main()
