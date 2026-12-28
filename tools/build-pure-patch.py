"""Create and verify a small resource-only patch from the captured local files."""
import importlib.util
import json
import mmap
from pathlib import Path
import sys
import tempfile
from zipfile import ZIP_DEFLATED, ZipFile

from apply_patch import BUNDLE, LOC, apply, sha256

here = Path(__file__).resolve().parent
spec = importlib.util.spec_from_file_location('compare_ipk', here / 'compare-ipk.py')
compare_ipk = importlib.util.module_from_spec(spec)
spec.loader.exec_module(compare_ipk)
fonts = {'cache/itf_cooked/pc/enginedata/misc/fonts/' + stem + suffix
         for stem in ('font02', 'uplayfont', 'uplayfontbold')
         for suffix in ('.tfn.ckd', '_0.tga.ckd')}


def make_data(original, patched, capture, path):
    version = {}
    for label, directory in [('source', original), ('target', patched)]:
        baseline = {row['Path'].replace('\\', '/'): row['SHA256'].lower() for row in
                    json.loads((capture / ('before.json' if label == 'source' else 'after.json')).read_text('utf-8-sig'))}
        version[label] = {f.as_posix(): sha256(directory / f) for f in (BUNDLE, LOC)}
        if any(baseline[name] != digest for name, digest in version[label].items()):
            raise ValueError(f'{label} file differs from the sandbox capture')
    with (original / BUNDLE).open('rb') as src, (patched / BUNDLE).open('rb') as dst:
        with mmap.mmap(src.fileno(), 0, access=mmap.ACCESS_READ) as a, mmap.mmap(dst.fileno(), 0, access=mmap.ACCESS_READ) as b:
            old, new, changes = compare_ipk.compare(a, b)
            if set(changes) != {('changed', name) for name in fonts}:
                raise ValueError('Unexpected IPK payload changes')
            unchanged = sorted((start, length, old[name][0]) for name, (start, length, _) in new.items() if name not in fonts and length)
            segments = []
            cursor = 0
            with ZipFile(path, 'w', ZIP_DEFLATED) as data:
                with data.open('literal.bin', 'w') as literal:
                    for start, length, offset in unchanged:
                        if start < cursor:
                            raise ValueError('Overlapping IPK payload ranges')
                        if start > cursor:
                            literal.write(b[cursor:start])
                            segments.append([None, start-cursor])
                        if segments and segments[-1][0] is not None and sum(segments[-1]) == offset:
                            segments[-1][1] += length
                        else:
                            segments.append([offset, length])
                        cursor = start + length
                    if cursor < len(b):
                        literal.write(b[cursor:])
                        segments.append([None, len(b)-cursor])
                data.writestr('plan.json', json.dumps({**version, 'segments': segments}, separators=(',', ':')))
                data.write(patched / LOC, LOC.as_posix())
    return version


original, capture, out = map(Path, sys.argv[1:])
if out.exists():
    raise FileExistsError(out)
with tempfile.TemporaryDirectory(dir=out.parent, prefix='vh-build-') as temp:
    temp = Path(temp)
    data = temp / 'patch-data.zip'
    version = make_data(original, capture / 'resources', capture, data)
    apply(original, data, temp / 'verified')
    with ZipFile(out, 'x', ZIP_DEFLATED) as deliverable:
        deliverable.write(here / 'apply_patch.py', 'apply_patch.py')
        deliverable.write(here / 'patch-readme.txt', 'README.txt')
        deliverable.write(data, 'patch-data.zip', compress_type=0)
    print(json.dumps({'package_bytes': out.stat().st_size, **version}, indent=2))
