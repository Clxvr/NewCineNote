#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""Быстрая проверка структуры отчёта CineNote (.docx).

Использование:
    py .opencode/skills/gost-report/check_report.py "ОБПРОЕКТЕ/ОТЧЕТ ... .docx"

Проверяет заголовок, нумерованные разделы, подписи рисунков, наличие
изображений, «Вывод:» и «Листинг:». Не заменяет визуальную проверку в Word.
"""
from __future__ import annotations

import re
import sys
from pathlib import Path

# Кириллица в консоли Windows иначе обрывает вывод с UnicodeEncodeError.
for stream in (sys.stdout, sys.stderr):
    try:
        stream.reconfigure(encoding="utf-8", errors="replace")
    except Exception:  # noqa: BLE001 - старые обёртки потоков без reconfigure
        pass

try:
    from docx import Document
    from docx.oxml.ns import qn
    from docx.text.paragraph import Paragraph
except ImportError:
    sys.exit(
        "Не найден python-docx. Установите зависимость:\n"
        "    py -3.14 -m pip install python-docx"
    )

FIGURE_RE = re.compile(r"^(?:Рис\.|Рисунок)\s*(\d+)\s*[.\-–—]\s*(.+)$", re.IGNORECASE)
HEADING_RE = re.compile(r"^(\d+)\.\s+(.+)$")


def is_bold(paragraph) -> bool:
    return any(run.bold for run in paragraph.runs if run.text.strip())


def content_start_index(doc):
    """Индекс первого элемента содержания (после титульного листа)."""
    elements = list(doc.element.body.iterchildren())
    seen_table = False

    for index, element in enumerate(elements):
        tag = element.tag.split("}")[-1]
        if tag == "tbl":
            seen_table = True
        elif tag == "p" and seen_table:
            ppr = element.find(qn("w:pPr"))
            has_break = (
                ppr is not None
                and ppr.find(qn("w:pageBreakBefore")) is not None
            )
            text = "".join(
                t.text or "" for t in element.findall(".//" + qn("w:t"))
            )
            if has_break and text.strip():
                return index

    return None


def content_paragraphs(doc):
    """Абзацы содержания после титульного листа, в порядке документа.

    Начало содержания — первый непустой абзац с pageBreakBefore после
    титульных таблиц (так же, как его ищет build_report.py).
    """
    elements = list(doc.element.body.iterchildren())
    start_index = content_start_index(doc)

    if start_index is None:
        # Резервный вариант: первый непустой абзац после последней таблицы.
        last_table = -1
        for index, element in enumerate(elements):
            if element.tag == qn("w:tbl"):
                last_table = index
        for index in range(last_table + 1, len(elements)):
            element = elements[index]
            if element.tag != qn("w:p"):
                continue
            text = "".join(
                t.text or "" for t in element.findall(".//" + qn("w:t"))
            )
            if text.strip():
                start_index = index
                break

    if start_index is None:
        return []

    return [
        Paragraph(element, doc)
        for element in elements[start_index:]
        if element.tag == qn("w:p")
    ]


def content_images(doc) -> int:
    """Число картинок в содержании, без рисунков титульного листа."""
    elements = list(doc.element.body.iterchildren())
    start_index = content_start_index(doc) or 0
    return sum(
        len(element.findall(".//" + qn("w:drawing")))
        for element in elements[start_index:]
    )


def main() -> int:
    if len(sys.argv) < 2:
        sys.exit("Укажите путь к .docx: check_report.py <файл.docx>")

    path = Path(sys.argv[1])
    if not path.is_file():
        sys.exit(f"Файл не найден: {path}")

    doc = Document(path)
    paragraphs = [p for p in content_paragraphs(doc) if p.text.strip()]

    title = paragraphs[0].text.strip() if paragraphs else ""
    headings = []
    in_listing = False
    for p in doc.paragraphs:
        text = p.text.strip()
        if not text:
            continue
        if text.lower().startswith("листинг"):
            in_listing = True
        if in_listing:
            continue
        if (
            is_bold(p)
            and HEADING_RE.match(text)
            and not re.match(r"^\d+\.\s+Файл\b", text, re.IGNORECASE)
        ):
            headings.append(text)

    figures = []
    for p in doc.paragraphs:
        match = FIGURE_RE.match(p.text.strip())
        if match:
            figures.append((int(match.group(1)), p.text.strip()))

    images = content_images(doc)
    text = "\n".join(p.text.strip().lower() for p in paragraphs)
    has_conclusion = "вывод:" in text or text.startswith("вывод")
    has_listing = "листинг:" in text or text.startswith("листинг")

    errors: list[str] = []
    warnings: list[str] = []
    is_report_21 = bool(re.search(r"№\s*21\b", path.name))
    if not title:
        errors.append("не найден заголовок работы")
    if not is_report_21 and (
        "№ 21" in title or "двадцать первый" in title.lower()
    ):
        errors.append("в заголовке остался номер/текст отчёта №21")
    if len(headings) < 3:
        errors.append(f"слишком мало нумерованных разделов: {len(headings)}")
    if not figures:
        errors.append("не найдены подписи рисунков")
    numbers = [number for number, _ in figures]
    if numbers and numbers != list(range(1, len(numbers) + 1)):
        errors.append(
            "номера рисунков идут не по порядку: "
            + ", ".join(str(n) for n in numbers)
        )
    if images != len(figures):
        warnings.append(
            f"изображений {images}, а подписей рисунков {len(figures)}"
        )
    if not has_conclusion:
        errors.append("не найден блок «Вывод:»")
    if not has_listing:
        errors.append("не найден блок «Листинг:»")

    print(f"Файл: {path}")
    print(f"Заголовок: {title or '—'}")
    print(f"Разделов: {len(headings)}")
    for heading in headings:
        print(f"  - {heading}")
    print(f"Рисунков: {len(figures)}")
    for number, caption in figures:
        print(f"  - {caption}  (номер {number})")
    print(f"Изображений в документе: {images}")
    print(f"«Вывод:»: {'да' if has_conclusion else 'нет'}")
    print(f"«Листинг:»: {'да' if has_listing else 'нет'}")

    if warnings:
        print("\nПредупреждения:")
        for warning in warnings:
            print(f"  ~ {warning}")

    if errors:
        print("\nОшибки:")
        for error in errors:
            print(f"  ! {error}")
        return 1

    print("\nСтруктура в порядке. Осталось проверить документ глазами в Word.")
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
