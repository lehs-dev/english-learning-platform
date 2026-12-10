#!/usr/bin/env python3
"""Read-only SDK/project inventory; no restore, build or secret/config dump."""
import argparse
import json
import os
from pathlib import Path
import shutil
import subprocess
import xml.etree.ElementTree as ET

SKIP = {'.git', '.agents', '.vs', 'bin', 'obj', 'node_modules', 'packages', 'TestResults'}
PROPS = {'TargetFramework', 'TargetFrameworks', 'LangVersion', 'Nullable', 'ManagePackageVersionsCentrally'}


def xml_summary(path):
    tree = ET.parse(path)
    for elem in tree.iter():
        name = elem.tag.rsplit('}', 1)[-1]
        if name in PROPS:
            print(f'  {name}: {(elem.text or "").strip()} (declared, not evaluated)')
        if name in {'PackageReference', 'PackageVersion', 'ProjectReference'}:
            key = elem.get('Include') or elem.get('Update')
            version = elem.get('Version') or elem.get('VersionOverride') or next(
                ((child.text or '').strip() for child in elem if child.tag.rsplit('}', 1)[-1] == 'Version'), '')
            if key:
                print(f'  {name}: {key} {version}'.rstrip())


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('root', nargs='?', default='.')
    root = Path(parser.parse_args().root).resolve()
    if not root.is_dir():
        parser.error('root must be an existing directory')
    print(f'Repository: {root}')
    print('Declared values can be conditional; restored assets can be stale.')
    if shutil.which('dotnet'):
        try:
            subprocess.run(['dotnet', '--list-sdks'], cwd=root, check=True, timeout=20)
            subprocess.run(['dotnet', '--version'], cwd=root, check=True, timeout=20)
        except (OSError, subprocess.SubprocessError) as exc:
            print(f'SDK discovery incomplete: {exc}')
    else:
        print('dotnet not found on PATH')
    for current, dirs, files in os.walk(root, followlinks=False):
        dirs[:] = sorted(d for d in dirs if d not in SKIP and not (Path(current)/d).is_symlink())
        for filename in sorted(files):
            path = Path(current)/filename
            if path.is_symlink():
                continue
            if filename.endswith(('.sln', '.slnx')):
                print(f'Solution: {path.relative_to(root)}')
            elif filename == 'global.json':
                print(path.relative_to(root))
                try:
                    data = json.loads(path.read_text(encoding='utf-8-sig'))
                    sdk = data.get('sdk', {})
                    print('  SDK:', {k:sdk[k] for k in ('version','rollForward','allowPrerelease') if k in sdk})
                    print('  Test runner:', data.get('test', {}).get('runner', 'not specified'))
                except (ValueError, OSError, AttributeError, TypeError) as exc:
                    print(f'  Cannot parse: {exc}')
            elif filename.endswith('.csproj') or filename in {'Directory.Build.props','Directory.Build.targets','Directory.Packages.props'}:
                print(path.relative_to(root))
                try:
                    xml_summary(path)
                except (ET.ParseError, OSError) as exc:
                    print(f'  Cannot parse: {exc}')
                assets = path.parent/'obj'/'project.assets.json'
                if filename.endswith('.csproj') and assets.is_file() and not assets.is_symlink() and not assets.parent.is_symlink():
                    try:
                        data = json.loads(assets.read_text(encoding='utf-8-sig'))
                        libs = data.get('libraries', {})
                        print('  Restored package versions (potentially stale):')
                        for name in sorted(libs):
                            if libs[name].get('type') == 'package':
                                print(f'    {name}')
                    except (ValueError, OSError, AttributeError, TypeError) as exc:
                        print(f'  Cannot parse assets: {exc}')
    print('Confirm evaluated MSBuild properties, tool manifest, package API and CI before editing.')


if __name__ == '__main__':
    main()
