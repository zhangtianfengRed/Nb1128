"""Measure serialized native idle cadence and encoded-frame contours, read-only assets."""
from pathlib import Path
import hashlib
import json
import re
from PIL import Image

ROOT = Path(__file__).resolve().parents[4]
OUT = Path(__file__).resolve().parent
BASE = ROOT / 'Client/Assets/BadNorthReusable'
result = {}
for relative in ('Characters/English_Archer/Animations/Archer_Idle.anim', 'Shared/AnimationClip/Swordsman_Idle.anim'):
    text = (BASE / relative).read_text()
    pptr = text.split('  m_PPtrCurves:', 1)[1].split('  m_SampleRate:', 1)[0]
    keys = re.findall(r'- time: ([\d.]+)\s+value: \{fileID: \d+, guid: ([a-f0-9]+)', pptr)
    position = text.split('  m_PositionCurves:', 1)[1].split('  m_ScaleCurves:', 1)[0]
    bounce = next(data for data,path in re.findall(r'  - curve:\n(.*?)    path: ([^\n]+)', position, re.S) if path == 'BounceAnim')
    result[relative] = {'duration': float(re.search(r'm_StopTime: ([\d.]+)', text)[1]), 'loop': int(re.search(r'm_LoopTime: (\d)', text)[1]), 'spriteKeys': keys, 'bouncePositionKeys': re.findall(r'time: ([\d.]+)\s+value: (\{[^}]+\})', bounce), 'sha256': hashlib.sha256((BASE / relative).read_bytes()).hexdigest()}
result['encodedArcherContours'] = []
for index in range(2, 6):
    file = BASE / f'Shared/RebuiltSprites/Archer{index:04}.png'
    image = Image.open(file).convert('RGBA')
    opaque = image.getchannel('A').point(lambda a: 255 if a >= 128 else 0)
    pixels = [(x,y) for y in range(image.height) for x in range(image.width) if opaque.getpixel((x,y))]
    result['encodedArcherContours'].append({'file': file.name, 'size': image.size, 'alpha128Bounds': opaque.getbbox(), 'area': len(pixels), 'centroid': [sum(p[i] for p in pixels)/len(pixels) for i in (0,1)], 'sha256': hashlib.sha256(file.read_bytes()).hexdigest()})
shader = (BASE / 'Shared/Shader/Unlit_ColoredCharacter.shader').read_text()
assert '_Time' not in shader and 'o.vertex = UnityObjectToClipPos(v.vertex);' in shader
result['shader'] = 'Current ColoredCharacter has no time-based vertex deformation.'
result['boundary'] = 'Alpha-threshold contours describe encoded frames; not final shader-rendered silhouettes or Unity validation.'
(OUT / 'reference-measurements.json').write_text(json.dumps(result, indent=2)+'\n')
print(json.dumps(result, indent=2))
