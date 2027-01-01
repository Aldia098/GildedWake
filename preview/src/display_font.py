"""Build the compact companion font for non-body sizes. No system font is used."""
from pathlib import Path
from fontTools import subset
from fontTools.ttLib import TTFont

project = Path(__file__).resolve().parents[2] / 'GildedWake'
pixel = project / 'Art' / 'Pixel'
source = project / 'Core' / 'UI'
font = TTFont(pixel / 'Guide.ttf', recalcTimestamp=False)
# Dynamic game strings and free text still use the full font at body size.
chars = set(''.join(chr(i) for i in range(32, 127)))
chars.update('★☆→·%‹›…−赛程持久力适应力最高速度加速力体力等级经验可训练评分更换赛鸟停止查看背包证书已满级超级冲刺体力消耗降低陆行鸟康复')
# Include the live data adapters too, since they supply labels and values.
for path in sorted(source.rglob('*.cs')):
    chars.update(path.read_text(encoding='utf-8'))
subset_font = subset.Subsetter()
subset_font.populate(text=''.join(sorted(chars)))
subset_font.subset(font)
font.save(pixel / 'GuideDisplay.ttf')
print('Display glyphs', len(font.getBestCmap()))
