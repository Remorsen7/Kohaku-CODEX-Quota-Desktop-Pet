import json
from pathlib import Path
import unittest

ROOT = Path(__file__).resolve().parents[1] / 'plugin'
LOCAL_MCP = ROOT / '.mcp.json'


class PackageTests(unittest.TestCase):
    def test_runtime_can_discover_mcp_config(self):
        manifest = json.loads((ROOT / '.codex-plugin/plugin.json').read_text(encoding='utf-8-sig'))
        self.assertEqual(manifest.get('mcpServers'), './.mcp.json')

    def test_repo_ships_sanitized_mcp_template(self):
        template = json.loads((ROOT / '.mcp.json.example').read_text(encoding='utf-8-sig'))
        self.assertIn('quota_pet', template.get('mcpServers', {}))
        # 模板里不得出现本机绝对路径：命令必须是占位符，其余路径必须走 <...> 占位
        server = template['mcpServers']['quota_pet']
        self.assertRegex(server['command'], r'^<[^<>]+>$')
        self.assertIn('<', server['args'][-1])
        self.assertIn('<', server['cwd'])
        joined = json.dumps(server)
        self.assertNotRegex(joined, r'[A-Za-z]:[\\/]')
        self.assertNotRegex(joined, r'[\\/]Users[\\/]')

    @unittest.skipUnless(LOCAL_MCP.is_file(), '本机生成物：先运行 scripts/install.ps1 -PrepareOnly')
    def test_runtime_can_discover_named_server(self):
        config = json.loads(LOCAL_MCP.read_text(encoding='utf-8-sig'))
        self.assertIn('quota_pet', config.get('mcpServers', {}))
        server = config['mcpServers']['quota_pet']
        self.assertNotIn('${', json.dumps(server), 'This machine requires a concrete MCP launch path')
        self.assertTrue(Path(server['command']).is_file())
        self.assertTrue((ROOT / server['args'][-1].replace('${PLUGIN_ROOT}/', '')).is_file())


if __name__ == '__main__':
    unittest.main()
