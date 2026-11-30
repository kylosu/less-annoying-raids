import sys, zipfile, struct, subprocess, os
sys.path.insert(0, r'E:\Coding\Rimworld\Configurable Quality\artifacts\steam-page-mockup\tools')
import zstandard
from pathlib import Path
from PIL import Image

HERE = Path(__file__).parent
A = r'E:\Steam\steamapps\common\RimWorld\Assets.zip'
S = Path(r'E:\Coding\Rimworld\Adaptive Storage Framework Wealth Adjuster\work\ddsrt')
G = Path(r'E:\Steam\steamapps\common\RimWorld')


def read(name):
    with zipfile.ZipFile(A) as z, open(A, 'rb') as s:
        i = z.getinfo(name)
        s.seek(i.header_offset)
        n, e = struct.unpack_from('<HH', s.read(30), 26)
        s.seek(n + e, 1)
        return zstandard.ZstdDecompressor().decompress(s.read(i.compress_size), max_output_size=i.file_size * 50 + 1000000)


names = dict(a.split('=') for a in sys.argv[1:])
args = [str(S / 'RimWorld.exe'), str(G / 'Waylith.dll')]
for k, v in names.items():
    p = HERE / (k + '.split')
    p.write_bytes(read('Resources/Textures/' + v + '.dds.split'))
    args += [str(p), str(HERE / (k + '.dds'))]
subprocess.run(args, check=True)
for k in names:
    im = Image.open(HERE / (k + '.dds')).convert('RGBA')
    im.save(HERE / (k + '.png'))
    print(k, im.size)
