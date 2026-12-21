#!/usr/bin/env python3
"""Lays documentation.md out as the olympiad asks: A4, Times New Roman 12, line spacing 1.5.

    python3 Docs/noit/build.py

Writes an editable .odt and the .pdf into Docs/noit/build/ (ignored by git). Needs LibreOffice.
Personal details come from personal.local.md; without it the PDF shows the placeholders.
Understands only what documentation.md uses: headings, paragraphs, bullets, tables, pictures and **bold**.
Written with Claude (AI).
"""
import base64
import re
import struct
import subprocess
from pathlib import Path
from xml.sax.saxutils import escape, quoteattr

HERE = Path(__file__).resolve().parent
OUT = HERE / "build"
TEXT_WIDTH_CM = 17.0


def personal():
    values = {}
    source = HERE / "personal.local.md"
    if not source.exists():
        source = HERE / "personal.example.md"
    for line in source.read_text(encoding="utf-8").splitlines():
        key, colon, value = line.partition(":")
        if colon:
            values[key.strip()] = value.strip()
    return values


def inline(text):
    parts = text.split("**")
    return "".join(
        f'<text:span text:style-name="Bold">{escape(part)}</text:span>' if i % 2 else escape(part)
        for i, part in enumerate(parts))


def paragraph(text, style="Body"):
    return f'<text:p text:style-name="{style}">{inline(text)}</text:p>'


def picture_size(path):
    if path.suffix == ".png":
        width, height = struct.unpack(">II", path.read_bytes()[16:24])
    else:
        head = path.read_text(encoding="utf-8")[:400]
        width, height = (float(re.search(rf'{side}="([\d.]+)"', head).group(1)) for side in ("width", "height"))
    return TEXT_WIDTH_CM, TEXT_WIDTH_CM * height / width


def picture(caption, path):
    width, height = picture_size(path)
    data = base64.b64encode(path.read_bytes()).decode("ascii")
    return (f'<text:p text:style-name="Picture"><draw:frame draw:name={quoteattr(caption)} '
            f'text:anchor-type="as-char" svg:width="{width:.2f}cm" svg:height="{height:.2f}cm">'
            f'<draw:image><office:binary-data>{data}</office:binary-data></draw:image></draw:frame></text:p>'
            + paragraph(caption, "Caption"))


def table(rows, number):
    columns = len(rows[0])
    body = [f'<table:table table:name="T{number}" table:style-name="Table">',
            f'<table:table-column table:number-columns-repeated="{columns}"/>']
    for index, row in enumerate(rows):
        body.append("<table:table-row>")
        for cell in row:
            text = f"**{cell}**" if index == 0 else cell
            body.append(f'<table:table-cell table:style-name="Cell">{paragraph(text, "CellText")}</table:table-cell>')
        body.append("</table:table-row>")
    body.append("</table:table>")
    return "".join(body)


def convert(markdown):
    out, rows, bullets, tables = [], [], [], 0

    def flush():
        nonlocal tables
        if rows:
            tables += 1
            out.append(table(rows, tables))
            rows.clear()
        if bullets:
            items = "".join(f"<text:list-item>{paragraph(b)}</text:list-item>" for b in bullets)
            out.append(f'<text:list text:style-name="Bullets">{items}</text:list>')
            bullets.clear()

    for line in markdown.splitlines():
        line = line.strip()
        if line.startswith("|"):
            cells = [c.strip() for c in line.strip("|").split("|")]
            if not all(set(c) <= set("-: ") for c in cells):
                rows.append(cells)
        elif line.startswith("- "):
            bullets.append(line[2:])
        else:
            flush()
            image = re.fullmatch(r"!\[(.*)\]\((.*)\)", line)
            heading = re.match(r"(#+) (.*)", line)
            if image:
                out.append(picture(image.group(1), HERE / image.group(2)))
            elif heading:
                level = len(heading.group(1))
                out.append(f'<text:h text:style-name="H{level}" text:outline-level="{level}">'
                           f"{inline(heading.group(2))}</text:h>")
            elif line:
                out.append(paragraph(line))
    flush()
    return "".join(out)


def style(name, text="", para="", family="paragraph"):
    para = f"<style:paragraph-properties {para}/>" if para else ""
    text = f"<style:text-properties {text}/>" if text else ""
    return f'<style:style style:name="{name}" style:family="{family}">{para}{text}</style:style>'


def font(size, bold=False):
    weight = ' fo:font-weight="bold" style:font-weight-complex="bold"' if bold else ""
    return (f'style:font-name="Times" fo:font-size="{size}pt" style:font-size-complex="{size}pt"'
            f'{weight} fo:language="bg" fo:country="BG"')


def document(body):
    spacing = 'fo:line-height="150%"'
    styles = "".join([
        style("Body", font(12), f'{spacing} fo:margin-bottom="0.2cm" fo:text-align="justify"'),
        style("H1", font(18, True), f'{spacing} fo:text-align="center" fo:margin-bottom="0.3cm"'),
        style("H2", font(14, True), f'{spacing} fo:margin-top="0.5cm" fo:keep-with-next="always"'),
        style("H3", font(12, True), f'{spacing} fo:margin-top="0.3cm" fo:keep-with-next="always"'),
        style("Picture", font(12), 'fo:text-align="center" fo:keep-with-next="always"'),
        style("Caption", font(12), f'{spacing} fo:text-align="center" fo:margin-bottom="0.4cm"'),
        style("CellText", font(12), spacing),
        style("Bold", 'fo:font-weight="bold"', family="text"),
        '<style:style style:name="Table" style:family="table"><style:table-properties '
        f'style:width="{TEXT_WIDTH_CM}cm" table:align="margins"/></style:style>',
        '<style:style style:name="Cell" style:family="table-cell"><style:table-cell-properties '
        'fo:border="0.5pt solid #000000" fo:padding="0.1cm"/></style:style>',
        '<text:list-style style:name="Bullets"><text:list-level-style-bullet text:level="1" text:bullet-char="•">'
        '<style:list-level-properties text:space-before="0.5cm" text:min-label-width="0.5cm"/>'
        "</text:list-level-style-bullet></text:list-style>",
    ])
    namespaces = " ".join(f'xmlns:{key}="urn:oasis:names:tc:opendocument:xmlns:{value}"' for key, value in {
        "office": "office:1.0", "style": "style:1.0", "text": "text:1.0", "table": "table:1.0",
        "draw": "drawing:1.0", "fo": "xsl-fo-compatible:1.0", "svg": "svg-compatible:1.0"}.items())
    return (
        '<?xml version="1.0" encoding="UTF-8"?>'
        f'<office:document {namespaces} office:version="1.3" office:mimetype="application/vnd.oasis.opendocument.text">'
        '<office:font-face-decls><style:font-face style:name="Times" svg:font-family="\'Times New Roman\'"/>'
        "</office:font-face-decls>"
        f"<office:automatic-styles>{styles}"
        '<style:page-layout style:name="A4"><style:page-layout-properties fo:page-width="21cm" '
        'fo:page-height="29.7cm" fo:margin="2cm"/></style:page-layout></office:automatic-styles>'
        '<office:master-styles><style:master-page style:name="Standard" style:page-layout-name="A4"/>'
        "</office:master-styles>"
        f"<office:body><office:text>{body}</office:text></office:body></office:document>")


def main():
    values = personal()
    markdown = (HERE / "documentation.md").read_text(encoding="utf-8")
    markdown = re.sub(r"\{\{(.+?)\}\}", lambda m: values.get(m.group(1), f"[{m.group(1)}]"), markdown)

    OUT.mkdir(exist_ok=True)
    name = values.get("регистрационен номер", "0000")
    source = OUT / f"{name}.fodt"
    source.write_text(document(convert(markdown)), encoding="utf-8")
    for kind in ("odt", "pdf"):
        subprocess.run(["soffice", "--headless", "--convert-to", kind, "--outdir", str(OUT), str(source)],
                       check=True, stdout=subprocess.DEVNULL)
    source.unlink()
    print(f"Wrote {OUT / name}.odt and .pdf")


if __name__ == "__main__":
    main()
