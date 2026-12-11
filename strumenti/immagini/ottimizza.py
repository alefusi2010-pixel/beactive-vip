#!/usr/bin/env python3
"""Riduce il peso delle immagini delle news (img_news) senza cambiarne il nome.

- JPEG e WebP: larghezza massima 800 px per le miniature (-thumb), 1400 px per le altre; qualità 78, progressive,
  senza metadati; l'orientamento EXIF viene applicato prima di toglierli.
- PNG: compressione con pngquant (qualità 65-85) e, se serve, ridimensionamento come sopra.
- Un file si sostituisce solo se il nuovo pesa almeno il 10% in meno.

Uso: ottimizza.py <cartella originali> <cartella risultato>   (nel risultato finiscono solo i file alleggeriti)
"""
import io, shutil, subprocess, sys
from pathlib import Path
from PIL import Image, ImageOps

SORG, DEST = Path(sys.argv[1]), Path(sys.argv[2])
DEST.mkdir(parents=True, exist_ok=True)
MAX_THUMB, MAX_GRANDE, QUAL = 800, 1400, 78


def ridimensiona(im, nome):
    lim = MAX_THUMB if '-thumb' in nome.lower() else MAX_GRANDE
    if im.width > lim:
        im = im.resize((lim, round(im.height * lim / im.width)), Image.LANCZOS)
    return im


def jpeg(f):
    im = ImageOps.exif_transpose(Image.open(f))
    if im.mode not in ('RGB', 'L'):
        sfondo = Image.new('RGB', im.size, (255, 255, 255))
        if im.mode in ('RGBA', 'LA', 'P'):
            im = im.convert('RGBA'); sfondo.paste(im, mask=im.split()[-1]); im = sfondo
        else:
            im = im.convert('RGB')
    im = ridimensiona(im, f.name)
    b = io.BytesIO(); im.save(b, 'JPEG', quality=QUAL, optimize=True, progressive=True)
    return b.getvalue()


def webp(f):
    im = ridimensiona(ImageOps.exif_transpose(Image.open(f)), f.name)
    b = io.BytesIO(); im.save(b, 'WEBP', quality=QUAL, method=6)
    return b.getvalue()


def png(f):
    im = Image.open(f)
    tmp = DEST / ('.tmp-' + f.name)
    r = ridimensiona(im, f.name)
    r.save(tmp, 'PNG', optimize=True)
    if shutil.which('pngquant'):
        subprocess.run(['pngquant', '--quality=65-85', '--skip-if-larger', '--force', '--strip', '--output', str(tmp), str(tmp)], capture_output=True)
    dati = tmp.read_bytes(); tmp.unlink()
    return dati


prima = dopo = cambiate = errori = 0
for f in sorted(p for p in SORG.iterdir() if p.is_file()):
    est = f.suffix.lower()
    fn = {'.jpg': jpeg, '.jpeg': jpeg, '.webp': webp, '.png': png}.get(est)
    if not fn:
        continue
    vecchio = f.stat().st_size
    try:
        nuovo = fn(f)
    except Exception as e:  # file rovinato o formato inatteso: si lascia com'è
        errori += 1; print(f'ERR {f.name}: {e}'); continue
    prima += vecchio
    if len(nuovo) <= vecchio * 0.9:
        (DEST / f.name).write_bytes(nuovo); cambiate += 1; dopo += len(nuovo)
    else:
        dopo += vecchio
print(f'Immagini alleggerite: {cambiate}  errori: {errori}')
print(f'Peso totale: {prima/1048576:.1f} MB -> {dopo/1048576:.1f} MB (-{(1-dopo/max(prima,1))*100:.0f}%)')
