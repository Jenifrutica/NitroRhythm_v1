"""Utilidades para los informes SENA (formato de DATOS_BASE_EVIDENCIAS_SENA.txt):
Arial 12, interlineado 1.5, A4, márgenes 2.5 cm, títulos en negrita sin color, texto justificado,
portada en tres bloques (título arriba, nombre al centro, datos abajo)."""
from docx import Document
from docx.enum.section import WD_SECTION
from docx.enum.table import WD_TABLE_ALIGNMENT
from docx.enum.text import WD_ALIGN_PARAGRAPH, WD_BREAK
from docx.oxml import OxmlElement
from docx.oxml.ns import qn
from docx.shared import Cm, Pt, RGBColor

APRENDIZ = "Jenifer Daniela Urbano Córdoba"
DOCUMENTO = "1080051974"
FICHA = "3336511"
PROGRAMA = "Tecnología en Desarrollo de Videojuegos y Entornos Interactivos"
CENTRO = "SENA, Regional Nariño"
CIUDAD = "San Juan de Pasto, Colombia"


def new_document():
    doc = Document()
    sec = doc.sections[0]
    sec.page_height, sec.page_width = Cm(29.7), Cm(21.0)
    for side in ("top_margin", "bottom_margin", "left_margin", "right_margin"):
        setattr(sec, side, Cm(2.5))
    st = doc.styles["Normal"]
    st.font.name = "Arial"
    st.font.size = Pt(12)
    st.element.rPr.rFonts.set(qn("w:eastAsia"), "Arial")
    pf = st.paragraph_format
    pf.line_spacing = 1.5
    pf.space_after = Pt(6)
    pf.alignment = WD_ALIGN_PARAGRAPH.JUSTIFY
    for name, size in (("Heading 1", 14), ("Heading 2", 12), ("Heading 3", 12)):
        h = doc.styles[name]
        h.font.name = "Arial"
        h.font.size = Pt(size)
        h.font.bold = True
        h.font.italic = False
        h.font.color.rgb = RGBColor(0, 0, 0)
        rf = h.element.rPr.rFonts
        for attr in ("w:ascii", "w:hAnsi", "w:cs", "w:eastAsia"):
            rf.set(qn(attr), "Arial")
        for attr in ("w:asciiTheme", "w:hAnsiTheme", "w:eastAsiaTheme", "w:cstheme"):
            if rf.get(qn(attr)) is not None:
                del rf.attrib[qn(attr)]
        h.paragraph_format.space_before = Pt(12)
        h.paragraph_format.space_after = Pt(6)
        h.paragraph_format.line_spacing = 1.5
        h.paragraph_format.alignment = WD_ALIGN_PARAGRAPH.LEFT
    sec.different_first_page_header_footer = True   # no page number on the cover
    add_page_numbers(sec)
    return doc


def add_page_numbers(section):
    p = section.footer.paragraphs[0]
    p.alignment = WD_ALIGN_PARAGRAPH.RIGHT
    run = p.add_run()
    for tag, text in (("begin", None), (None, "PAGE"), ("end", None)):
        if tag:
            el = OxmlElement("w:fldChar")
            el.set(qn("w:fldCharType"), tag)
        else:
            el = OxmlElement("w:instrText")
            el.set(qn("xml:space"), "preserve")
            el.text = text
        run._r.append(el)
    run.font.size = Pt(10)


def centered(doc, text, bold=False, size=12, space_after=0):
    p = doc.add_paragraph()
    p.alignment = WD_ALIGN_PARAGRAPH.CENTER
    p.paragraph_format.space_after = Pt(space_after)
    r = p.add_run(text)
    r.bold = bold
    r.font.size = Pt(size)
    return p


def cover(doc, title, subtitle, evidence, date_text):
    """Portada en tres bloques: título arriba, nombre al centro, datos abajo."""
    centered(doc, title.upper(), bold=True, size=14, space_after=6)
    centered(doc, subtitle, size=12, space_after=6)
    centered(doc, f"Evidencia {evidence}", size=12)
    for _ in range(8):
        doc.add_paragraph()
    centered(doc, APRENDIZ, bold=True, size=12)
    centered(doc, f"C.C. {DOCUMENTO}", size=12)
    for _ in range(8):
        doc.add_paragraph()
    for line in (PROGRAMA, f"Ficha {FICHA}", "Servicio Nacional de Aprendizaje (SENA)", CENTRO, CIUDAD, date_text):
        centered(doc, line)
    page_break(doc)


def page_break(doc):
    doc.add_paragraph().add_run().add_break(WD_BREAK.PAGE)


def index(doc, entries):
    h(doc, "Índice", 1)
    for level, text in entries:
        p = doc.add_paragraph()
        p.alignment = WD_ALIGN_PARAGRAPH.LEFT
        p.paragraph_format.left_indent = Cm(0.8 * (level - 1))
        p.paragraph_format.space_after = Pt(0)
        p.add_run(text).bold = level == 1
    page_break(doc)


def h(doc, text, level=1):
    return doc.add_heading(text, level=level)


def para(doc, text):
    """Párrafo justificado con **negrita** en línea."""
    p = doc.add_paragraph()
    parts = text.split("**")
    for i, part in enumerate(parts):
        if part:
            p.add_run(part).bold = i % 2 == 1
    return p


def bullets(doc, items):
    for item in items:
        p = doc.add_paragraph(style="List Bullet")
        p.paragraph_format.line_spacing = 1.5
        parts = item.split("**")
        for i, part in enumerate(parts):
            if part:
                p.add_run(part).bold = i % 2 == 1


def table(doc, headers, rows, widths=None, size=10):
    t = doc.add_table(rows=1, cols=len(headers))
    t.style = "Table Grid"
    t.alignment = WD_TABLE_ALIGNMENT.CENTER
    for i, text in enumerate(headers):
        cell = t.rows[0].cells[i]
        cell.text = ""
        run = cell.paragraphs[0].add_run(text)
        run.bold = True
        run.font.size = Pt(size)
        shade(cell, "D9D9D9")
    for row in rows:
        cells = t.add_row().cells
        for i, text in enumerate(row):
            cells[i].text = ""
            p = cells[i].paragraphs[0]
            p.alignment = WD_ALIGN_PARAGRAPH.LEFT
            parts = str(text).split("**")
            for k, part in enumerate(parts):
                if part:
                    r = p.add_run(part)
                    r.bold = k % 2 == 1
                    r.font.size = Pt(size)
    for row in t.rows:
        for c in row.cells:
            for p in c.paragraphs:
                p.paragraph_format.line_spacing = 1.0
                p.paragraph_format.space_after = Pt(2)
    if widths:
        t.autofit = False
        grid = t._tbl.tblGrid
        for i, col in enumerate(grid.findall(qn("w:gridCol"))):
            col.set(qn("w:w"), str(int(Cm(widths[i]).twips)))
        for row in t.rows:
            for i, w in enumerate(widths):
                row.cells[i].width = Cm(w)
        tbl_pr = t._tbl.tblPr
        layout = OxmlElement("w:tblLayout")
        layout.set(qn("w:type"), "fixed")
        tbl_pr.append(layout)
    doc.add_paragraph()
    return t


def shade(cell, hex_color):
    tc_pr = cell._tc.get_or_add_tcPr()
    shd = OxmlElement("w:shd")
    shd.set(qn("w:val"), "clear")
    shd.set(qn("w:color"), "auto")
    shd.set(qn("w:fill"), hex_color)
    tc_pr.append(shd)


def image(doc, path, width_cm, caption=None):
    p = doc.add_paragraph()
    p.alignment = WD_ALIGN_PARAGRAPH.CENTER
    p.add_run().add_picture(str(path), width=Cm(width_cm))
    if caption:
        c = doc.add_paragraph()
        c.alignment = WD_ALIGN_PARAGRAPH.CENTER
        r = c.add_run(caption)
        r.italic = True
        r.font.size = Pt(10)


def references(doc, refs):
    h(doc, "Referencias bibliográficas", 1)
    for ref in refs:
        p = doc.add_paragraph()
        p.alignment = WD_ALIGN_PARAGRAPH.LEFT
        p.paragraph_format.left_indent = Cm(1.27)
        p.paragraph_format.first_line_indent = Cm(-1.27)
        parts = ref.split("*")
        for i, part in enumerate(parts):
            if part:
                p.add_run(part).italic = i % 2 == 1
