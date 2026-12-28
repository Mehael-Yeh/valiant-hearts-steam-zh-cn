"""Compare UbiArt IPK v7 payloads by path without extracting or executing them."""
import mmap
from pathlib import Path
from struct import unpack_from
import sys


def entries(data):
    magic, version, _, base, count, *rest = unpack_from('>15I', data)
    if (magic, version, count) != (0x50EC12BA, 7, rest[-1]) or not 60 <= base <= len(data):
        raise ValueError('Unexpected Valiant Hearts IPK header')
    i = 60
    for _ in range(count):
        marker, size, compressed, _, offset, dir_len = unpack_from('>3I2QI', data, i)
        i += 32
        if marker != 1 or i + dir_len + 4 > base:
            raise ValueError(f'Invalid IPK entry at {i-32}')
        directory = data[i:i+dir_len].decode('utf-8')
        i += dir_len
        name_len, = unpack_from('>I', data, i)
        i += 4
        if i + name_len + 8 > base:
            raise ValueError('Invalid IPK filename')
        name = data[i:i+name_len].decode('utf-8')
        i += name_len + 8
        stored = compressed or size
        if base + offset + stored > len(data):
            raise ValueError('Invalid IPK payload range')
        yield directory + name, (base + offset, stored, size)


def compare(a, b):
    original, patched = dict(entries(a)), dict(entries(b))
    if len(original) != unpack_from('>I', a, 16)[0] or len(patched) != unpack_from('>I', b, 16)[0]:
        raise ValueError('Duplicate IPK paths')
    result = []
    for name in sorted(original.keys() | patched.keys()):
        if name not in original or name not in patched:
            result.append(('added' if name in patched else 'removed', name))
            continue
        old, n, size = original[name]
        new, m, target_size = patched[name]
        if (n, size) != (m, target_size) or a[old:old+n] != b[new:new+m]:
            result.append(('changed', name))
    return original, patched, result


if __name__ == '__main__':
    with Path(sys.argv[1]).open('rb') as src, Path(sys.argv[2]).open('rb') as dst:
        with mmap.mmap(src.fileno(), 0, access=mmap.ACCESS_READ) as a, mmap.mmap(dst.fileno(), 0, access=mmap.ACCESS_READ) as b:
            original, patched, result = compare(a, b)
            print(f'{len(original)} original files; {len(patched)} patched files; {len(result)} differences')
            for kind, name in result:
                print(f'{kind}\t{name}')
