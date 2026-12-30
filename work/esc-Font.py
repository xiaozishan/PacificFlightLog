"""Rebuild the offline Log CJK TrueType asset. Run python work/esc-Font.py.
Requires fonttools (tested with 4.59.0). The three source files are cached in
work/, so reruns do not require internet access. A source hash mismatch should
be investigated before accepting a new font or licence revision.
"""
from pathlib import Path
import hashlib
import io
import re
import sys
import unicodedata as uc
from urllib.request import urlopen

WORK = Path(__file__).resolve().parent
ASSETS = WORK.parent / "Unity" / "Assets"
sys.path.insert(0, str(WORK / "esc-fonttools"))
try:
    from fontTools.ttLib import TTFont
    from fontTools import subset
    from fontTools.pens.ttGlyphPen import TTGlyphPen
    from fontTools.varLib.instancer import instantiateVariableFont
except ImportError:
    raise SystemExit("Install fonttools first: python -m pip install fonttools==4.59.0")

GOOGLE = "https://raw.githubusercontent.com/google/fonts/main/ofl/notosanssc/"
TABLE = "https://raw.githubusercontent.com/shengdoushi/common-standard-chinese-characters-table/master/level-1.txt"
TARGET = ASSETS / "Resources" / "LogCJK.ttf"
NOTICE = ASSETS / "StreamingAssets" / "LogCJK-LICENSE.txt"

def source(name, url, sha):
    path = WORK / ("esc-" + name)
    if path.is_file():
        data = path.read_bytes()
    else:
        with urlopen(url,timeout=150) as r:
            data = r.read()
    if hashlib.sha256(data).hexdigest().lower() != sha.lower():
        raise ValueError(f"{name} differs from the pinned source at {url}")
    if not path.is_file():
        path.write_bytes(data)
    return data

def range_chars(start, end):
    return {n for n in range(start,end+1) if uc.category(chr(n)) not in ("Cn","Cc","Cs")}

def signage(font):
    # Original monochrome button shapes for common mobile UI characters absent
    # from the upstream cmap. No emoji font or third-party icons are embedded.
    def rectangle(x,y,X,Y):
        return [(x,y),(x,Y),(X,Y),(X,y)]
    menu = [rectangle(90,y,910,y+92) for y in (111,360,609)]
    pause = [rectangle(x,99,x+155,728) for x in (239,605)]
    play = [[(245,60),(245,756),(864,408)]]
    stop = [rectangle(171,79,829,737)]
    check = [[(65,385),(149,471),(378,236),(830,752),(927,668),(380,74)]]
    cross = [[(134,695),(424,406),(134,117),(211,39),(500,328),
              (789,39),(866,117),(577,406),(866,695),(789,773),(500,484),(211,773)]]
    plus = [[(101,347),(101,465),(441,465),(441,805),(559,805),(559,465),
             (899,465),(899,347),(559,347),(559,7),(441,7),(441,347)]]
    icons = {0x2630:menu,0x23F8:pause,0x23F9:stop,0x23F5:play,
             0x2713:check,0x2714:check,0x2715:cross,0x2716:cross,
             0x2717:cross,0x2718:cross,0x2795:plus,0x2796:[rectangle(101,347,899,465)]}
    assert font["head"].unitsPerEm==1000
    for cp,contours in icons.items():
        if cp in font.getBestCmap():
            continue
        pen=TTGlyphPen(None)
        for shape in contours:
            area=sum(a[0]*b[1]-a[1]*b[0] for a,b in zip(shape,shape[1:]+shape[:1]))
            pts=shape if area<0 else shape[::-1]
            pen.moveTo(pts[0])
            for p in pts[1:]: pen.lineTo(p)
            pen.closePath()
        name=f"uni{cp:04X}"
        font["glyf"][name]=pen.glyph()
        font["hmtx"][name]=(1000,min(x for shape in contours for x,y in shape))
        for table in font["cmap"].tables:
            if table.isUnicode() and table.format in (4,12):
                table.cmap[cp]=name
    return set(icons)

def rebuild():
    raw=source("NotoSansSC.ttf",GOOGLE+"NotoSansSC%5Bwght%5D.ttf",
               "A3041811A78C361B1DE50F953C805E0244951C21C5BD412F7232EF0D899AF0DA")
    text=source("Noto-SC-OFL.txt", GOOGLE+"OFL.txt",
               "1C05C68C34F9708415AADA51F17E1B0092D2CEA709BF4A94CD38114F9E73D7D9")
    table=source("Hanzi3500.txt",TABLE,
               "79A6C710013CC86617D5DB65871F59B2D67DEE72415D380A2CC7145A51450FE4")
    common={ord(c) for c in table.decode("utf-8-sig") if "\u4e00"<=c<="\u9fff"}
    assert len(common)==3500
    scripts=list(ASSETS.rglob("*.cs"))
    code="\n".join(p.read_text(encoding="utf-8-sig") for p in scripts)
    ui={ord(c) for c in code if c.isprintable()}
    ui.update(int(c,16) for c in re.findall(r"\\u([a-fA-F0-9]{4})",code) if int(c,16)>=32)
    ui.update(int(c,16) for c in re.findall(r"\\U([a-fA-F0-9]{8})",code) if int(c,16)>=32)
    blocks=[(0x20,0x024f),(0x0300,0x036f),(0x0370,0x052f),
            (0x1e00,0x1eff),(0x2000,0x206f),(0x2070,0x20cf),
            (0x2100,0x23ff),(0x2460,0x27ff),(0x2900,0x2bff),
            (0x3000,0x30ff),(0x3100,0x312f),(0x31f0,0x31ff),
            (0x3200,0x33ff),(0xfe10,0xfe1f),(0xfe30,0xfe6f),(0xff00,0xffef)]
    extra=set().union(*(range_chars(a,b) for a,b in blocks))
    required=common|ui|range_chars(0x3041,0x30ff)|range_chars(0x31f0,0x31ff)|range_chars(0xff01,0xff9f)|range_chars(32,126)
    font=TTFont(io.BytesIO(raw),recalcTimestamp=False)
    # Keep the default Simplified Chinese outlines, omit unused OpenType
    # contextual alternatives and vertical shaping in this horizontal UI.
    opt=subset.Options()
    opt.layout_features=[]
    opt.name_IDs=[0,5,8,9,11,13,14]
    opt.name_languages=["*"]
    opt.drop_tables+=["vhea","vmtx","BASE","GDEF","GPOS","GSUB","DSIG"]
    opt.hinting=False
    opt.notdef_outline=True
    runner=subset.Subsetter(options=opt)
    runner.populate(unicodes=(required|extra)&set(font.getBestCmap()))
    runner.subset(font)
    instantiateVariableFont(font,{"wght":450},inplace=True,optimize=True)
    for tag in ["STAT","gasp","prep","fpgm","cvt "]:
        if tag in font: del font[tag]
    required|=signage(font)
    # Preserve attribution and the complete original OFL, while changing all
    # family, full, unique and PostScript names of this independently built subset.
    names=font["name"]
    names.names=[n for n in names.names if n.nameID in (0,8,9,11,13,14)]
    for i,value in {
        1:"Log CJK",2:"Regular",3:"LogCJK-Regular-1.000",4:"Log CJK Regular",
        5:"Version 1.000",6:"LogCJK-Regular",16:"Log CJK",17:"Regular",
        10:"Static, renamed subset of Noto Sans SC 2.004 with additional monochrome control glyphs."
    }.items():
        names.setName(value,i,3,1,0x409)
    font["OS/2"].usWeightClass=450
    font["OS/2"].fsSelection=(font["OS/2"].fsSelection & ~33)|64
    font["head"].macStyle &= ~3
    buf=io.BytesIO()
    font.save(buf)
    rawfont=buf.getvalue()
    probe=TTFont(io.BytesIO(rawfont),checkChecksums=2)
    covered=probe.getBestCmap()
    missing=required-set(covered)
    if missing:
        msg=", ".join(f"U+{u:04X} {chr(u)}" for u in sorted(missing))
        raise SystemExit("Requested glyphs not found. Existing font preserved. "+msg)
    assert all(t not in probe for t in ("fvar","gvar","HVAR","avar","STAT"))
    assert {"glyf","loca","head","hmtx","cmap","name","OS/2"}<=set(probe.keys())
    assert any(t.format==4 and t.isUnicode() for t in probe["cmap"].tables)
    assert probe["name"].getDebugName(1)=="Log CJK"
    assert probe["name"].getDebugName(6)=="LogCJK-Regular"
    assert all(probe.getGlyphID(covered[cp])!=0 for cp in required)
    notice=(
      "Log CJK Regular 1.000\n"
      "Static subset derived from Google Fonts Noto Sans SC 2.004.\n"
      "Upstream: https://github.com/google/fonts/tree/main/ofl/notosanssc\n"
      "Changes: character subset, 450 weight instance, removal of unused layout\n"
      "and hinting tables, original monochrome UI icons and new family names.\n"
      "This modified font is distributed under the SIL Open Font License 1.1.\n"
      "The upstream copyright and license text follow in full.\n\n"
    ).encode()+text
    for path,payload in [(NOTICE,notice),(TARGET,rawfont)]:
        if not path.exists() or path.read_bytes()!=payload:
            tmp=WORK/("esc-"+path.name+".tmp")
            tmp.write_bytes(payload)
            tmp.replace(path)
    print(f"{TARGET.name}: {len(rawfont):,} bytes; {len(covered):,} codepoints; {probe['maxp'].numGlyphs:,} glyphs.")
    print(f"{len(scripts)} C# files; {len(ui)} distinct printable characters; 3500 common Han; 0 missing.")
    print("SHA256",hashlib.sha256(rawfont).hexdigest())
if __name__=="__main__":
    rebuild()
