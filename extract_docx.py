import zipfile
import xml.etree.ElementTree as ET
import sys

def extract_text_from_docx(docx_path):
    with zipfile.ZipFile(docx_path) as docx:
        document_xml = docx.read('word/document.xml')
    tree = ET.fromstring(document_xml)
    namespaces = {'w': 'http://schemas.openxmlformats.org/wordprocessingml/2006/main'}
    paragraphs = tree.findall('.//w:p', namespaces)
    
    lines = []
    for p in paragraphs:
        texts = p.findall('.//w:t', namespaces)
        line = ''.join([t.text for t in texts if t.text])
        if line:
            lines.append(line)
    return '\n'.join(lines)

if __name__ == '__main__':
    try:
        text = extract_text_from_docx(sys.argv[1])
        with open('thesis_text.txt', 'w', encoding='utf-8') as f:
            f.write(text)
        print("Successfully extracted to thesis_text.txt")
    except Exception as e:
        print(f"Error: {e}")
