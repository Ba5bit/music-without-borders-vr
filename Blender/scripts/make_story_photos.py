"""Real photos for the story screens of the Unity museum, from Wikimedia Commons.
Usage: python make_story_photos.py <Assets/MusicWithoutBorders> <folder for the originals> [slide names]     needs pillow
Downloads an original only if it is not in the folder yet, frames it 16:10 and writes Resources/Stories/<slide>.png.
Authors and licences are in Docs/PHOTO_CREDITS.md and on the slides (stories.json): change them when you change a photo."""
import sys, os, json, urllib.request, urllib.parse
from PIL import Image, ImageFilter

# slide: (file on Commons, top edge of the frame as a part of the photo's height). The text covers the lower third of a slide,
# so a frame may run past the bottom of the photo: the last line of the photo is stretched and blurred to fill it.
PHOTOS = {
    "KZ_1": ("SB - Kazakh man on horse with golden eagle 1911-1914.jpg", .12),
    "KZ_2": ("Traditional costume for Nowruz.JPG", .05),
    "KZ_3": ("IMG 3264 Korkyt Ata, Kazakhstan (37039340913).jpg", .06),
    "KZ_4": ("Айтыс. Шымкент қаласы.jpg", .27),
    "KZ_5": ("Оркестр казахских народных инструментов им. М.Тулебаева.jpg", .20),
    "KR_1": ("제5회 궁중문화축전 종묘제례악.jpg", .38),
    "KR_2": ("거문고 (Geomungo).jpg", 0),
    "KR_3": ("Bell of King Seongdeok.jpg", .16),
    "KR_4": ("World Pansori Festival (20231107, Jung-gu, Seoul) 02.jpg", .08),
    "KR_5": ("Jhk (10)새재.jpg", .30),
    "VN_1": ("Dong Son Bronze Drum 13.jpg", .12),
    "VN_2": ("Nhã nhạc cung đình Huế.JPG", .10),
    "VN_3": ("Quan Ho-Ensemble.JPG", .22),
    "VN_4": ("Trống cơm và đàn bầu trong hát Xẩm.jpg", .14),
    "VN_5": ("Ban nhạc đờn ca tài tử Sài Gòn (1911).jpeg", .18),
}
W, H = 1600, 1000


def fetch(url):
    return urllib.request.urlopen(urllib.request.Request(url, headers={"User-Agent": "MuseumSlides/1.0"}), timeout=60).read()


def original(name, title, folder):
    path = os.path.join(folder, name + ".jpg")
    if not os.path.exists(path):
        q = dict(action="query", format="json", formatversion=2, titles="File:" + title, prop="imageinfo", iiprop="url|size", iiurlwidth=1920)
        i = json.loads(fetch("https://commons.wikimedia.org/w/api.php?" + urllib.parse.urlencode(q)))["query"]["pages"][0]["imageinfo"][0]
        with open(path, "wb") as f: f.write(fetch(i["thumburl"] if i["width"] > 1920 else i["url"]))
    return Image.open(path).convert("RGB")


def frame(im, top):
    im = im.resize((W, round(im.height * W / im.width)), Image.LANCZOS); y = round(top * im.height)
    out = Image.new("RGB", (W, H)); part = im.crop((0, y, W, min(im.height, y + H))); out.paste(part, (0, 0))
    gap = H - part.height
    if gap > 0:
        edge = part.crop((0, part.height - 12, W, part.height)).resize((W, 1), Image.BOX).resize((W, gap))
        out.paste(edge.filter(ImageFilter.GaussianBlur(40)), (0, part.height))
        soft = out.filter(ImageFilter.GaussianBlur(30)); fade = Image.new("L", (1, H), 0)  # blend the seam
        for k in range(H): fade.putpixel((0, k), max(0, min(255, int((k - part.height + 70) / 70 * 255))))
        out.paste(soft, (0, 0), fade.resize((W, H)))
    return out


if __name__ == "__main__":
    root, folder, only = sys.argv[1], sys.argv[2], sys.argv[3:]
    os.makedirs(folder, exist_ok=True)
    for name, (title, top) in PHOTOS.items():
        if only and name not in only: continue
        frame(original(name, title, folder), top).save(os.path.join(root, "Resources", "Stories", name + ".png"), optimize=True)
