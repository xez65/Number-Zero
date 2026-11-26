"""Build the approved independent narrative manuscript without touching game files."""
from pathlib import Path
import re
import json
from docx import Document
from docx.shared import Mm, Pt, RGBColor
from docx.enum.text import WD_ALIGN_PARAGRAPH
from docx.oxml import OxmlElement
from docx.oxml.ns import qn

ROOT = Path(__file__).resolve().parents[1]
SOURCE = ROOT / '霓虹茶舍_四日篇完整互动剧本_乐奈版.md'
OUTPUT = SOURCE.with_suffix('.docx')


def font(style, east_asia='宋体', size=11, bold=False):
    style.font.name = 'Calibri'
    style.font.size = Pt(size)
    style.font.bold = bold
    style.font.color.rgb = RGBColor(0, 0, 0)
    rpr = style.element.get_or_add_rPr()
    fonts = rpr.find(qn('w:rFonts'))
    if fonts is None:
        fonts = OxmlElement('w:rFonts')
        rpr.insert(0, fonts)
    fonts.set(qn('w:eastAsia'), east_asia)


def runs(paragraph, text):
    for i, part in enumerate(re.split(r'(\*\*.*?\*\*|`[^`]+`)', text)):
        if not part:
            continue
        if part.startswith('**'):
            r = paragraph.add_run(part[2:-2])
            r.bold = True
        elif part.startswith('`'):
            paragraph.add_run(part[1:-1])
        else:
            paragraph.add_run(part)


def make_table(doc, lines):
    records = [[c.strip() for c in x.strip().strip('|').split('|')] for x in lines]
    records = [records[0], *records[2:]]
    table = doc.add_table(rows=0, cols=len(records[0]))
    table.autofit = False
    widths = [Mm(35), Mm(55), Mm(76)]
    for col, width in zip(table.columns, widths):
        col.width = width
    props = table._tbl.tblPr
    borders = OxmlElement('w:tblBorders')
    for name in ['top', 'left', 'bottom', 'right', 'insideH', 'insideV']:
        border = OxmlElement('w:' + name)
        for key, value in {'val': 'single', 'sz': '4', 'color': 'D9D9D9'}.items():
            border.set(qn('w:' + key), value)
        borders.append(border)
    props.append(borders)
    margins = OxmlElement('w:tblCellMar')
    for name, value in [('top', '80'), ('bottom', '80'), ('left', '100'), ('right', '100')]:
        el = OxmlElement('w:' + name)
        el.set(qn('w:w'), value)
        el.set(qn('w:type'), 'dxa')
        margins.append(el)
    props.append(margins)
    for index, record in enumerate(records):
        row = table.add_row()
        rowprop = row._tr.get_or_add_trPr()
        rowprop.append(OxmlElement('w:cantSplit'))
        if index == 0:
            rowprop.append(OxmlElement('w:tblHeader'))
        for i, (cell, value) in enumerate(zip(row.cells, record)):
            cell.width = widths[i]
            tcpr = cell._tc.get_or_add_tcPr()
            val = OxmlElement('w:vAlign')
            val.set(qn('w:val'), 'center')
            tcpr.append(val)
            if index == 0:
                shade = OxmlElement('w:shd')
                shade.set(qn('w:fill'), 'E9EEF3')
                tcpr.append(shade)
            p = cell.paragraphs[0]
            p.style = 'Script Table'
            p.paragraph_format.keep_with_next = index == 0
            runs(p, value)
            if index == 0:
                for r in p.runs:
                    r.bold = True
    doc.add_paragraph().paragraph_format.space_after = Pt(4)


def main():
    doc = Document()
    section = doc.sections[0]
    section.page_width, section.page_height = Mm(210), Mm(297)
    section.top_margin, section.bottom_margin = Mm(20), Mm(19)
    section.left_margin = section.right_margin = Mm(22)
    section.footer_distance = Mm(9)
    normal = doc.styles['Normal']
    font(normal)
    normal.paragraph_format.space_after = Pt(3)
    normal.paragraph_format.line_spacing = 1.18
    normal.paragraph_format.widow_control = True
    for name, size in [('Title', 24), ('Subtitle', 15), ('Heading 1', 17), ('Heading 2', 13)]:
        s = doc.styles[name]
        font(s, '黑体', size, name != 'Subtitle')
        s.paragraph_format.space_before = Pt(12 if name.startswith('Heading') else 0)
        s.paragraph_format.space_after = Pt(8)
        s.paragraph_format.keep_with_next = True
    for name, size, east in [('Script Direction', 10, '楷体'), ('Script Table', 10, '宋体')]:
        s = doc.styles.add_style(name, 1)
        font(s, east, size)
        s.paragraph_format.line_spacing = 1.15
        s.paragraph_format.space_after = Pt(4)
    doc.styles['Script Direction'].paragraph_format.keep_with_next = True
    doc.styles['Script Table'].paragraph_format.space_after = Pt(0)
    footer = section.footer.paragraphs[0]
    footer.alignment = WD_ALIGN_PARAGRAPH.CENTER
    r = footer.add_run()
    r.font.size = Pt(9)
    field = OxmlElement('w:fldSimple')
    field.set(qn('w:instr'), 'PAGE')
    r._r.addnext(field)
    lines = SOURCE.read_text(encoding='utf-8').splitlines()
    i = 0
    body_started = False
    while i < len(lines):
        line = lines[i].strip()
        if not line:
            i += 1
            continue
        if line.startswith('|'):
            block = []
            while i < len(lines) and lines[i].strip().startswith('|'):
                block.append(lines[i].strip())
                i += 1
            make_table(doc, block)
            continue
        if line.startswith('# '):
            doc.add_paragraph(line[2:], 'Title')
        elif line.startswith('## '):
            title = line[3:]
            p = doc.add_paragraph(title, 'Heading 1')
            p.paragraph_format.page_break_before = body_started and title != '序章 先把水烧开'
            body_started = True
        elif line.startswith('### '):
            doc.add_paragraph(line[4:], 'Heading 2')
        elif line.startswith('【') and line.endswith('】'):
            p = doc.add_paragraph(style='Script Direction')
            runs(p, line)
        elif not body_started:
            doc.add_paragraph(line, 'Subtitle')
        else:
            p = doc.add_paragraph()
            runs(p, line)
        i += 1
    doc.core_properties.title = '霓虹茶舍 四日篇完整互动剧本 乐奈版'
    doc.core_properties.subject = '灯火长安 四日篇互动剧本'
    doc.core_properties.language = 'zh-CN'
    doc.save(OUTPUT)
    print(json.dumps({'output': str(OUTPUT), 'paragraphs': len(doc.paragraphs), 'tables': len(doc.tables)}, ensure_ascii=False))


if __name__ == '__main__':
    main()
