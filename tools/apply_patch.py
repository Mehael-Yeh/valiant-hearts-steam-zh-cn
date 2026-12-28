"""Reconstruct the two localized resources in a new staging folder, not in the game."""
import argparse
from hashlib import file_digest
import json
from pathlib import Path
import shutil
import tempfile
from zipfile import ZipFile

BUNDLE = Path('Bundle_PC.ipk')
LOC = Path('EngineData/Localisation/localisation.loc8')


def sha256(path):
    with path.open('rb') as stream:
        return file_digest(stream, 'sha256').hexdigest()


def apply(game, package, destination):
    game, destination = game.resolve(), destination.resolve()
    if destination == game or game in destination.parents or destination.exists():
        raise ValueError('Choose a new staging directory outside the game directory.')
    with ZipFile(package) as patch:
        plan = json.loads(patch.read('plan.json'))
        for asset in (BUNDLE, LOC):
            if sha256(game / asset) != plan['source'][asset.as_posix()]:
                raise ValueError(f'Original file/version does not match: {asset}')
        with tempfile.TemporaryDirectory(dir=destination.parent, prefix='vh-patch-') as temp:
            stage = Path(temp) / 'resources'
            (stage / LOC.parent).mkdir(parents=True)
            with (game / BUNDLE).open('rb') as original, patch.open('literal.bin') as literal, (stage / BUNDLE).open('wb') as out:
                for offset, size in plan['segments']:
                    source = literal if offset is None else original
                    if offset is not None:
                        source.seek(offset)
                    while size:
                        chunk = source.read(min(size, 1024 * 1024))
                        if not chunk:
                            raise ValueError('Truncated patch segment.')
                        out.write(chunk)
                        size -= len(chunk)
                if literal.read(1):
                    raise ValueError('Unexpected extra patch data.')
            with patch.open(LOC.as_posix()) as translated, (stage / LOC).open('wb') as out:
                shutil.copyfileobj(translated, out)
            for asset in (BUNDLE, LOC):
                if sha256(stage / asset) != plan['target'][asset.as_posix()]:
                    raise ValueError(f'Reconstructed file failed verification: {asset}')
            stage.rename(destination)


if __name__ == '__main__':
    cli = argparse.ArgumentParser(description=__doc__)
    cli.add_argument('game', type=Path)
    cli.add_argument('output', type=Path)
    args = cli.parse_args()
    try:
        apply(args.game, Path(__file__).with_name('patch-data.zip'), args.output)
    except (OSError, ValueError) as exc:
        cli.exit(1, f'{exc}\n')
    print(f'Verified localized resources staged at {args.output.resolve()}')
