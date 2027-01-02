#!/usr/bin/env python3
"""Looks at the pictures of a KSP test run first, so that a person or Claude only has to see what is new or odd.

  look.py RUN [--good GOOD] [--out OUT]     compare, check, write OUT/look_1.jpg ... and print what each number shows
  look.py RUN --good GOOD --keep [NAME ...] the run's pictures (or those that match NAME, * allowed) become the good ones

RUN and GOOD are any folders with .jpg or .png files; pictures with the same file name are compared.
Pictures of the test camera (flat blue back) are cut into their views, and only views that changed are shown.
Needs Python 3 with Pillow and numpy, no KSP.
"""
import argparse, fnmatch, os, shutil, sys
from concurrent.futures import ProcessPoolExecutor
import numpy as np
from PIL import Image, ImageChops, ImageDraw, ImageFilter, ImageFont

BACK = (96, 120, 150)       # Photo.cs: Back
WIDE, TALL = 1500, 1500     # one sheet; larger pictures are scaled down before they are seen
BLOCK = 8
OLD = 3                     # the old view is shown beside the new one for this many views of a picture, the most changed ones


def views(im):
    """The boxes of the test camera's views, or the whole picture for one of the screen."""
    w, h = im.size
    for cw, ch in ((800, 500), (320, 200), (960, 600)):
        if w % cw or h % ch:
            continue
        boxes = [(x, y, x + cw, y + ch) for y in range(0, h, ch) for x in range(0, w, cw)]
        px = [im.getpixel((b[0] + 3, b[1] + 3)) for b in boxes]
        flat = sum(max(abs(p[i] - BACK[i]) for i in range(3)) < 12 for p in px)
        if flat * 2 >= len(boxes):
            return boxes, True
    return [(0, 0, w, h)], False


def blocks(a):
    h, w = a.shape[0] // BLOCK * BLOCK, a.shape[1] // BLOCK * BLOCK
    return a[:h, :w].reshape(h // BLOCK, BLOCK, w // BLOCK, BLOCK, -1)


def trim(im):
    """Without the flat back around the part. None: nothing there."""
    d = ImageChops.difference(im, Image.new("RGB", im.size, BACK)).convert("L").point(lambda v: 255 if v > 14 else 0)
    box = d.filter(ImageFilter.MinFilter(3)).getbbox()
    if box is None:
        return None
    return max(0, box[0] - 8), max(0, box[1] - 8), min(im.width, box[2] + 8), min(im.height, box[3] + 8)


def changed(new, old):
    """Box around what differs, and its share of the picture. Shifts of 2 pixels and JPEG noise don't count."""
    a = np.asarray(new.filter(ImageFilter.BoxBlur(2)), np.int16)
    b = np.asarray(old.filter(ImageFilter.BoxBlur(2)), np.int16)
    best = None
    for dx, dy in ((0, 0), (2, 0), (-2, 0), (0, 2), (0, -2)):
        d = blocks(np.abs(a - np.roll(b, (dy, dx), (0, 1))).max(2)).mean((1, 3))[..., 0]
        best = d if best is None else np.minimum(best, d)
    odd = best > 16
    if odd.sum() < 3:
        return None, 0
    ys, xs = np.where(odd)
    return (max(0, xs.min() * BLOCK - 24), max(0, ys.min() * BLOCK - 24),
            min(new.width, (xs.max() + 1) * BLOCK + 24), min(new.height, (ys.max() + 1) * BLOCK + 24)), float(odd.mean())


def black_box(grey):
    """The largest upright rectangle of pure black: a window or screen that shows nothing."""
    dark = blocks(grey).max((1, 3))[..., 0] < 14
    best, heights = (0, None), np.zeros(dark.shape[1], int)
    for y, row in enumerate(dark):
        heights = np.where(row, heights + 1, 0)
        stack = []
        for x in range(len(heights) + 1):
            h, start = (heights[x] if x < len(heights) else 0), x
            while stack and stack[-1][1] >= h:
                start, tall = stack.pop()
                if tall * (x - start) > best[0] and tall >= 8 and x - start >= 8:
                    best = (tall * (x - start), (start * BLOCK, (y + 1 - tall) * BLOCK, x * BLOCK, (y + 1) * BLOCK))
            stack.append((start, h))
    return best[1]


def examine(job):
    path, good, zoom = job
    name = os.path.basename(path)
    im = Image.open(path).convert("RGB")
    old = Image.open(good).convert("RGB") if good else None
    if old is not None and old.size != im.size:
        old = None
    boxes, camera = views(im)
    if zoom and not camera:     # the game's camera looks at the craft: its middle is enough
        w, h = im.size
        boxes = [(w // 4, h * 3 // 10, w * 3 // 4, h * 7 // 10)]
    out, same, shares = [], 0, []
    for i, box in enumerate(boxes):
        cell, warn, before = im.crop(box), [], None
        crop = trim(cell) if camera else (0, 0) + cell.size
        if crop is None:
            if old is None or trim(old.crop(box)) is not None:
                out.append((name, i + 1, len(boxes), ["EMPTY VIEW"], None, None))
            continue
        grey = np.asarray(cell.convert("L"), np.int16)
        black = black_box(grey)
        if black and (black[2] - black[0]) * (black[3] - black[1]) > cell.width * cell.height * .015:
            warn.append("BLACK AREA %d x %d pixels at %d,%d" % (black[2] - black[0], black[3] - black[1], black[0], black[1]))
        if old is not None:
            was = old.crop(box)
            crop, share = changed(cell, was)
            if crop is None:
                same += 1
                continue
            before = was.crop(crop)
            warn.append("changed %.1f %%" % (share * 100))
            shares.append((share, len(out)))
        out.append((name, i + 1, len(boxes), warn, cell.crop(crop), before))
    beside = {i for _, i in sorted(shares, reverse=True)[:OLD]}
    out = [v if i in beside else v[:5] + (None,) for i, v in enumerate(out)]
    return name, out, same, len(boxes), cost(im.size)


def cost(size):
    """Rough number of tokens for a picture, after scaling to 1568 pixels and 1.15 million."""
    w, h = size
    s = min(1, 1568 / max(w, h), (1.15e6 / (w * h)) ** .5)
    return int(w * h * s * s / 750)


def sheets(tiles, out, row):
    """Packs groups of (number, picture) in rows, tall ones first, without enlarging anything."""
    font = ImageFont.load_default(14)
    shelves, x = [[]], 0
    def fit(im):
        return min(1, row / im.height, WIDE / im.width)
    tiles = sorted(tiles, key=lambda t: -round(t[-1][1].height * fit(t[-1][1]) / 10))
    for number, im in [t for group in tiles for t in group]:
        s = fit(im)
        im = im.resize((max(1, int(im.width * s)), max(1, int(im.height * s))), Image.LANCZOS)
        if x + im.width > WIDE:
            shelves.append([])
            x = 0
        shelves[-1].append((number, im, x))
        x += im.width + 4
    pages, page, y = [], [], 0
    for shelf in shelves:
        tall = max(t[1].height for t in shelf) + 4
        if y + tall > TALL and page:
            pages.append((page, y))
            page, y = [], 0
        page.append((shelf, y))
        y += tall
    pages.append((page, y))
    files = []
    for n, (page, tall) in enumerate(pages, 1):
        sheet = Image.new("RGB", (max(t[2] + t[1].width for s, _ in page for t in s), tall), (20, 20, 20))
        draw = ImageDraw.Draw(sheet)
        for shelf, y in page:
            for number, im, x in shelf:
                sheet.paste(im, (x, y))
                draw.rectangle((x, y, x + 9 * len(number) + 4, y + 17), fill=(0, 0, 0))
                draw.text((x + 3, y), number, fill=(255, 230, 0), font=font)
        path = os.path.join(out, "look_%d.jpg" % n)
        sheet.save(path, quality=88)
        files.append((path, cost(sheet.size)))
    return files


def main():
    ap = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    ap.add_argument("run")
    ap.add_argument("--good", help="folder with the pictures that were last found good")
    ap.add_argument("--keep", nargs="*", metavar="NAME", help="make these pictures the good ones; nothing else is done")
    ap.add_argument("--only", nargs="+", metavar="NAME", default=["*"], help="only these pictures, * allowed")
    ap.add_argument("--zoom", nargs="+", metavar="NAME", default=[], help="of these screen pictures only the middle, such as a ship at sea")
    ap.add_argument("--out", default="/tmp/look")
    ap.add_argument("--row", type=int, default=240, help="height of a picture on the sheet")
    a = ap.parse_args()
    if not os.path.isdir(a.run):
        ap.error("no folder " + a.run)
    names = sorted(n for n in os.listdir(a.run) if n.lower().endswith((".jpg", ".jpeg", ".png")))
    wanted = a.only if a.keep is None else a.keep or ["*"]
    for w in wanted:
        if not fnmatch.filter(names, w):
            sys.exit("no picture is called " + w)
    names = [n for n in names if any(fnmatch.fnmatch(n, w) for w in wanted)]
    if a.keep is not None:
        if not a.good:
            ap.error("--keep needs --good")
        os.makedirs(a.good, exist_ok=True)
        for n in names:
            shutil.copyfile(os.path.join(a.run, n), os.path.join(a.good, n))
        print("%d pictures are the good ones now" % len(names))
        return
    if a.good and not os.path.isdir(a.good):
        print("No good pictures yet in %s: everything counts as new." % a.good)
    jobs = []
    for n in names:
        old = os.path.join(a.good, n) if a.good else ""
        jobs.append((os.path.join(a.run, n), old if os.path.isfile(old) else None, any(fnmatch.fnmatch(n, z) for z in a.zoom)))
    os.makedirs(a.out, exist_ok=True)
    for n in os.listdir(a.out):
        if fnmatch.fnmatch(n, "look_*.jpg"):
            os.remove(os.path.join(a.out, n))
    with ProcessPoolExecutor() as pool:
        found = list(pool.map(examine, jobs))
    tiles, lines, full, number = [], [], 0, 0
    for (name, out, same, count, tokens), job in zip(found, jobs):
        full += tokens
        if not out:
            continue
        line = []
        for _, view, _, warn, new, old in out:
            number += 1
            text = str(number) + (" view %d" % view if count > 1 else "") + (": " + ", ".join(warn) if warn else "")
            line.append(text)
            if new is not None:
                tiles.append(([("%d old" % number, old)] if old is not None else []) + [(str(number), new)])
        lines.append("%s%s | %s" % (name, "" if job[1] else " (new)", "; ".join(line)))
    quiet = [f[0] for f in found if not f[1]]
    print("\n".join(lines))
    if quiet:
        print("Same as the good ones, no need to look: " + ", ".join(quiet))
    if tiles:
        made = sheets(tiles, a.out, a.row)
        print("LOOK AT: " + ", ".join(m[0] for m in made))
        print("About %d tokens instead of %d for every picture on its own (estimate)." % (sum(m[1] for m in made), full))


if __name__ == "__main__":
    main()
