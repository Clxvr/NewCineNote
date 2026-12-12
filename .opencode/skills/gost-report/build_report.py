#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""Сборка отчёта CineNote по практической работе (.docx, ГОСТ).

Использование:
    python .opencode/skills/gost-report/build_report.py .tmp_screens/report_data.json

Скрипт копирует образец отчёта № 21 (титульный лист, стили, разметку
страницы), заменяет номер работы и тему, затем добавляет разделы, блоки
кода, рисунки с подписями «Рис. X. Название» и нумерацию страниц.

Минимальная структура JSON:
{
  "work_number": 22,
  "title": "Двадцать второй День разработки",
  "intro": ["Целью ... являлось ..."],
  "sections": [
    {
      "heading": "1. Название раздела (File.cs), рис. 1.",
      "paragraphs": ["Текст раздела."],
      "code": [{"caption": "1. Файл CineNote/File.cs", "content": "..."}],
      "images": [{"path": "shot.png", "caption": "Название рисунка"}]
    }
  ],
  "testing": {"heading": "7. Тестирование и результаты",
               "paragraphs": ["..."]},
  "conclusion": {"heading": "Вывод:", "text": "..."},
  "listing": [{"caption": "1. Файл CineNote/File.cs", "content": "..."}]
}

Вместо отдельных массивов можно использовать "blocks" с типами
paragraph / heading / code / image / table / page_break — порядок сохраняется.
Листинг по умолчанию печатается обычным текстом (Times New Roman 11 pt) без
рамок и заливки; blocks типа "code" и "listing_style": "code" включают
оформление кодовым блоком. Пути к рисункам разрешаются относительно JSON-файла,
затем рабочей папки и корня проекта. Скрипт рассчитан на запуск из корня
проекта CineNote.
"""
from __future__ import annotations

import argparse
import json
import re
import shutil
import sys
from pathlib import Path

SKILL_DIR = Path(__file__).resolve().parent

# Кириллица в консоли Windows иначе обрывает вывод с UnicodeEncodeError.
for _stream in (sys.stdout, sys.stderr):
    try:
        _stream.reconfigure(encoding="utf-8", errors="replace")
    except Exception:  # noqa: BLE001 - старые обёртки потоков без reconfigure
        pass


def find_project_root() -> Path:
    """Ищет корень проекта вверх от текущей папки.

    Благодаря этому один и тот же build_report.py работает и из
    .opencode/skills/gost-report, и из глобальной папки
    ~/.config/opencode/skills/gost-report.
    """
    cwd = Path.cwd().resolve()
    for base in (cwd, *cwd.parents):
        if (base / "CineNote.sln").is_file() or (
            (base / "CineNote").is_dir() and (base / "ОБПРОЕКТЕ").is_dir()
        ):
            return base

    fallback = Path(__file__).resolve().parents[3]
    if (fallback / "ОБПРОЕКТЕ").is_dir():
        return fallback
    return cwd


PROJECT_ROOT = find_project_root()
REPORT_DIR = PROJECT_ROOT / "ОБПРОЕКТЕ"
TEMPLATE_NAME = "ОТЧЕТ ПО ПРАКТИЧЕСКОЙ РАБОТЕ № 21 CineNote Мурашко (ГОСТ).docx"
ASSET_TEMPLATE = SKILL_DIR / "assets" / "report-template.docx"
LEGACY_TEMPLATE = REPORT_DIR / TEMPLATE_NAME
DEFAULT_TEMPLATE = ASSET_TEMPLATE if ASSET_TEMPLATE.is_file() else LEGACY_TEMPLATE

try:
    from docx import Document
    from docx.enum.table import WD_TABLE_ALIGNMENT
    from docx.enum.text import WD_ALIGN_PARAGRAPH
    from docx.oxml import OxmlElement
    from docx.oxml.ns import qn
    from docx.shared import Cm, Pt
    from docx.text.paragraph import Paragraph
except ImportError:
    sys.exit(
        "Не найден python-docx. Установите зависимость:\n"
        "    python -m pip install python-docx"
    )

FONT = "Times New Roman"
MONO_FONT = "Consolas"
BODY_PT = 14
FIRST_LINE_CM = 1.25
LINE_SPACING = 1.5
MAX_IMG_W_CM = 15.5
MAX_IMG_H_CM = 21.0
PAGE_WIDTH_CM = 17.0

CAPTION_RE = re.compile(
    r"^(?:Рисунок|Рис\.?)\s*(?:[XxХх0-9]+)?\s*[–—\-.:]\s*(.+)$",
    re.IGNORECASE,
)


# --------------------------------------------------------------------------- #
#  Низкоуровневое форматирование
# --------------------------------------------------------------------------- #
def set_run(run, *, font: str = FONT, size: float = BODY_PT,
            bold: bool | None = None, italic: bool | None = None) -> None:
    run.font.name = font
    run.font.size = Pt(size)
    if bold is not None:
        run.bold = bold
    if italic is not None:
        run.italic = italic
    rpr = run._element.get_or_add_rPr()
    rfonts = rpr.find(qn("w:rFonts"))
    if rfonts is None:
        rfonts = OxmlElement("w:rFonts")
        rpr.insert(0, rfonts)
    for attr in ("w:ascii", "w:hAnsi", "w:eastAsia", "w:cs"):
        rfonts.set(qn(attr), font)


def style_paragraph(p, *, align=WD_ALIGN_PARAGRAPH.JUSTIFY,
                    first_line_cm: float | None = FIRST_LINE_CM,
                    before: float = 0, after: float = 0,
                    line: float = LINE_SPACING,
                    keep_next: bool = False,
                    keep_together: bool = False) -> None:
    pf = p.paragraph_format
    pf.alignment = align
    if first_line_cm is not None:
        pf.first_line_indent = Cm(first_line_cm)
    pf.space_before = Pt(before)
    pf.space_after = Pt(after)
    pf.line_spacing = line
    pf.keep_with_next = keep_next
    pf.keep_together = keep_together


def add_paragraph(doc, text: str = "", *, bold: bool = False,
                  align=WD_ALIGN_PARAGRAPH.JUSTIFY,
                  first_line_cm: float | None = FIRST_LINE_CM,
                  before: float = 0, after: float = 0,
                  line: float = LINE_SPACING,
                  keep_next: bool = False,
                  keep_together: bool = False):
    p = doc.add_paragraph()
    style_paragraph(p, align=align, first_line_cm=first_line_cm,
                    before=before, after=after, line=line,
                    keep_next=keep_next, keep_together=keep_together)
    run = p.add_run(text)
    set_run(run, bold=bold)
    return p


def add_heading(doc, text: str, *, centered: bool = False):
    return add_paragraph(
        doc, text, bold=True,
        align=WD_ALIGN_PARAGRAPH.CENTER if centered else WD_ALIGN_PARAGRAPH.JUSTIFY,
        first_line_cm=0 if centered else FIRST_LINE_CM,
        before=10, after=4, keep_next=True,
    )


def replace_paragraph_text(p, text: str, *, bold: bool | None = None) -> None:
    """Очищает абзац, сохраняя pPr (отступы, выравнивание, разрыв страницы)."""
    for child in list(p._p):
        if child.tag != qn("w:pPr"):
            p._p.remove(child)
    run = p.add_run(text)
    set_run(run, bold=bold)


# --------------------------------------------------------------------------- #
#  Титульный лист и удаление старого содержимого
# --------------------------------------------------------------------------- #
def find_paragraph(doc, needle: str):
    needle = needle.lower()
    for p in doc.paragraphs:
        if needle in p.text.lower():
            return p
    return None


def find_content_start(doc):
    """Первый абзац после титульных таблиц с принудительным разрывом страницы."""
    body = doc.element.body
    seen_table = False
    for el in body.iterchildren():
        if el.tag == qn("w:tbl"):
            seen_table = True
        elif el.tag == qn("w:p") and seen_table:
            ppr = el.find(qn("w:pPr"))
            if ppr is None or ppr.find(qn("w:pageBreakBefore")) is None:
                continue
            text = "".join(t.text or "" for t in el.findall(".//" + qn("w:t")))
            if text.strip():
                return Paragraph(el, doc)
    return None


def remove_content_after(doc, start_el) -> None:
    body = doc.element.body
    sect_pr = body.find(qn("w:sectPr"))
    node = start_el.getnext()
    while node is not None and node is not sect_pr:
        nxt = node.getnext()
        body.remove(node)
        node = nxt


def prune_unused_images(doc) -> None:
    """Удаляет из пакета картинки старого отчёта, которые больше не выводятся."""
    used = {
        blip.get(qn("r:embed"))
        for blip in doc.element.body.iter(qn("a:blip"))
        if blip.get(qn("r:embed"))
    }
    for rel in list(doc.part.rels.values()):
        if rel.reltype.endswith("/image") and rel.rId not in used:
            doc.part.drop_rel(rel.rId)


def strip_old_drawings(doc, start_el) -> None:
    """Убирает рисунки образца, оставшиеся после начала содержания.

    Если в шаблоне картинка стояла в собственном абзаце рядом с заголовком,
    она может пережить удаление текста и сбить счёт картинок в check_report.
    """
    body = doc.element.body
    node = start_el
    while node is not None:
        for drawing in list(node.iter(qn("w:drawing"))):
            drawing.getparent().remove(drawing)
        node = node.getnext()


# --------------------------------------------------------------------------- #
#  Блоки кода
# --------------------------------------------------------------------------- #
def set_table_borders(table, color: str = "A6A6A6", size: str = "4") -> None:
    tbl_pr = table._tbl.tblPr
    borders = OxmlElement("w:tblBorders")
    for edge in ("top", "left", "bottom", "right", "insideH", "insideV"):
        el = OxmlElement("w:" + edge)
        el.set(qn("w:val"), "single")
        el.set(qn("w:sz"), size)
        el.set(qn("w:space"), "0")
        el.set(qn("w:color"), color)
        borders.append(el)
    # Порядок элементов tblPr по схеме OOXML: borders идут до layout/look.
    tbl_pr.insert_element_before(
        borders, "w:shd", "w:tblLayout", "w:tblCellMar",
        "w:tblLook", "w:tblCaption", "w:tblDescription",
    )


def set_table_width(table, width_cm: float = PAGE_WIDTH_CM) -> None:
    tbl_pr = table._tbl.tblPr
    tbl_w = tbl_pr.find(qn("w:tblW"))
    if tbl_w is None:
        tbl_w = OxmlElement("w:tblW")
        tbl_pr.insert_element_before(
            tbl_w, "w:jc", "w:tblCellSpacing", "w:tblInd", "w:tblBorders",
            "w:shd", "w:tblLayout", "w:tblCellMar", "w:tblLook",
        )
    tbl_w.set(qn("w:w"), str(int(Cm(width_cm).twips)))
    tbl_w.set(qn("w:type"), "dxa")
    table.autofit = False
    table.alignment = WD_TABLE_ALIGNMENT.LEFT
    table.columns[0].width = Cm(width_cm)
    table.cell(0, 0).width = Cm(width_cm)


def shade_cell(cell, fill: str = "F7F7F7") -> None:
    tc_pr = cell._tc.get_or_add_tcPr()
    shd = OxmlElement("w:shd")
    shd.set(qn("w:val"), "clear")
    shd.set(qn("w:color"), "auto")
    shd.set(qn("w:fill"), fill)
    tc_pr.append(shd)


def set_cell_margins(cell, top: int = 80, left: int = 120,
                     bottom: int = 80, right: int = 120) -> None:
    tc_pr = cell._tc.get_or_add_tcPr()
    tc_mar = tc_pr.find(qn("w:tcMar"))
    if tc_mar is None:
        tc_mar = OxmlElement("w:tcMar")
        tc_pr.append(tc_mar)
    for tag, value in (("w:top", top), ("w:left", left),
                       ("w:bottom", bottom), ("w:right", right)):
        el = OxmlElement(tag)
        el.set(qn("w:w"), str(value))
        el.set(qn("w:type"), "dxa")
        tc_mar.append(el)


def add_plain_listing(doc, caption: str, content) -> None:
    """Листинг обычным текстом: без рамок, заливки и таблиц."""
    if caption:
        add_paragraph(doc, caption, bold=True, align=WD_ALIGN_PARAGRAPH.LEFT,
                      first_line_cm=0, before=10, after=4, line=1.0,
                      keep_next=True)

    text = content if isinstance(content, str) else "\n".join(content or [])
    for line in text.splitlines():
        p = doc.add_paragraph()
        style_paragraph(p, align=WD_ALIGN_PARAGRAPH.LEFT, first_line_cm=0,
                        before=0, after=0, line=1.0)
        run = p.add_run(line)
        set_run(run, size=11)


def add_code_block(doc, caption: str, content) -> None:
    """Код в рамке: моноширинный шрифт, светлый фон, без отступов."""
    if caption:
        add_paragraph(doc, caption, bold=True, before=8, after=4,
                      keep_next=True)

    if isinstance(content, str):
        lines = content.splitlines()
    else:
        lines = [str(line) for line in (content or [])]
    if not lines:
        lines = [""]

    table = doc.add_table(rows=1, cols=1)
    set_table_width(table)
    set_table_borders(table)
    cell = table.cell(0, 0)
    shade_cell(cell)
    set_cell_margins(cell)

    first = cell.paragraphs[0]
    for index, line in enumerate(lines):
        p = first if index == 0 else cell.add_paragraph()
        pf = p.paragraph_format
        pf.alignment = WD_ALIGN_PARAGRAPH.LEFT
        pf.first_line_indent = Cm(0)
        pf.left_indent = Cm(0)
        pf.space_before = Pt(0)
        pf.space_after = Pt(0)
        pf.line_spacing = 1.0
        run = p.add_run(line if line else " ")
        set_run(run, font=MONO_FONT, size=11, bold=False)

    spacer = doc.add_paragraph()
    style_paragraph(spacer, first_line_cm=0, line=1.0)
    spacer.add_run(" ").font.size = Pt(6)


# --------------------------------------------------------------------------- #
#  Рисунки
# --------------------------------------------------------------------------- #
def format_caption(caption: str, number: int) -> str:
    text = (caption or "Скриншот").strip()
    match = CAPTION_RE.match(text)
    name = match.group(1).strip() if match else text
    return f"Рис. {number}. {name}"


def resolve_image_path(raw: str, base_dir: Path) -> Path | None:
    path = Path(raw)
    candidates = [path] if path.is_absolute() else [
        base_dir / path,
        Path.cwd() / path,
        PROJECT_ROOT / path,
        REPORT_DIR / path,
    ]
    for candidate in candidates:
        if candidate.is_file():
            return candidate
    return None


def add_image(doc, path: Path, caption: str, number: int,
              width_cm: float | None = None) -> None:
    width = float(width_cm) if width_cm else MAX_IMG_W_CM
    try:
        from PIL import Image

        with Image.open(path) as image:
            img_w, img_h = image.size
        if img_w and img_h:
            height = width * img_h / img_w
            if height > MAX_IMG_H_CM:
                width = MAX_IMG_H_CM * img_w / img_h
    except Exception:
        pass

    p = doc.add_paragraph()
    style_paragraph(p, align=WD_ALIGN_PARAGRAPH.CENTER, first_line_cm=0,
                    before=6, after=4, line=1.0, keep_next=True)
    p.add_run().add_picture(str(path), width=Cm(width))

    add_paragraph(doc, format_caption(caption, number),
                  align=WD_ALIGN_PARAGRAPH.CENTER, first_line_cm=0,
                  before=6, after=6, line=LINE_SPACING, keep_together=True)


# --------------------------------------------------------------------------- #
#  Нумерация страниц
# --------------------------------------------------------------------------- #
def add_page_numbers(doc) -> None:
    section = doc.sections[0]
    section.different_first_page_header_footer = True

    footer = section.footer
    p = footer.paragraphs[0] if footer.paragraphs else footer.add_paragraph()
    for run in list(p.runs):
        run._r.getparent().remove(run._r)
    p.alignment = WD_ALIGN_PARAGRAPH.CENTER
    p.paragraph_format.first_line_indent = Cm(0)
    p.paragraph_format.space_before = Pt(0)
    p.paragraph_format.space_after = Pt(0)

    field = OxmlElement("w:fldSimple")
    field.set(qn("w:instr"), "PAGE")
    run = OxmlElement("w:r")
    rpr = OxmlElement("w:rPr")
    rfonts = OxmlElement("w:rFonts")
    for attr in ("w:ascii", "w:hAnsi", "w:eastAsia", "w:cs"):
        rfonts.set(qn(attr), FONT)
    size = OxmlElement("w:sz")
    size.set(qn("w:val"), str(BODY_PT * 2))
    rpr.append(rfonts)
    rpr.append(size)
    run.append(rpr)
    text = OxmlElement("w:t")
    text.text = "1"
    run.append(text)
    field.append(run)
    p._p.append(field)

    # Первая страница (титульный лист) — без номера.
    for para in section.first_page_footer.paragraphs:
        for run in list(para.runs):
            run._r.getparent().remove(run._r)

    # Заставляем Word пересчитать PAGE при открытии.
    settings = doc.settings.element
    update = OxmlElement("w:updateFields")
    update.set(qn("w:val"), "true")
    compat = settings.find(qn("w:compat"))
    if compat is not None:
        compat.addprevious(update)
    else:
        settings.append(update)


def add_data_table(doc, *, caption: str = "", columns, rows,
                   widths=None, font_pt: float = 8.0,
                   header_fill: str = "EFEFEF") -> None:
    """Таблица данных: рамки, шапка с фоном, повтор шапки на новой странице."""
    if caption:
        add_paragraph(doc, caption, bold=True, align=WD_ALIGN_PARAGRAPH.LEFT,
                      first_line_cm=0, before=10, after=4, line=1.0,
                      keep_next=True)

    col_count = len(columns)
    table = doc.add_table(rows=1 + len(rows), cols=col_count)
    set_table_borders(table)
    set_table_width(table, PAGE_WIDTH_CM)

    if not widths:
        widths = [1.0] * col_count
    scale = PAGE_WIDTH_CM / sum(widths)
    widths = [w * scale for w in widths]

    def fill_cell(cell, text, *, bold=False,
                  align=WD_ALIGN_PARAGRAPH.LEFT) -> None:
        p = cell.paragraphs[0]
        style_paragraph(p, align=align, first_line_cm=0,
                        before=2, after=2, line=1.0)
        run = p.add_run(str(text))
        set_run(run, size=font_pt, bold=bold)
        set_cell_margins(cell, top=40, left=70, bottom=40, right=70)

    for index, name in enumerate(columns):
        cell = table.rows[0].cells[index]
        fill_cell(cell, name, bold=True, align=WD_ALIGN_PARAGRAPH.CENTER)
        shade_cell(cell, header_fill)

    for row_index, row in enumerate(rows, start=1):
        for col_index in range(col_count):
            value = row[col_index] if col_index < len(row) else ""
            fill_cell(table.rows[row_index].cells[col_index], value)

    for row in table.rows:
        for col_index, cell in enumerate(row.cells):
            cell.width = Cm(widths[col_index])

    header_props = table.rows[0]._tr.get_or_add_trPr()
    header_props.append(OxmlElement("w:tblHeader"))

    spacer = doc.add_paragraph()
    style_paragraph(spacer, first_line_cm=0, line=1.0)


# --------------------------------------------------------------------------- #
#  Рендер структуры отчёта
# --------------------------------------------------------------------------- #
def section_blocks(section: dict) -> list:
    if "blocks" in section:
        return section["blocks"] or []
    blocks = []
    for item in section.get("paragraphs") or []:
        blocks.append({"type": "paragraph", "text": item} if isinstance(item, str)
                      else {"type": "paragraph", **item})
    for item in section.get("code") or []:
        blocks.append({"type": "code", **item})
    for item in section.get("images") or []:
        blocks.append({"type": "image", **item})
    return blocks


def render_blocks(doc, blocks, figure_number: int, base_dir: Path) -> int:
    for block in blocks or []:
        if isinstance(block, str):
            block = {"type": "paragraph", "text": block}
        kind = block.get("type", "paragraph")

        if kind == "paragraph":
            add_paragraph(doc, block.get("text", ""),
                          bold=bool(block.get("bold", False)))
        elif kind == "heading":
            add_heading(doc, block.get("text", ""))
        elif kind == "code":
            add_code_block(doc, block.get("caption", ""),
                           block.get("content", ""))
        elif kind == "image":
            path = resolve_image_path(block.get("path", ""), base_dir)
            if path is None:
                print(f"  ! рисунок не найден: {block.get('path')!r} — пропущен")
                continue
            figure_number += 1
            add_image(doc, path,
                      block.get("caption") or path.stem,
                      figure_number, block.get("width_cm"))
        elif kind == "page_break":
            doc.add_page_break()
        elif kind == "table":
            add_data_table(doc,
                           caption=block.get("caption", ""),
                           columns=block.get("columns") or [],
                           rows=block.get("rows") or [],
                           widths=block.get("widths"),
                           font_pt=float(block.get("font_pt", 8)))
    return figure_number


# --------------------------------------------------------------------------- #
#  Поиск шаблона и итогового файла
# --------------------------------------------------------------------------- #
def resolve_template(raw, base_dir: Path) -> Path:
    if raw:
        path = Path(raw)
        candidates = [path] if path.is_absolute() else [
            base_dir / path, Path.cwd() / path,
            PROJECT_ROOT / path, REPORT_DIR / path,
        ]
        for candidate in candidates:
            if candidate.is_file():
                return candidate

    if DEFAULT_TEMPLATE.is_file():
        return DEFAULT_TEMPLATE

    candidates = [
        p for p in REPORT_DIR.glob("*.docx")
        if not p.name.startswith("~$") and "CineNote" in p.name
    ]
    if candidates:
        candidates.sort(key=lambda p: ("21" not in p.name,
                                       "ГОСТ" not in p.name, p.name))
        return candidates[0]

    raise FileNotFoundError(
        f"Шаблон отчёта не найден: {DEFAULT_TEMPLATE}"
    )


def resolve_output(raw, number: str) -> Path:
    if raw:
        path = Path(raw)
        return path if path.is_absolute() else REPORT_DIR / path
    return REPORT_DIR / (
        f"ОТЧЕТ ПО ПРАКТИЧЕСКОЙ РАБОТЕ № {number} "
        "CineNote Мурашко (ГОСТ).docx"
    )


# --------------------------------------------------------------------------- #
#  Сборка
# --------------------------------------------------------------------------- #
def build(json_path: Path) -> Path:
    data = json.loads(json_path.read_text(encoding="utf-8-sig"))
    base_dir = json_path.resolve().parent

    number = str(data.get("work_number") or data.get("number") or "").strip()
    title = str(data.get("title") or data.get("theme")
                or data.get("topic") or "").strip()
    if not number:
        raise ValueError("В JSON не указан work_number (номер работы).")
    if not title:
        raise ValueError("В JSON не указан title (тема/заголовок работы).")

    template = resolve_template(data.get("template"), base_dir)
    output = resolve_output(data.get("output"), number)
    if output.suffix.lower() != ".docx":
        output = output.with_suffix(".docx")
    output.parent.mkdir(parents=True, exist_ok=True)

    temp = output.with_name(output.stem + ".tmp" + output.suffix)
    shutil.copy2(template, temp)
    try:
        doc = Document(temp)

        # 1. Номер работы на титульном листе.
        title_paragraph = find_paragraph(doc, "ОТЧЕТ ПО ПРАКТИЧЕСКОЙ РАБОТЕ")
        if title_paragraph is not None:
            replace_paragraph_text(
                title_paragraph,
                f"ОТЧЕТ ПО ПРАКТИЧЕСКОЙ РАБОТЕ № {number}",
                bold=True,
            )

        # 2. Находим заголовок содержания и удаляем старый текст отчёта.
        start = find_content_start(doc)
        if start is None:
            raise ValueError(
                "Не удалось найти начало содержания после титульного листа. "
                "Проверьте, что шаблон содержит абзац с разрывом страницы."
            )
        remove_content_after(doc, start._p)
        strip_old_drawings(doc, start._p)
        prune_unused_images(doc)
        replace_paragraph_text(start, title, bold=True)

        # 3. Вступление.
        figure = 0
        intro = data.get("intro")
        if intro is None:
            intro = data.get("goal")
        if intro:
            if isinstance(intro, str):
                intro = [intro]
            figure = render_blocks(doc, intro, figure, base_dir)

        # 4. Разделы.
        for section in data.get("sections") or []:
            heading = section.get("heading")
            if heading:
                add_heading(doc, heading)
            figure = render_blocks(
                doc, section_blocks(section), figure, base_dir
            )

        # 5. Тестирование (необязательный блок).
        testing = data.get("testing")
        if testing:
            if isinstance(testing, str):
                testing = {"text": testing}
            add_heading(doc, testing.get("heading",
                                         "Тестирование и результаты"))
            figure = render_blocks(
                doc, section_blocks(testing), figure, base_dir
            )

        # 6. Вывод.
        conclusion = data.get("conclusion")
        if conclusion:
            if isinstance(conclusion, str):
                conclusion = {"text": conclusion}
            add_heading(doc, conclusion.get("heading", "Вывод:"))
            figure = render_blocks(
                doc, section_blocks(conclusion), figure, base_dir
            )

        # 7. Листинг.
        listing = data.get("listing") or []
        if listing:
            add_paragraph(doc, "Листинг:", bold=True,
                          align=WD_ALIGN_PARAGRAPH.CENTER,
                          first_line_cm=0, before=12, after=6)
            plain_listing = data.get("listing_style", "plain") != "code"
            for item in listing:
                if isinstance(item, str):
                    caption, content = "", item
                else:
                    caption, content = item.get("caption", ""), item.get("content", "")
                if plain_listing:
                    add_plain_listing(doc, caption, content)
                else:
                    add_code_block(doc, caption, content)

        # 8. Нумерация страниц и сохранение.
        add_page_numbers(doc)
        doc.save(output)
    finally:
        if temp.exists():
            temp.unlink()

    return output


def main() -> None:
    parser = argparse.ArgumentParser(
        description="Сборка отчёта CineNote по ГОСТ из JSON."
    )
    parser.add_argument(
        "json", nargs="?", default="report_data.json",
        help="путь к report_data.json (по умолчанию report_data.json)",
    )
    args = parser.parse_args()

    json_path = Path(args.json)
    if not json_path.is_file():
        sys.exit(f"Файл данных не найден: {json_path}")

    try:
        output = build(json_path)
    except Exception as exc:  # noqa: BLE001 - нужен понятный вывод
        sys.exit(f"Ошибка сборки отчёта: {exc}")

    print(f"Отчёт сохранён: {output}")


if __name__ == "__main__":
    main()
