"""Erzeugt das App-Icon (Resources/Dienstplan.ico, .png). Aufruf: python3 build/icon.py"""
from pathlib import Path
from PIL import Image, ImageDraw, ImageFilter

ZIEL = Path(__file__).resolve().parent.parent / "src" / "Dienstplan.WPF" / "Resources"
BLAU_HELL, BLAU_DUNKEL = (46, 117, 182), (24, 63, 104)
ROT, GELB, GRAU = (192, 0, 0, 255), (255, 204, 0, 255), (221, 227, 236, 255)
PETROL = (0, 133, 120, 255)  # bewusst kein rotes Kreuz (geschütztes Rotkreuz-Emblem)


def zeichne(n: int, einfach: bool) -> Image.Image:
    S = 4 * n
    img = Image.new("RGBA", (S, S), (0, 0, 0, 0))

    def r(x: float) -> int:
        return int(round(x * S))

    maske = Image.new("L", (S, S), 0)
    ImageDraw.Draw(maske).rounded_rectangle([r(.02), r(.02), r(.98), r(.98)], radius=r(.2), fill=255)
    verlauf = Image.new("RGBA", (S, S))
    vd = ImageDraw.Draw(verlauf)
    for y in range(S):
        t = y / (S - 1)
        vd.line([(0, y), (S, y)], fill=tuple(int(a + (b - a) * t) for a, b in zip(BLAU_HELL, BLAU_DUNKEL)) + (255,))
    img.paste(verlauf, (0, 0), maske)

    blatt = [r(.17), r(.22), r(.83), r(.86)]
    schatten = Image.new("RGBA", (S, S), (0, 0, 0, 0))
    ImageDraw.Draw(schatten).rounded_rectangle([blatt[0], blatt[1] + r(.025), blatt[2], blatt[3] + r(.025)], radius=r(.07), fill=(0, 0, 0, 90))
    img.alpha_composite(schatten.filter(ImageFilter.GaussianBlur(r(.02))))
    d = ImageDraw.Draw(img)
    d.rounded_rectangle(blatt, radius=r(.07), fill=(255, 255, 255, 255))

    kopf_unten = r(.38)
    d.rounded_rectangle([blatt[0], blatt[1], blatt[2], kopf_unten], radius=r(.07), fill=ROT)
    d.rectangle([blatt[0], kopf_unten - r(.07), blatt[2], kopf_unten], fill=ROT)
    for x in (.33, .67):
        d.rounded_rectangle([r(x - .035), r(.15), r(x + .035), r(.29)], radius=r(.03), fill=(235, 240, 246, 255),
                            outline=BLAU_DUNKEL + (255,), width=max(1, r(.012)))

    if einfach:
        d.rounded_rectangle([r(.29), r(.48), r(.71), r(.76)], radius=r(.04), fill=GELB)
        return img.resize((n, n), Image.LANCZOS)

    x0, y0, w, h, g = .24, .45, .14, .11, .04
    for zeile in range(3):
        for spalte in range(3):
            x, y = x0 + spalte * (w + g), y0 + zeile * (h + g)
            farbe = GELB if (zeile, spalte) == (1, 1) else BLAU_HELL + (255,) if (zeile, spalte) in ((0, 0), (2, 2)) else GRAU
            d.rounded_rectangle([r(x), r(y), r(x + w), r(y + h)], radius=r(.02), fill=farbe)

    cx, cy, rad = .77, .78, .17
    d.ellipse([r(cx - rad - .015), r(cy - rad - .015), r(cx + rad + .015), r(cy + rad + .015)], fill=BLAU_DUNKEL + (255,))
    d.ellipse([r(cx - rad), r(cy - rad), r(cx + rad), r(cy + rad)], fill=(255, 255, 255, 255))
    a, b = .045, .11
    d.rounded_rectangle([r(cx - a), r(cy - b), r(cx + a), r(cy + b)], radius=r(.018), fill=PETROL)
    d.rounded_rectangle([r(cx - b), r(cy - a), r(cx + b), r(cy + a)], radius=r(.018), fill=PETROL)
    return img.resize((n, n), Image.LANCZOS)


if __name__ == "__main__":
    groessen = [16, 20, 24, 32, 40, 48, 64, 96, 128, 256]
    bilder = [zeichne(n, einfach=n <= 32) for n in groessen]
    ZIEL.mkdir(parents=True, exist_ok=True)
    bilder[-1].save(ZIEL / "Dienstplan.ico", format="ICO", sizes=[(n, n) for n in groessen], append_images=bilder[:-1])
    zeichne(512, einfach=False).save(ZIEL / "Dienstplan.png")
    print(f"Icon erzeugt: {ZIEL / 'Dienstplan.ico'}")
