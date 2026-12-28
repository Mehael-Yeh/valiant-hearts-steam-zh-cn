"""Pack the two files from a game already updated by the EXE."""
from hashlib import file_digest
from pathlib import Path
import sys
from zipfile import ZipFile, ZIP_DEFLATED

NAMES = ('Bundle_PC.ipk', 'EngineData/Localisation/localisation.loc8')
game, out = map(Path, sys.argv[1:])
with ZipFile(Path(__file__).with_name('patch-data.zip')) as data:
    expected = data.read('plan.txt').decode().splitlines()[1].split()
for name, digest in zip(NAMES, expected, strict=True):
    with (game / name).open('rb') as src:
        if file_digest(src, 'sha256').hexdigest() != digest:
            sys.exit(f'Run the current patch before packing: {name}')
with ZipFile(out, 'x', ZIP_DEFLATED, compresslevel=1) as archive:
    for name in NAMES:
        archive.write(game / name, name)
with ZipFile(out) as archive:
    assert archive.namelist() == list(NAMES)
    for name, digest in zip(NAMES, expected, strict=True):
        with archive.open(name) as src:
            if file_digest(src, 'sha256').hexdigest() != digest:
                sys.exit(f'Archive verification failed: {name}')
