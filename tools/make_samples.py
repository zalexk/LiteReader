#!/usr/bin/env python3
"""生成 LiteReader 的测试 PDF（纯 Python，无第三方依赖）。

用法: python tools/make_samples.py [输出目录]
默认输出到 samples/。
"""
import os
import sys


def pdf_escape(text):
    return text.replace("\\", "\\\\").replace("(", "\\(").replace(")", "\\)")


def page_content(width, height, index, total, label, accent):
    """一页内容：标题文字 + 顶条 + 四角色块，便于肉眼确认方向和裁切。"""
    ops = []
    ops.append("1 1 1 rg 0 0 %g %g re f" % (width, height))
    # 顶部色条
    ops.append("%.3f %.3f %.3f rg 0 %g %g 40 re f" % (accent[0], accent[1], accent[2], height - 40, width))
    # 四角小方块（左上红、右上绿、左下蓝、右下黄）
    ops.append("1 0 0 rg 0 %g 60 60 re f" % (height - 100))
    ops.append("0 0.6 0 rg %g %g 60 60 re f" % (width - 60, height - 100))
    ops.append("0 0 1 rg 0 0 60 60 re f")
    ops.append("1 0.8 0 rg %g 0 60 60 re f" % (width - 60))
    # 标题
    ops.append("0 0 0 rg BT /F1 40 Tf 60 %g Td (%s) Tj ET" % (height * 0.62, pdf_escape(label)))
    ops.append("0 0 0 rg BT /F1 22 Tf 60 %g Td (page %d / %d   %g x %g pt) Tj ET"
               % (height * 0.52, index + 1, total, width, height))
    ops.append("0 0 0 rg BT /F1 20 Tf 60 %g Td (LiteReader sample - selectable text) Tj ET" % (height * 0.42))
    return "\n".join(ops).encode("latin-1")


def build_pdf(path, pages, title="LiteReader sample"):
    """pages: list of dict(w, h, rotate, content[bytes])"""
    objects = [None]  # 1-based

    def add(body):
        objects.append(body)
        return len(objects) - 1

    catalog_id = add(b"")
    pages_id = add(b"")
    font_id = add(b"<< /Type /Font /Subtype /Type1 /BaseFont /Helvetica /Encoding /WinAnsiEncoding >>")

    kids = []
    for page in pages:
        content = page["content"]
        content_id = add(("<< /Length %d >>\nstream\n" % len(content)).encode("latin-1")
                         + content + b"\nendstream")
        page_dict = ("<< /Type /Page /Parent %d 0 R /MediaBox [0 0 %g %g] "
                     "/Resources << /Font << /F1 %d 0 R >> >> /Contents %d 0 R"
                     % (pages_id, page["w"], page["h"], font_id, content_id))
        if page.get("rotate"):
            page_dict += " /Rotate %d" % page["rotate"]
        page_dict += " >>"
        kids.append(add(page_dict.encode("latin-1")))

    objects[catalog_id] = ("<< /Type /Catalog /Pages %d 0 R >>" % pages_id).encode("latin-1")
    objects[pages_id] = ("<< /Type /Pages /Kids [%s] /Count %d >>"
                         % (" ".join("%d 0 R" % k for k in kids), len(kids))).encode("latin-1")

    out = bytearray()
    out += b"%PDF-1.7\n%\xe2\xe3\xcf\xd3\n"
    offsets = [0] * (len(objects))
    for index in range(1, len(objects)):
        offsets[index] = len(out)
        out += ("%d 0 obj\n" % index).encode("latin-1")
        out += objects[index]
        out += b"\nendobj\n"

    xref_at = len(out)
    out += ("xref\n0 %d\n" % len(objects)).encode("latin-1")
    out += b"0000000000 65535 f \n"
    for index in range(1, len(objects)):
        out += ("%010d 00000 n \n" % offsets[index]).encode("latin-1")
    out += ("trailer\n<< /Size %d /Root %d 0 R /Info << /Title (%s) /Producer (LiteReader samples) >> >>\n"
            "startxref\n%d\n%%%%EOF\n" % (len(objects), catalog_id, pdf_escape(title), xref_at)).encode("latin-1")

    with open(path, "wb") as handle:
        handle.write(out)
    return len(pages)


def main():
    out_dir = sys.argv[1] if len(sys.argv) > 1 else "samples"
    os.makedirs(out_dir, exist_ok=True)
    accents = [(0.86, 0.22, 0.22), (0.18, 0.52, 0.86), (0.24, 0.66, 0.36)]

    # 4:3 三页
    pages = []
    for i in range(3):
        pages.append({"w": 800, "h": 600,
                      "content": page_content(800, 600, i, 3, "4:3  slide %d" % (i + 1), accents[i % 3])})
    print("4x3-text.pdf      ", build_pdf(os.path.join(out_dir, "4x3-text.pdf"), pages, "4:3 samples"))

    # 16:9 两页
    pages = []
    for i in range(2):
        pages.append({"w": 1280, "h": 720,
                      "content": page_content(1280, 720, i, 2, "16:9  wide %d" % (i + 1), accents[(i + 1) % 3])})
    print("16x9-wide.pdf     ", build_pdf(os.path.join(out_dir, "16x9-wide.pdf"), pages, "16:9 samples"))

    # A4 20 页（滚动性能）
    pages = []
    for i in range(20):
        pages.append({"w": 595, "h": 842,
                      "content": page_content(595, 842, i, 20, "A4  page %d" % (i + 1), accents[i % 3])})
    print("a4-20pages.pdf    ", build_pdf(os.path.join(out_dir, "a4-20pages.pdf"), pages, "A4 20 pages"))

    # 旋转页
    pages = []
    for rotation in (0, 90, 180, 270):
        pages.append({"w": 400, "h": 300, "rotate": rotation,
                      "content": page_content(400, 300, rotation // 90, 4,
                                              "rotate %d" % rotation, accents[rotation // 90 % 3])})
    print("rotated.pdf       ", build_pdf(os.path.join(out_dir, "rotated.pdf"), pages, "rotation samples"))


if __name__ == "__main__":
    main()
