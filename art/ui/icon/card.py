#!/usr/bin/env python3
"""The 1280 x 640 card that links show: the title's own view of Canal Row, with the logo hung in its sky.

Take the picture first (any 2:1 capture will do), then: bash build.sh picture.png
    tools/shot.sh OUT "res=2560x1280;place=1;kinds=8;frogs=3;mates=2;up=.7;wait=6;title;ui=0;wait=4;shot=card"
"""
import sys
from icon import *


def main():
    keep = os.path.join(HERE, 'card_view.jpg')
    if len(sys.argv) > 1: Image.open(sys.argv[1]).convert('RGB').resize((1920, 960), Image.LANCZOS).save(keep, quality=90)
    im = Image.open(keep).convert('RGB').resize((1280, 640), Image.LANCZOS).convert('RGBA'); logo = mark(556, True); at = (388, 4)
    halo = Image.new('L', im.size, 0); halo.paste(logo.getchannel('A'), at); halo = halo.filter(ImageFilter.GaussianBlur(26)).point(lambda v: int(v * .62)); dusk = Image.new('RGBA', im.size, HOUSE + (0,)); dusk.putalpha(halo)
    im = Image.alpha_composite(im, dusk); im.alpha_composite(logo, at); im.convert('RGB').save(os.path.join(SITE, 'card.png'))


if __name__ == '__main__': main()
