from pathlib import Path
from zipfile import ZipFile
import re
import xml.etree.ElementTree as ET

from pypdf import PdfReader


ROOT = Path(__file__).resolve().parents[2]
SRC = ROOT / "졸프진행산출물"
OUT = ROOT / "tmp" / "pdfs" / "extracted_sources.md"


def clean(text: str) -> str:
    text = text.replace("\x00", "")
    text = re.sub(r"[ \t]+", " ", text)
    text = re.sub(r"\n{3,}", "\n\n", text)
    return text.strip()


def extract_pdf(path: Path) -> str:
    reader = PdfReader(str(path))
    parts = []
    for index, page in enumerate(reader.pages, start=1):
        page_text = page.extract_text() or ""
        parts.append(f"### Page {index}\n{clean(page_text)}")
    return "\n\n".join(parts)


def extract_pptx(path: Path) -> str:
    ns = {"a": "http://schemas.openxmlformats.org/drawingml/2006/main"}
    slides = []
    with ZipFile(path) as zf:
        names = sorted(
            [n for n in zf.namelist() if re.match(r"ppt/slides/slide\d+\.xml$", n)],
            key=lambda n: int(re.search(r"slide(\d+)\.xml", n).group(1)),
        )
        for slide_no, name in enumerate(names, start=1):
            root = ET.fromstring(zf.read(name))
            texts = []
            for node in root.findall(".//a:t", ns):
                if node.text:
                    texts.append(node.text.strip())
            body = "\n".join(t for t in texts if t)
            slides.append(f"### Slide {slide_no}\n{clean(body)}")
    return "\n\n".join(slides)


def main() -> None:
    sections = []
    for path in sorted(SRC.iterdir(), key=lambda p: p.name):
        if path.suffix.lower() == ".pdf":
            body = extract_pdf(path)
        elif path.suffix.lower() == ".pptx":
            body = extract_pptx(path)
        elif path.suffix.lower() == ".md":
            body = path.read_text(encoding="utf-8", errors="replace")
        else:
            continue
        sections.append(f"# {path.name}\n\n{body}")

    OUT.write_text("\n\n---\n\n".join(sections), encoding="utf-8")
    print(OUT)


if __name__ == "__main__":
    main()
