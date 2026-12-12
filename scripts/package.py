"""按仓库结构生成两个交付包：源码 ZIP 与 Windows x64 下载 ZIP，并输出校验值。

用法（在仓库根目录）：
    powershell -File scripts/build.ps1
    python scripts/package.py
"""
from pathlib import Path
import hashlib
import zipfile

root = Path(__file__).resolve().parents[1]
version = (root / 'VERSION').read_text(encoding='utf-8').strip()
name = f'CodexQuotaPet-v{version}'
out = root / 'dist' / 'releases'
out.mkdir(parents=True, exist_ok=True)

SKIP_DIRS = {'bin', 'obj', '__pycache__', '.git', '.vs', '.vscode', 'build', 'dist', 'app', 'release'}
SKIP_SUFFIX = {'.pdb', '.pyc', '.log', '.zip', '.user', '.exe'}


def source_files():
    for p in sorted(root.rglob('*')):
        rel = p.relative_to(root)
        if not p.is_file():
            continue
        if any(part in SKIP_DIRS for part in rel.parts):
            continue
        if p.suffix.lower() in SKIP_SUFFIX:
            continue
        yield p, rel


sources = list(source_files())

source_zip = out / f'{name}-source.zip'
with zipfile.ZipFile(source_zip, 'w', zipfile.ZIP_DEFLATED, compresslevel=9) as archive:
    for p, rel in sources:
        archive.write(p, f'{name}/{rel.as_posix()}')

exe = root / 'dist' / 'app' / 'CodexQuotaPet.exe'
if not exe.is_file():
    raise SystemExit('Run scripts/build.ps1 before packaging')
win_zip = out / f'{name}-windows-x64.zip'
with zipfile.ZipFile(win_zip, 'w', zipfile.ZIP_DEFLATED, compresslevel=6) as archive:
    archive.write(exe, f'{name}/CodexQuotaPet.exe')
    archive.write(root / 'docs' / 'USAGE.md', f'{name}/使用说明.md')
    for p, rel in sources:
        if rel.parts[0] == 'licenses':
            archive.write(p, f'{name}/{rel.as_posix()}')

lines = []
for p in (source_zip, win_zip):
    digest = hashlib.file_digest(p.open('rb'), 'sha256').hexdigest()
    lines.append(f'{digest}  {p.name}')
    print(f'{p.name}: {p.stat().st_size:,} bytes')
(out / f'SHA256SUMS-v{version}.txt').write_text('\n'.join(lines) + '\n', encoding='utf-8')
