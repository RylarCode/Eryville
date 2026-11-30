#!/usr/bin/env python3
"""Makes a plain white box with the thing's name on it, for every building and character that has no art of its own yet, and points the
asset at it (so nothing borrows another building's picture). Run it again after adding a new building / character with no art:

    python3 tools/placeholders/make_placeholders.py

To give something real art, just drop your sprite on its asset's Sprite field (the placeholder file can then be deleted).
Boxes: buildings are 256 pixels per cell of their footprint (2x2 = 512x512), characters 350x477 (the size of Firsy's picture).
"""
import hashlib, os, re, sys, uuid
from PIL import Image, ImageDraw, ImageFont

ROOT = os.path.normpath(os.path.join(os.path.dirname(os.path.abspath(__file__)), '../../Assets/_Project'))
OUT = os.path.join(ROOT, 'Art/Sprites/Placeholders')
FONT = '/usr/share/fonts/truetype/liberation/LiberationSans-Bold.ttf'
TEMPLATE_META = os.path.join(ROOT, 'Art/Sprites/Buildings/Gold Farm.png.meta')

# What has its own art today (keeps it): everything else gets a box
OWN_BUILDING_ART = {'Lumberyard', 'Gold Mine', 'Home'}
OWN_CHARACTER_ART = {'Firsy'}

def wrap(draw, text, font, width):
    lines, line = [], ''
    for word in text.split(' '):
        trial = (line + ' ' + word).strip()
        if draw.textlength(trial, font=font) <= width or not line:
            line = trial
        else:
            lines.append(line); line = word
    lines.append(line)
    return lines

def make_png(path, name, w, h):
    img = Image.new('RGBA', (w, h), (255, 255, 255, 255))
    d = ImageDraw.Draw(img)
    border = max(4, w // 80)
    d.rectangle((0, 0, w - 1, h - 1), outline=(40, 40, 40, 255), width=border)
    size = int(min(w, h) / 5)
    while size > 14:
        font = ImageFont.truetype(FONT, size)
        lines = wrap(d, name, font, w * 0.84)
        if len(lines) * size * 1.15 <= h * 0.7 and max(d.textlength(l, font=font) for l in lines) <= w * 0.9:
            break
        size -= 2
    font = ImageFont.truetype(FONT, size)
    total = len(lines) * size * 1.15
    y = (h - total) / 2
    for line in lines:
        d.text(((w - d.textlength(line, font=font)) / 2, y), line, font=font, fill=(25, 25, 25, 255))
        y += size * 1.15
    os.makedirs(os.path.dirname(path), exist_ok=True)
    img.save(path)

def make_meta(path, name, w, h, existing_guid=None):
    meta = open(TEMPLATE_META, encoding='utf8').read()
    guid = existing_guid or uuid.uuid4().hex
    digest = int(hashlib.sha256(name.encode()).hexdigest()[:15], 16)
    internal = -digest if digest % 2 else digest          # any number that is unique per sprite
    sprite_id = hashlib.sha256((name + 'id').encode()).hexdigest()[:16] + '0800000000000000'
    meta = re.sub(r'(?m)^guid: [0-9a-f]+', 'guid: ' + guid, meta, count=1)
    meta = meta.replace('Gold Farm_0', name + '_0').replace('-6753945329345433839', str(internal)).replace('11fe4f3c18a2542a0800000000000000', sprite_id)
    meta = meta.replace('width: 100\n        height: 100', f'width: {w}\n        height: {h}')
    open(path + '.meta', 'w', encoding='utf8').write(meta)
    return guid, internal

def point_asset(asset_path, guid, internal):
    text = open(asset_path, encoding='utf8').read()
    new = re.sub(r'(?m)^  sprite: \{fileID: -?\d+, guid: [0-9a-f]{32}, type: 3\}', f'  sprite: {{fileID: {internal}, guid: {guid}, type: 3}}', text, count=1)
    if new == text and f'guid: {guid}' not in text:
        raise SystemExit('could not find the sprite line in ' + asset_path)
    open(asset_path, 'w', encoding='utf8').write(new)

def existing_guid(png):
    meta = png + '.meta'
    if os.path.exists(meta):
        return re.search(r'(?m)^guid: ([0-9a-f]+)', open(meta, encoding='utf8').read()).group(1)
    return None

def main():
    done = []
    for kind, folder in (('Buildings', 'ScriptableObjects/Buildings'), ('Characters', 'ScriptableObjects/Characters')):
        base = os.path.join(ROOT, folder)
        for asset in sorted(os.listdir(base)):
            if not asset.endswith('.asset'):
                continue
            path = os.path.join(base, asset)
            text = open(path, encoding='utf8').read()
            name = re.search(r'(?m)^  (?:buildingName|displayName): (.+)$', text).group(1).strip()
            if kind == 'Buildings':
                if name in OWN_BUILDING_ART: continue
                size = re.search(r'(?m)^  size: \{x: (\d+), y: (\d+)\}', text)
                cells = (int(size.group(1)), int(size.group(2))) if size else (2, 2)
                w, h = cells[0] * 256, cells[1] * 256
            else:
                if name in OWN_CHARACTER_ART: continue
                w, h = 350, 477
            png = os.path.join(OUT, kind, name + '.png')
            make_png(png, name, w, h)
            guid, internal = make_meta(png, name, w, h, existing_guid(png))
            point_asset(path, guid, internal)
            done.append(f'{kind[:-1]} {name}: {w}x{h}')
    print('\n'.join(done))

if __name__ == '__main__':
    main()
