---
name: create-pdf
description: Create high-quality, professional, neatly typeset PDF documents (reports, proposals, briefs, invoices, quotes, handbooks, SRS/spec docs, one-pagers, newsletters) with tables, images, charts, cover page, table of contents, headers/footers and page numbers. Use this skill whenever the user asks for a PDF, a "polished", "professional" or "client-ready" document to print, send or download, or wants existing content (markdown, notes, data, a spec) turned into a PDF, even if they don't say "PDF" but clearly want a finished, printable, formatted document. Do not use for filling forms, merging/splitting/OCR, or editing existing PDFs (use the pdf skill), or for Word/.docx output (use the docx skill).
---

# create-pdf: professional PDF documents

Produces print-ready PDFs with consistent typography, clean tables, properly scaled images and navigable structure. Built on ReportLab Platypus (flowables that reflow across pages), not canvas coordinates, so content never overlaps or overflows.

## Workflow

1. **Clarify only what's missing.** Need: purpose/audience, content, and any brand colour/logo. If not given, assume: A4 (US recipients: `letter`), one accent colour, no logo. Don't interrogate; make sensible choices and state them in one line.
2. **Plan the structure before coding.** Decide: cover page? (yes for reports/proposals of 4+ pages; no for letters, invoices, one-pagers), TOC? (yes for 6+ pages), which content is a table vs bullets vs prose vs figure.
3. **Copy the template below** to `/home/claude/pdfkit.py`, edit only `CONFIG` and `build_story()`, run it. Output goes to `/mnt/user-data/outputs/`.
4. **Verify visually (mandatory).** Rasterize and look at every page (see "Verification"). Fix and rebuild until clean.
5. **Deliver** with `present_files`, then a short summary: page count and any assumptions. No long postamble.

## Design rules (what makes it look professional)

**Typography**
- One font family (the template uses Liberation Sans, Arial-metric with full Unicode). Body 10-11pt, leading about 1.45x. Never below 8.5pt except footers.
- Hierarchy through size and weight, not decoration: H1 20pt, H2 14pt, H3 11.5pt bold. Headings in the accent colour; body in near-black `#1A1A1A`, never pure black.
- Left-align body text (no justify; it creates rivers in narrow columns). Keep paragraphs to 3-4 sentences.
- Headings always `keepWithNext` so they never strand at the bottom of a page (built into the styles).

**Colour**
- One accent colour plus neutrals (ink, muted grey, hairline grey). Don't use more than that. Charts use the same accent, with greys for secondary series.
- Tinted callout boxes for key takeaways; at most 1-2 per page.

**Layout**
- Margins 20-25mm, consistent everywhere. White space is a feature: don't fill a page just because there's room.
- Don't force a page break before every H1 unless sections are long; avoid pages that are mostly empty (orphan headings, 2-line last pages).
- Cover page: title, subtitle, author, date, nothing else. No header/footer on the cover (handled by the template).

**Tables**
- Header row in accent colour with white bold text; light zebra striping; hairline row dividers; no heavy grid.
- **Right-align numbers** (`numeric_cols`), left-align text. Keep units in the header or caption, not in every cell.
- Cell text must be wrapped in `Paragraph` (the helper does this) or long text will overflow its column.
- `repeatRows=1` so the header repeats on every page a table spans (built in).
- Column widths as fractions of usable width; give descriptive columns the most space. 6+ columns: use landscape or split the table.
- Totals row: `total_row=True` adds a rule above and bolds it.
- Caption below every table: "Table 1. ..." in muted italic.

**Images and charts**
- Always scale with aspect ratio preserved and fit within the frame (`figure()` does this). Never stretch.
- Source images at least 150 DPI at final size (about 1200px wide for a full-width image). Charts: render matplotlib at `dpi=200`, `figsize` about (7, 3.4) for full width, remove top/right spines, label axes with units, one accent colour.
- Caption below every figure ("Figure 1. ..."); caption and image are kept together on one page.
- Logo: place on the cover or in the header with `Image(path, width=..., height=...)`; PNG with transparency is fine.

**Navigation**
- H1/H2 automatically feed the clickable table of contents and the PDF sidebar outline/bookmarks.
- Footer shows "Page X of Y"; header shows the document title.
- PDF metadata (title, author, subject) is set from `CONFIG`.

## Content rules

- Lead with the conclusion or purpose. Executive summary first for anything over 4 pages.
- Use tables for comparisons and numbers, bullets for parallel short items, prose for reasoning. Don't make a table of two rows or bullets of full paragraphs.
- Use `T()` (escapes) for any raw or user-supplied text, and `P()` only for markup you wrote (`<b>`, `<i>`, `<br/>`, `<link href="https://..." color="#1F4E79">text</link>`).
- Dates and currency in the user's locale (default: Australian, "3 November 2026", AUD, `$`). Match the user's spelling (en-AU).
- Don't invent data, quotes, logos or statistics. Use clearly marked placeholders (e.g. `[Client name]`) when information is missing and tell the user.

## Common pitfalls (all handled or avoidable)

| Problem | Cause | Fix |
|---|---|---|
| Black boxes instead of characters | Unicode sub/superscripts (₂ ², etc.) or glyphs missing from the font | Use `<sub>2</sub>` / `<super>2</super>` markup. Stick to the registered TTF font; avoid emoji |
| Crash or garbled text with `&`, `<` | Unescaped text in `Paragraph` | Use `T()` / `escape()` for raw text |
| Table runs off the page | Plain strings in cells, fixed widths too large | Use `data_table()` (Paragraph cells, fractional widths) |
| TOC page numbers wrong or build fails after "10 passes" | Not using `multiBuild`, or heading keys differ between passes | Template uses `multiBuild` and resets its counter in `beforeDocument`; keep both |
| "Contents" listed inside the TOC | Contents title styled as H1/H2 | Template uses a separate `toc_title` style |
| Blurry image | Low-res source or upscaled | Use higher-res source; charts at dpi 200 |
| Heading alone at bottom of page | Missing keepWithNext | Built into h1/h2/h3 styles; don't override |
| Wide content clipped | Landscape needed | Set `pagesize=landscape(A4)` in `CONFIG` for the whole doc |

## Variations

- **Invoice / quote / one-pager:** `cover=False`, `toc=False`, header block (logo + company details) as a two-column borderless `Table`, line-items via `data_table(..., total_row=True)`, payment details in a `callout()`.
- **Landscape:** `from reportlab.lib.pagesizes import landscape`; `pagesize=landscape(A4)`.
- **Two-column layout:** use two `Frame`s in a `PageTemplate`, or a two-cell borderless `Table` for small sections.
- **Side-by-side images:** one-row `Table([[img1, img2]])` with captions in a second row.
- **Page break control:** `PageBreak()` between major parts; `KeepTogether([...])` around anything that must not split; `CondPageBreak(60*mm)` to start a new page only if less than 60mm remains.
- **Hyperlinks:** `<link href="https://example.com" color="#1F4E79">text</link>` inside `P()`.
- **Markdown input:** parse headings/lists/tables yourself into the helpers above. Don't paste raw markdown syntax into paragraphs.

## Verification (do not skip)

```bash
cd /mnt/user-data/outputs
pdftoppm -r 70 -png document.pdf /home/claude/pg
python3 -c "
from PIL import Image; import glob
fs=sorted(glob.glob('/home/claude/pg-*.png'))[:8]; ims=[Image.open(f) for f in fs]
w=sum(i.width for i in ims[:4]); h=max(i.height for i in ims)*(1 if len(ims)<=4 else 2)
m=Image.new('RGB',(w,h),'white')
for n,i in enumerate(ims): m.paste(i,((n%4)*i.width,(n//4)*i.height))
m.save('/home/claude/contact.png')"
```
Then `view` `/home/claude/contact.png`, and zoom into any page with tables or figures at `-r 100`. Also check with `python3 -c "from pypdf import PdfReader; r=PdfReader('document.pdf'); print(len(r.pages), r.metadata.title)"`.

Checklist: no text clipped or overlapping; no orphan headings; no near-empty pages; table headers repeat; numbers right-aligned; images sharp, undistorted, captioned; TOC page numbers match; footer shows correct "Page X of Y"; cover has no header/footer; no black boxes or missing glyphs. If anything fails, fix and rebuild. Do not deliver an unchecked PDF.

## Reference template (tested)

Save as `/home/claude/pdfkit.py`. Edit `CONFIG` and `build_story()`; use the helpers `P`, `T`, `bullets`, `callout`, `data_table`, `figure`, `rule`.

```python
"""
Reusable professional PDF builder (ReportLab Platypus).
Copy this file, then edit only the CONFIG block and the build_story() function.
"""
import os
from xml.sax.saxutils import escape

from reportlab.lib import colors
from reportlab.lib.enums import TA_CENTER, TA_LEFT, TA_RIGHT
from reportlab.lib.pagesizes import A4, letter
from reportlab.lib.styles import ParagraphStyle
from reportlab.lib.units import mm
from reportlab.lib.utils import ImageReader
from reportlab.pdfbase import pdfmetrics
from reportlab.pdfbase.ttfonts import TTFont
from reportlab.pdfgen import canvas
from reportlab.platypus import (
    BaseDocTemplate, Frame, HRFlowable, KeepTogether, ListFlowable, ListItem,
    NextPageTemplate, PageBreak, PageTemplate, Paragraph, Spacer, Table,
    TableStyle, Image,
)
from reportlab.platypus.tableofcontents import TableOfContents

# ───────────────────────────── CONFIG ─────────────────────────────
CONFIG = dict(
    title="Document Title",
    subtitle="A short descriptive subtitle",
    author="Author / Company",
    date="3 November 2026",
    footer_left="Company Name",          # shown bottom-left on body pages
    pagesize=A4,                          # A4 for AU/UK/EU, letter for US
    margin=22 * mm,
    accent="#1F4E79",                     # one brand colour; everything else is neutral
    cover=True,
    toc=True,
    output="/mnt/user-data/outputs/document.pdf",
)

ACCENT = colors.HexColor(CONFIG["accent"])
INK = colors.HexColor("#1A1A1A")          # body text (never pure black)
MUTED = colors.HexColor("#6B7280")        # captions, footers
RULE = colors.HexColor("#D1D5DB")         # hairlines
ZEBRA = colors.HexColor("#F3F4F6")        # alternate table rows
TINT = colors.HexColor("#EEF3F8")         # callout background


# ───────────────────────────── FONTS ──────────────────────────────
def register_fonts():
    """Prefer Liberation Sans (Arial-metric, full Unicode). Fall back to Helvetica."""
    base = "/usr/share/fonts/truetype/liberation/"
    files = {
        "Body": "LiberationSans-Regular.ttf",
        "Body-Bold": "LiberationSans-Bold.ttf",
        "Body-Italic": "LiberationSans-Italic.ttf",
        "Body-BoldItalic": "LiberationSans-BoldItalic.ttf",
    }
    if all(os.path.exists(base + f) for f in files.values()):
        for name, f in files.items():
            pdfmetrics.registerFont(TTFont(name, base + f))
        pdfmetrics.registerFontFamily(
            "Body", normal="Body", bold="Body-Bold",
            italic="Body-Italic", boldItalic="Body-BoldItalic")
        return "Body", "Body-Bold", "Body-Italic"
    return "Helvetica", "Helvetica-Bold", "Helvetica-Oblique"


F, FB, FI = register_fonts()


# ───────────────────────────── STYLES ─────────────────────────────
def S(name, **kw):
    base = dict(fontName=F, fontSize=10.5, leading=15.5, textColor=INK,
                spaceAfter=7, alignment=TA_LEFT)
    base.update(kw)
    return ParagraphStyle(name, **base)


ST = dict(
    body=S("body"),
    small=S("small", fontSize=8.5, leading=11.5, spaceAfter=0),
    caption=S("caption", fontName=FI, fontSize=8.5, leading=11,
              textColor=MUTED, alignment=TA_CENTER, spaceBefore=4, spaceAfter=12),
    h1=S("H1", fontName=FB, fontSize=20, leading=24, textColor=ACCENT,
         spaceBefore=18, spaceAfter=8, keepWithNext=1),
    h2=S("H2", fontName=FB, fontSize=14, leading=18, textColor=ACCENT,
         spaceBefore=14, spaceAfter=5, keepWithNext=1),
    h3=S("H3", fontName=FB, fontSize=11.5, leading=15, textColor=INK,
         spaceBefore=10, spaceAfter=3, keepWithNext=1),
    th=S("th", fontName=FB, fontSize=9, leading=12, textColor=colors.white, spaceAfter=0),
    td=S("td", fontSize=9, leading=12, spaceAfter=0),
    td_r=S("td_r", fontSize=9, leading=12, spaceAfter=0, alignment=TA_RIGHT),
    th_r=S("th_r", fontName=FB, fontSize=9, leading=12, textColor=colors.white,
           spaceAfter=0, alignment=TA_RIGHT),
    callout=S("callout", fontSize=10, leading=14.5, spaceAfter=0),
    toc_title=S("toc_title", fontName=FB, fontSize=20, leading=24, textColor=ACCENT,
                spaceAfter=12),
    toc1=S("toc1", fontName=FB, fontSize=10.5, leading=16, spaceAfter=2),
    toc2=S("toc2", fontSize=9.5, leading=14, leftIndent=14, textColor=MUTED, spaceAfter=0),
)


def P(text, style="body"):
    """Paragraph from text that is ALREADY safe markup (<b>, <i>, <br/> allowed)."""
    return Paragraph(text, ST[style])


def T(text, style="body"):
    """Paragraph from RAW text — escapes &, <, > so user data can't break the build."""
    return Paragraph(escape(str(text)), ST[style])


# ───────────────────────────── BUILDING BLOCKS ────────────────────
def bullets(items, style="body"):
    return ListFlowable(
        [ListItem(Paragraph(i, ST[style]), leftIndent=14) for i in items],
        bulletType="bullet", start="\u2022", bulletFontName=F, bulletFontSize=10.5,
        leftIndent=14, bulletColor=ACCENT,
        spaceAfter=7)


def callout(text, label=None):
    """Tinted box with an accent bar on the left. Good for key takeaways and warnings."""
    inner = (f"<b>{escape(label)}</b><br/>" if label else "") + text
    t = Table([[Paragraph(inner, ST["callout"])]], colWidths=[usable_width()])
    t.setStyle(TableStyle([
        ("BACKGROUND", (0, 0), (-1, -1), TINT),
        ("LINEBEFORE", (0, 0), (0, -1), 3, ACCENT),
        ("LEFTPADDING", (0, 0), (-1, -1), 12), ("RIGHTPADDING", (0, 0), (-1, -1), 12),
        ("TOPPADDING", (0, 0), (-1, -1), 9), ("BOTTOMPADDING", (0, 0), (-1, -1), 9),
    ]))
    return [t, Spacer(1, 10)]


def usable_width():
    return CONFIG["pagesize"][0] - 2 * CONFIG["margin"]


def data_table(header, rows, col_widths=None, numeric_cols=(), total_row=False,
               caption=None):
    """
    header: list[str]; rows: list[list]; numeric_cols: indexes right-aligned.
    col_widths: fractions summing to ~1.0 (e.g. [.4,.2,.2,.2]) or None for equal.
    Text wraps inside cells; header repeats if the table spans pages.
    """
    n = len(header)
    fr = col_widths or [1 / n] * n
    widths = [f * usable_width() for f in fr]
    num = set(numeric_cols)

    def cell(v, c, is_head=False):
        style = ("th_r" if c in num else "th") if is_head else ("td_r" if c in num else "td")
        return Paragraph(escape(str(v)), ST[style])

    data = [[cell(h, i, True) for i, h in enumerate(header)]]
    for ri, r in enumerate(rows):
        bold = total_row and ri == len(rows) - 1
        data.append([Paragraph(("<b>%s</b>" if bold else "%s") % escape(str(v)),
                               ST["td_r" if i in num else "td"])
                     for i, v in enumerate(r)])

    t = Table(data, colWidths=widths, repeatRows=1)
    cmds = [
        ("BACKGROUND", (0, 0), (-1, 0), ACCENT),
        ("VALIGN", (0, 0), (-1, -1), "MIDDLE"),
        ("LEFTPADDING", (0, 0), (-1, -1), 7), ("RIGHTPADDING", (0, 0), (-1, -1), 7),
        ("TOPPADDING", (0, 0), (-1, -1), 5), ("BOTTOMPADDING", (0, 0), (-1, -1), 5),
        ("LINEBELOW", (0, 1), (-1, -1), 0.4, RULE),
        ("ROWBACKGROUNDS", (0, 1), (-1, -1), [colors.white, ZEBRA]),
    ]
    if total_row:
        cmds += [("LINEABOVE", (0, -1), (-1, -1), 1, INK),
                 ("BACKGROUND", (0, -1), (-1, -1), colors.white)]
    t.setStyle(TableStyle(cmds))
    out = [t]
    if caption:
        out.append(P(escape(caption), "caption"))
    else:
        out.append(Spacer(1, 12))
    return out


def figure(path, caption=None, max_w=None, max_h=95 * mm):
    """Centered image, aspect ratio preserved, never overflows, caption stays with it."""
    max_w = max_w or usable_width()
    iw, ih = ImageReader(path).getSize()
    scale = min(max_w / iw, max_h / ih)
    img = Image(path, width=iw * scale, height=ih * scale)
    img.hAlign = "CENTER"
    parts = [img]
    parts.append(P(escape(caption), "caption") if caption else Spacer(1, 12))
    return [KeepTogether(parts)]


def rule():
    return HRFlowable(width="100%", thickness=0.6, color=RULE, spaceBefore=4, spaceAfter=8)


# ───────────────────────────── PAGE CHROME ────────────────────────
class NumberedCanvas(canvas.Canvas):
    """Two-pass canvas so the footer can say 'Page X of Y' with safe printable margins."""

    def __init__(self, *a, **k):
        super().__init__(*a, **k)
        self._pages = []

    def showPage(self):
        self._pages.append(dict(self.__dict__))
        self._startPage()

    def save(self):
        total = len(self._pages)
        for state in self._pages:
            self.__dict__.update(state)
            self._chrome(total)
            super().showPage()
        super().save()

    def _chrome(self, total):
        page = self._pageNumber
        if CONFIG["cover"] and page == 1:
            return                                    # clean cover
        w, h = CONFIG["pagesize"]
        m = CONFIG["margin"]
        self.setStrokeColor(RULE)
        self.setLineWidth(0.5)
        # Top header rule & title
        self.line(m, h - m + 4 * mm, w - m, h - m + 4 * mm)
        self.setFont(F, 8)
        self.setFillColor(MUTED)
        self.drawString(m, h - m + 6 * mm, CONFIG["title"])
        
        # Bottom footer rule & text (Strict printer safety: guaranteed >= 12mm from paper edge)
        footer_line_y = max(m - 6 * mm, 16 * mm)
        footer_text_y = max(m - 10 * mm, 11.5 * mm)
        self.line(m, footer_line_y, w - m, footer_line_y)
        self.drawString(m, footer_text_y, CONFIG["footer_left"])
        self.drawRightString(w - m, footer_text_y, f"Page {page} of {total}")


def draw_cover(c, doc):
    w, h = CONFIG["pagesize"]
    m = CONFIG["margin"]
    c.saveState()
    c.setFillColor(ACCENT)
    c.rect(0, h - 70 * mm, w, 70 * mm, stroke=0, fill=1)       # colour band
    c.setFillColor(colors.white)
    c.setFont(FB, 30)
    # simple wrap of title across up to 2 lines
    words, lines, cur = CONFIG["title"].split(), [], ""
    for wd in words:
        trial = (cur + " " + wd).strip()
        if pdfmetrics.stringWidth(trial, FB, 30) > w - 2 * m and cur:
            lines.append(cur); cur = wd
        else:
            cur = trial
    lines.append(cur)
    y = h - 36 * mm
    for ln in lines[:2]:
        c.drawString(m, y, ln); y -= 12 * mm
    c.setFillColor(INK)
    c.setFont(F, 14)
    c.drawString(m, h - 90 * mm, CONFIG["subtitle"])
    c.setFillColor(MUTED)
    c.setFont(F, 10)
    c.drawString(m, 40 * mm, CONFIG["author"])
    c.drawString(m, 34 * mm, CONFIG["date"])
    c.restoreState()


# ───────────────────────────── DOCUMENT ───────────────────────────
class Doc(BaseDocTemplate):
    def __init__(self, *a, **k):
        super().__init__(*a, **k)
        self._n = 0

    def beforeDocument(self):
        self._n = 0          # reset each pass, or TOC keys change and never converge

    def afterFlowable(self, fl):
        """Feed H1/H2 into the TOC and the PDF outline (sidebar bookmarks)."""
        if isinstance(fl, Paragraph) and fl.style.name in ("H1", "H2"):
            level = 0 if fl.style.name == "H1" else 1
            text = fl.getPlainText()
            self._n += 1
            key = f"sec{self._n}"
            self.canv.bookmarkPage(key)
            self.canv.addOutlineEntry(text, key, level, closed=False)
            self.notify("TOCEntry", (level, text, self.page, key))


def build(story_fn):
    ps, m = CONFIG["pagesize"], CONFIG["margin"]
    bm = max(m, 22 * mm)  # Ensure bottom frame never overlaps with footer or printer dead zone
    os.makedirs(os.path.dirname(CONFIG["output"]), exist_ok=True)
    doc = Doc(
        CONFIG["output"], pagesize=ps,
        leftMargin=m, rightMargin=m, topMargin=m, bottomMargin=bm,
        title=CONFIG["title"], author=CONFIG["author"], subject=CONFIG["subtitle"],
    )
    body_frame = Frame(m, bm, ps[0] - 2 * m, ps[1] - m - bm, id="body", leftPadding=0,
                       rightPadding=0, topPadding=0, bottomPadding=0)
    cover_frame = Frame(m, m, ps[0] - 2 * m, ps[1] - 2 * m, id="cover")
    doc.addPageTemplates([
        PageTemplate(id="cover", frames=[cover_frame], onPage=draw_cover),
        PageTemplate(id="body", frames=[body_frame]),
    ])

    story = []
    if CONFIG["cover"]:
        story += [NextPageTemplate("body"), PageBreak()]
    else:
        doc.pageTemplates = doc.pageTemplates[1:]
    if CONFIG["toc"]:
        toc = TableOfContents()
        toc.levelStyles = [ST["toc1"], ST["toc2"]]
        toc.dotsMinLevel = 0
        story += [P("Contents", "toc_title"), toc, PageBreak()]
    story += story_fn()
    doc.multiBuild(story, canvasmaker=NumberedCanvas)   # multiBuild resolves TOC page numbers
    return CONFIG["output"]


# ───────────────────────────── YOUR CONTENT ───────────────────────
def build_story():
    s = []
    s += [P("1. Overview", "h1"),
          P("Lead with the point. Keep paragraphs to three or four sentences and let "
            "headings, tables and figures carry the structure."),
          bullets(["Short, parallel bullet points", "One idea per bullet",
                   "Use <b>bold</b> sparingly"])]
    s += callout("The single most important takeaway goes here.", label="Key finding")
    s += [P("2. Data", "h1"), P("Quarterly performance", "h2")]
    s += data_table(
        ["Region", "Q1", "Q2", "Growth"],
        [["NSW", "1,240", "1,410", "+13.7%"], ["VIC", "980", "1,105", "+12.8%"],
         ["Total", "2,220", "2,515", "+13.3%"]],
        col_widths=[.4, .2, .2, .2], numeric_cols=(1, 2, 3), total_row=True,
        caption="Table 1. Sales by region (AUD thousands)")
    return s


if __name__ == "__main__":
    print("Wrote", build(build_story))
```

### Example `build_story()` with an image

```python
def build_story():
    s = [P("1. Summary", "h1"),
         P("Revenue grew <b>13%</b> quarter on quarter, led by NSW.")]
    s += callout("Recommendation: expand the NSW team in Q3.", label="Key finding")
    s += [P("2. Results", "h1")]
    s += figure("/home/claude/chart.png", "Figure 1. Revenue by quarter (AUD millions)")
    s += data_table(["Region", "Q1", "Q2"], [["NSW", "1,240", "1,410"], ["VIC", "980", "1,105"]],
                    col_widths=[.5, .25, .25], numeric_cols=(1, 2),
                    caption="Table 1. Sales by region (AUD thousands)")
    return s

if __name__ == "__main__":
    print(build(build_story))
```
