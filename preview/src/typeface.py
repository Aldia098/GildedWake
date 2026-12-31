# Build a small local WOFF of the OFL licensed Chinese bitmap font for map lettering.
from pathlib import Path
from fontTools.ttLib import TTFont
from fontTools import subset
import sys,json
native=Path('../../GildedWake/Art/Pixel')
f=Path(sys.argv[1]) if len(sys.argv)>1 else native/'Guide.ttf'
if not f.is_file(): raise SystemExit('Pass the Fusion Pixel 12px Simplified Chinese TTF as the first argument.')
def read_font():
 font=TTFont(f,recalcTimestamp=False)
 # Page navigation and the numeric steppers use the font's own pixel chevrons and minus.
 cmap=font.getBestCmap()
 for table in font['cmap'].tables:
  if table.isUnicode() and table.format in (4,12):
   for ch,replacement in [('‹','<'),('›','>'),('−','-')]:
    table.cmap.setdefault(ord(ch),cmap[ord(replacement)])
 return font

def content(file):
 value=file.read_text(encoding="utf-8-sig")
 # System.Text.Json uses escaped Unicode. Subset the labels actually displayed by the browser.
 return json.dumps(json.loads(value),ensure_ascii=False) if file.suffix=='.json' else value

tt=read_font()
s=subset.Subsetter()
text=''.join(content(p) for ext in ('*.js','*.css','*.html','fixtures.json','sheets.json') for p in Path('.').glob(ext))+''.join(chr(i) for i in range(32,127))
s.populate(text=text)
s.subset(tt)
for n in tt['name'].names:
 if n.nameID in [1,3,4,6,16,18]:n.string='Guide12'.encode(n.getEncoding())
missing={hex(ord(c)) for c in text if ord(c)>=32 and ord(c) not in tt.getBestCmap()}
assert not missing, missing
tt.flavor='woff'
tt.save('Guide.woff')
# A separate, broader font for player-entered names, game strings and UI text.
if native.parent.parent.is_dir() and f.resolve()!=(native/'Guide.ttf').resolve():
 native.mkdir(exist_ok=True,parents=True)
 nt=read_font()
 ns=subset.Subsetter()
 ranges=[(32,0x024f),(0x2000,0x27ff),(0x3000,0x30ff),(0x4e00,0x9fff),(0xff01,0xffee)]
 ns.populate(unicodes=[k for a,b in ranges for k in range(a,b+1)])
 ns.subset(nt)
 for tag in nt['name'].names:
  if tag.nameID in [1,3,4,6,16,18]:tag.string='Guide12'.encode(tag.getEncoding())
 # Align the text baseline to the original 12x12 grid when ImGui uses its line height.
 nt['hhea'].ascent, nt['hhea'].descent = 1000, -200
 nt.save(native/'Guide.ttf')

 print('Native glyphs',len(nt.getBestCmap()))
print('Web glyphs',len(tt.getBestCmap()))
