from pathlib import Path

from reportlab.lib import colors
from reportlab.lib.enums import TA_CENTER, TA_LEFT
from reportlab.lib.pagesizes import A4
from reportlab.lib.styles import ParagraphStyle, getSampleStyleSheet
from reportlab.lib.units import mm
from reportlab.pdfbase import pdfmetrics
from reportlab.pdfbase.ttfonts import TTFont
from reportlab.platypus import (
    BaseDocTemplate,
    Frame,
    PageTemplate,
    Paragraph,
    Spacer,
    Table,
    TableStyle,
    PageBreak,
    KeepTogether,
    Flowable,
)


ROOT = Path(__file__).resolve().parents[2]
OUT = ROOT / "output" / "pdf" / "JolupProject_통합_진행상황_보고서.pdf"

FONT_REG = "Malgun"
FONT_BOLD = "MalgunBold"
pdfmetrics.registerFont(TTFont(FONT_REG, r"C:\Windows\Fonts\malgun.ttf"))
pdfmetrics.registerFont(TTFont(FONT_BOLD, r"C:\Windows\Fonts\malgunbd.ttf"))

PAGE_W, PAGE_H = A4
MARGIN_X = 17 * mm
MARGIN_TOP = 20 * mm
MARGIN_BOTTOM = 17 * mm

INK = colors.HexColor("#1D2530")
MUTED = colors.HexColor("#67727E")
TEAL = colors.HexColor("#0F8B8D")
BLUE = colors.HexColor("#4169A8")
AMBER = colors.HexColor("#D59B2D")
CORAL = colors.HexColor("#D9674E")
GREEN = colors.HexColor("#4D9A67")
PAPER = colors.HexColor("#F7F8FA")
LINE = colors.HexColor("#D7DDE5")
SOFT_TEAL = colors.HexColor("#E6F4F3")
SOFT_BLUE = colors.HexColor("#ECF1FA")
SOFT_AMBER = colors.HexColor("#FFF4DD")
SOFT_CORAL = colors.HexColor("#FDEDEA")
SOFT_GREEN = colors.HexColor("#EAF6EE")


def pstyle(name, **kwargs):
    base = {
        "fontName": FONT_REG,
        "fontSize": 9.4,
        "leading": 14,
        "textColor": INK,
        "alignment": TA_LEFT,
        "spaceAfter": 5,
    }
    base.update(kwargs)
    return ParagraphStyle(name, **base)


styles = getSampleStyleSheet()
styles.add(pstyle("KTitle", fontName=FONT_BOLD, fontSize=24, leading=31, textColor=colors.white, alignment=TA_CENTER))
styles.add(pstyle("KSubtitle", fontSize=11, leading=17, textColor=colors.HexColor("#EAF2F8"), alignment=TA_CENTER))
styles.add(pstyle("H1", fontName=FONT_BOLD, fontSize=18, leading=24, textColor=INK, spaceBefore=2, spaceAfter=10))
styles.add(pstyle("H2", fontName=FONT_BOLD, fontSize=12, leading=17, textColor=TEAL, spaceBefore=8, spaceAfter=5))
styles.add(pstyle("BodyK", fontSize=9.3, leading=14.2))
styles.add(pstyle("SmallK", fontSize=8, leading=11.5, textColor=MUTED))
styles.add(pstyle("CardTitle", fontName=FONT_BOLD, fontSize=10, leading=13, textColor=INK, spaceAfter=4))
styles.add(pstyle("WhiteSmall", fontSize=8.4, leading=12, textColor=colors.white, alignment=TA_CENTER))
styles.add(pstyle("WhiteTitle", fontName=FONT_BOLD, fontSize=10.5, leading=13, textColor=colors.white, alignment=TA_CENTER))
styles.add(pstyle("CodeK", fontName=FONT_REG, fontSize=8.2, leading=11.5, textColor=colors.HexColor("#253244")))


def para(text, style="BodyK"):
    text = text.replace("\n", "<br/>")
    return Paragraph(text, styles[style])


def bullet_items(items):
    rows = []
    for item in items:
        rows.append([Paragraph("•", pstyle("dot", fontName=FONT_BOLD, fontSize=10, leading=13, textColor=TEAL)), para(item)])
    table = Table(rows, colWidths=[6 * mm, None], hAlign="LEFT")
    table.setStyle(TableStyle([
        ("VALIGN", (0, 0), (-1, -1), "TOP"),
        ("LEFTPADDING", (0, 0), (-1, -1), 0),
        ("RIGHTPADDING", (0, 0), (-1, -1), 2),
        ("TOPPADDING", (0, 0), (-1, -1), 1),
        ("BOTTOMPADDING", (0, 0), (-1, -1), 1),
    ]))
    return table


def card(title, body, fill=colors.white, accent=TEAL):
    data = [[para(title, "CardTitle")], [para(body, "BodyK")]]
    t = Table(data, colWidths=[78 * mm])
    t.setStyle(TableStyle([
        ("BACKGROUND", (0, 0), (-1, -1), fill),
        ("BOX", (0, 0), (-1, -1), 0.8, LINE),
        ("LINEBEFORE", (0, 0), (0, -1), 3, accent),
        ("LEFTPADDING", (0, 0), (-1, -1), 8),
        ("RIGHTPADDING", (0, 0), (-1, -1), 8),
        ("TOPPADDING", (0, 0), (-1, -1), 7),
        ("BOTTOMPADDING", (0, 0), (-1, -1), 7),
        ("VALIGN", (0, 0), (-1, -1), "TOP"),
    ]))
    return t


def two_cards(left, right):
    t = Table([[left, right]], colWidths=[85 * mm, 85 * mm])
    t.setStyle(TableStyle([
        ("VALIGN", (0, 0), (-1, -1), "TOP"),
        ("LEFTPADDING", (0, 0), (-1, -1), 0),
        ("RIGHTPADDING", (0, 0), (-1, -1), 0),
    ]))
    return t


class FlowDiagram(Flowable):
    def __init__(self, steps, colors_, width=170 * mm, height=35 * mm):
        super().__init__()
        self.steps = steps
        self.colors_ = colors_
        self.width = width
        self.height = height

    def wrap(self, availWidth, availHeight):
        self.width = min(self.width, availWidth)
        return self.width, self.height

    def draw(self):
        c = self.canv
        n = len(self.steps)
        gap = 5 * mm
        box_w = (self.width - gap * (n - 1)) / n
        box_h = 21 * mm
        y = 7 * mm
        for i, label in enumerate(self.steps):
            x = i * (box_w + gap)
            c.setFillColor(self.colors_[i % len(self.colors_)])
            c.setStrokeColor(colors.white)
            c.roundRect(x, y, box_w, box_h, 4, stroke=0, fill=1)
            c.setFillColor(colors.white)
            c.setFont(FONT_BOLD, 8.6)
            lines = label.split("\n")
            for j, line in enumerate(lines):
                c.drawCentredString(x + box_w / 2, y + box_h / 2 + (len(lines) - 1) * 4 - j * 8 - 3, line)
            if i < n - 1:
                ax = x + box_w + 1.6 * mm
                ay = y + box_h / 2
                c.setStrokeColor(MUTED)
                c.setLineWidth(1)
                c.line(ax, ay, ax + gap - 3.2 * mm, ay)
                c.setFillColor(MUTED)
                c.line(ax + gap - 3.2 * mm, ay, ax + gap - 5.2 * mm, ay + 2 * mm)
                c.line(ax + gap - 3.2 * mm, ay, ax + gap - 5.2 * mm, ay - 2 * mm)


class ArchitectureDiagram(Flowable):
    def __init__(self, width=170 * mm, height=70 * mm):
        super().__init__()
        self.width = width
        self.height = height

    def wrap(self, availWidth, availHeight):
        self.width = min(self.width, availWidth)
        return self.width, self.height

    def box(self, x, y, w, h, title, body, fill, stroke):
        c = self.canv
        c.setFillColor(fill)
        c.setStrokeColor(stroke)
        c.roundRect(x, y, w, h, 5, stroke=1, fill=1)
        c.setFillColor(INK)
        c.setFont(FONT_BOLD, 8.3)
        c.drawString(x + 4, y + h - 12, title)
        c.setFont(FONT_REG, 7.1)
        for i, line in enumerate(body):
            c.drawString(x + 4, y + h - 24 - i * 9, line)

    def arrow(self, x1, y1, x2, y2):
        c = self.canv
        c.setStrokeColor(MUTED)
        c.setLineWidth(1)
        c.line(x1, y1, x2, y2)
        c.setFillColor(MUTED)
        c.circle(x2, y2, 1.5, stroke=0, fill=1)

    def draw(self):
        w = self.width
        c = self.canv
        c.setFillColor(PAPER)
        c.roundRect(0, 0, w, self.height, 7, stroke=0, fill=1)
        bw = (w - 16 * mm) / 3
        top_y = 40 * mm
        low_y = 10 * mm
        self.box(5 * mm, top_y, bw, 22 * mm, "Core", ["GameInitializer", "GameStateManager", "RunEconomyManager"], SOFT_BLUE, BLUE)
        self.box(8 * mm + bw, top_y, bw, 22 * mm, "Stage", ["StageManager", "IStageRouteProvider", "StageNodeDefinition"], SOFT_TEAL, TEAL)
        self.box(11 * mm + bw * 2, top_y, bw, 22 * mm, "Combat", ["BattleManager", "BattleField", "Unit / Action"], SOFT_CORAL, CORAL)
        self.box(5 * mm, low_y, bw, 22 * mm, "Growth", ["RewardData", "ShopOfferData", "RunShopStateRepository"], SOFT_AMBER, AMBER)
        self.box(8 * mm + bw, low_y, bw, 22 * mm, "Save", ["SaveManager", "SaveData", "ES3 slot file"], SOFT_GREEN, GREEN)
        self.box(11 * mm + bw * 2, low_y, bw, 22 * mm, "UI", ["BattleUIManager", "RewardUIManager", "MapManager"], colors.white, LINE)
        self.arrow(5 * mm + bw, top_y + 11 * mm, 8 * mm + bw, top_y + 11 * mm)
        self.arrow(8 * mm + bw * 2, top_y + 11 * mm, 11 * mm + bw * 2, top_y + 11 * mm)
        self.arrow(8 * mm + bw * 1.5, top_y, 8 * mm + bw * 1.5, low_y + 22 * mm)
        self.arrow(11 * mm + bw * 2.5, top_y, 11 * mm + bw * 2.5, low_y + 22 * mm)
        self.arrow(5 * mm + bw, low_y + 11 * mm, 8 * mm + bw, low_y + 11 * mm)


def make_status_table():
    rows = [
        ["영역", "현재 상태", "근거", "다음 과제"],
        ["전투", "완료", "BattleManager, Unit, ActionInstance, BattleUIManager가 턴 진행과 선택 UI를 담당", "전투 로그, 대상 선택 UX, 연출 보강"],
        ["스테이지", "완료", "StageManager가 IStageRouteProvider와 StageNodeBehaviour를 통해 노드 실행", "DAG 선택 UI와 챕터별 라우트 확장"],
        ["보상", "완료", "StageRewardExecutor가 보상 후보 생성, 적용 검증, UI/자동 적용 흐름 처리", "보상 종류와 밸런스 확장"],
        ["상점/경제", "완료", "ShopOfferData, RunEconomyManager, RunShopStateRepository로 가격/재고/구매 상태 유지", "스테이지별 상점 풀 세분화"],
        ["저장/로드", "완료", "SaveData가 라우트, 인벤토리, 덱, 골드, 상점 상태를 보존하고 GameInitializer가 복구", "전체 Play Mode 복구 시나리오 반복 검증"],
        ["UI/연출", "진행중", "BattleUIManager, RewardUIManager, MapManager 기반 화면 갱신", "피드백, 애니메이션, 사운드, 에셋 톤 통일"],
    ]
    data = [[para(cell, "CardTitle" if r == 0 else "SmallK") for cell in row] for r, row in enumerate(rows)]
    t = Table(data, colWidths=[21 * mm, 20 * mm, 78 * mm, 50 * mm], repeatRows=1)
    t.setStyle(TableStyle([
        ("BACKGROUND", (0, 0), (-1, 0), INK),
        ("TEXTCOLOR", (0, 0), (-1, 0), colors.white),
        ("FONTNAME", (0, 0), (-1, 0), FONT_BOLD),
        ("BACKGROUND", (0, 1), (1, 5), SOFT_GREEN),
        ("BACKGROUND", (0, 6), (1, 6), SOFT_AMBER),
        ("GRID", (0, 0), (-1, -1), 0.4, LINE),
        ("VALIGN", (0, 0), (-1, -1), "TOP"),
        ("LEFTPADDING", (0, 0), (-1, -1), 5),
        ("RIGHTPADDING", (0, 0), (-1, -1), 5),
        ("TOPPADDING", (0, 0), (-1, -1), 5),
        ("BOTTOMPADDING", (0, 0), (-1, -1), 5),
    ]))
    return t


def page_header_footer(canvas, doc):
    canvas.saveState()
    canvas.setFillColor(PAPER)
    canvas.rect(0, PAGE_H - 13 * mm, PAGE_W, 13 * mm, stroke=0, fill=1)
    canvas.setFillColor(TEAL)
    canvas.rect(0, PAGE_H - 13 * mm, PAGE_W, 1.4 * mm, stroke=0, fill=1)
    canvas.setFont(FONT_BOLD, 8)
    canvas.setFillColor(MUTED)
    canvas.drawString(MARGIN_X, PAGE_H - 8.5 * mm, "JolupProject 통합 진행상황 보고서")
    canvas.setFont(FONT_REG, 7.5)
    canvas.drawRightString(PAGE_W - MARGIN_X, PAGE_H - 8.5 * mm, "2026.06.12")
    canvas.setStrokeColor(LINE)
    canvas.line(MARGIN_X, 12 * mm, PAGE_W - MARGIN_X, 12 * mm)
    canvas.setFont(FONT_REG, 7.5)
    canvas.setFillColor(MUTED)
    canvas.drawRightString(PAGE_W - MARGIN_X, 7 * mm, f"{doc.page}")
    canvas.restoreState()


def cover(canvas, doc):
    canvas.saveState()
    canvas.setFillColor(INK)
    canvas.rect(0, 0, PAGE_W, PAGE_H, stroke=0, fill=1)
    canvas.setFillColor(TEAL)
    canvas.rect(0, PAGE_H - 60 * mm, PAGE_W, 60 * mm, stroke=0, fill=1)
    canvas.setFillColor(BLUE)
    canvas.rect(0, PAGE_H - 63 * mm, PAGE_W, 5 * mm, stroke=0, fill=1)
    canvas.setFont(FONT_BOLD, 25)
    canvas.setFillColor(colors.white)
    canvas.drawCentredString(PAGE_W / 2, PAGE_H - 38 * mm, "JolupProject 통합 진행상황 보고서")
    canvas.setFont(FONT_REG, 12)
    canvas.drawCentredString(PAGE_W / 2, PAGE_H - 49 * mm, "AI 기반 덱 빌딩 로그라이크 게임 개발")
    canvas.setFont(FONT_REG, 9.5)
    canvas.setFillColor(colors.HexColor("#E8EDF2"))
    canvas.drawCentredString(PAGE_W / 2, PAGE_H - 58 * mm, "개념도, 시스템 구성도, 중간 발표, 구현방법 자료를 현재 코드 상태에 맞춰 재구성")

    labels = ["전투", "스테이지", "보상", "상점", "저장"]
    palette = [CORAL, TEAL, AMBER, BLUE, GREEN]
    box_w = 28 * mm
    start = (PAGE_W - (box_w * len(labels) + 4 * mm * (len(labels) - 1))) / 2
    for i, label in enumerate(labels):
        x = start + i * (box_w + 4 * mm)
        canvas.setFillColor(palette[i])
        canvas.roundRect(x, PAGE_H - 96 * mm, box_w, 16 * mm, 6, stroke=0, fill=1)
        canvas.setFont(FONT_BOLD, 10.5)
        canvas.setFillColor(colors.white)
        canvas.drawCentredString(x + box_w / 2, PAGE_H - 90 * mm, label)

    y = PAGE_H - 132 * mm
    canvas.setFillColor(colors.HexColor("#2A3441"))
    canvas.roundRect(MARGIN_X, y - 14 * mm, PAGE_W - MARGIN_X * 2, 45 * mm, 7, stroke=0, fill=1)
    canvas.setFillColor(colors.white)
    canvas.setFont(FONT_BOLD, 12)
    canvas.drawString(MARGIN_X + 8 * mm, y + 20 * mm, "작성 기준")
    canvas.setFont(FONT_REG, 9)
    for j, line in enumerate([
        "원본 산출물의 초기 목표와 시스템 설명을 보존하되, 현재 프로젝트 코드에 없는 클래스명과 완료 범위는 정정했습니다.",
        "현재 구현 근거는 Assets/Script, Assets/ScriptableData, Verification 폴더의 실제 파일을 기준으로 확인했습니다.",
        "그래픽은 원본별 스타일을 섞지 않고 같은 팔레트, 표, 흐름도 규칙으로 다시 제작했습니다.",
    ]):
        canvas.drawString(MARGIN_X + 8 * mm, y + 7 * mm - j * 8 * mm, line)

    canvas.setFont(FONT_REG, 9.5)
    canvas.setFillColor(colors.HexColor("#CBD5DE"))
    canvas.drawString(MARGIN_X, 25 * mm, "안성범 21017104 | 수원대학교 미디어SW학과 | 2026.06.12")
    canvas.restoreState()


def source_note():
    return para(
        "취합 자료: 3주차 개념도 PDF, 4주차 시스템 구성도 PDF, 중간보고 PPTX, 7주차 구현방법 MD. "
        "정정 기준: 현재 코드에는 별도 StageRouteManager/StageRewardFlowManager/StageShopFlowManager가 아니라 "
        "StageManager, IStageRouteProvider, StageRewardExecutor, StageShopExecutor 구조가 사용됩니다.",
        "SmallK",
    )


def build():
    doc = BaseDocTemplate(
        str(OUT),
        pagesize=A4,
        leftMargin=MARGIN_X,
        rightMargin=MARGIN_X,
        topMargin=MARGIN_TOP,
        bottomMargin=MARGIN_BOTTOM,
        title="JolupProject 통합 진행상황 보고서",
        author="Codex",
    )
    frame = Frame(MARGIN_X, MARGIN_BOTTOM, PAGE_W - 2 * MARGIN_X, PAGE_H - MARGIN_TOP - MARGIN_BOTTOM, id="main")
    doc.addPageTemplates([
        PageTemplate(id="cover", frames=[frame], onPage=cover, autoNextPageTemplate="body"),
        PageTemplate(id="body", frames=[frame], onPage=page_header_footer),
    ])

    story = [Spacer(1, 235 * mm), PageBreak()]
    story.append(para("1. 통합 요약", "H1"))
    story.append(source_note())
    story.append(Spacer(1, 5 * mm))
    story.append(two_cards(
        card("프로젝트 목표", "Unity 2D와 C#을 기반으로 카드/행동 선택이 전투 결과에 직접 반영되는 턴제 덱 빌딩 로그라이크 프로토타입을 구현합니다. 현재 목표는 완성 콘텐츠보다 전투, 스테이지, 보상, 상점, 저장이 이어지는 MVP 루프 검증입니다.", SOFT_BLUE, BLUE),
        card("현재 결론", "초기 3주차 설계의 전투 중심 구조가 현재는 런 단위 플레이 루프로 확장되었습니다. 전투, 스테이지 노드, 보상, 상점, 경제는 구현 완료 범위로 볼 수 있고 저장/로드와 UI/연출은 검증 및 폴리싱이 남아 있습니다.", SOFT_TEAL, TEAL),
    ))
    story.append(Spacer(1, 8 * mm))
    story.append(para("핵심 플레이 루프", "H2"))
    story.append(FlowDiagram(["런 선택\n/초기화", "노드 생성\n/진입", "전투 실행\n/승패", "보상 선택\n/상점 구매", "저장\n/다음 노드"], [BLUE, TEAL, CORAL, AMBER, GREEN]))
    story.append(para(
        "원본 자료는 초기 설계부터 중간 구현까지의 변화를 담고 있습니다. 최종본에서는 오래된 설계명은 최신 코드 구조로 바꾸고, 실제로 확인 가능한 구현 범위와 향후 과제를 분리했습니다.",
        "BodyK",
    ))

    story.append(PageBreak())
    story.append(para("2. 현재 시스템 구조", "H1"))
    story.append(para("현재 프로젝트는 기능 폴더가 Core, Combat, Stage, Rewards, Shop, Save, UI 등으로 나뉘며, ScriptableObject 데이터와 매니저/실행기 계층을 함께 사용합니다.", "BodyK"))
    story.append(ArchitectureDiagram())
    story.append(Spacer(1, 5 * mm))
    story.append(para("구조 해석", "H2"))
    story.append(bullet_items([
        "GameInitializer는 새 게임과 이어하기 진입점을 통제하고, 인벤토리, 골드, 상점 상태, 스테이지 라우트, 스토리 상태를 순서대로 초기화 또는 복구합니다.",
        "StageManager는 현재 노드 실행을 조율하며, 전투/보상/상점 실행 책임은 StageBattleExecutor, StageRewardExecutor, StageShopExecutor에 위임합니다.",
        "StageRunConfiguration과 StageRouteConfiguration은 현재 런의 라우트 제공자를 생성하고, IStageRouteProvider는 노드 목록, 현재 노드, 저장/복구 계약을 제공합니다.",
        "BattleUIManager, RewardUIManager, MapManager는 로직 이벤트와 런 상태를 화면에 연결하는 UI 계층입니다.",
    ]))

    story.append(PageBreak())
    story.append(para("3. 구현 현황 매트릭스", "H1"))
    story.append(make_status_table())
    story.append(Spacer(1, 6 * mm))
    story.append(para("초기 설계 대비 변경점", "H2"))
    story.append(two_cards(
        card("3주차 설계", "TestLogic, RewardManager, UIManager 등 포괄적 이름으로 전투와 확장 요소를 구상했습니다. 저장, 보상, 애니메이션, 사운드, 상태이상은 향후 확장 요소로 분류되어 있었습니다.", SOFT_CORAL, CORAL),
        card("현재 구현", "BattleManager와 StageManager 중심 구조로 재배치되었고, 보상/상점/경제/저장은 실제 런 데이터에 연결되었습니다. 다만 연출, 사운드, 전투 로그, 상태이상 콘텐츠 확장은 아직 폴리싱 과제로 분리하는 것이 정확합니다.", SOFT_GREEN, GREEN),
    ))

    story.append(PageBreak())
    story.append(para("4. 전투 시스템", "H1"))
    story.append(two_cards(
        card("데이터와 런타임 분리", "UnitData와 Action은 정적 정의를 담당하고, Unit과 ActionInstance는 전투 중 HP, 피로도, Flow, 보호막, 장착 행동 상태를 관리합니다. 이 구조는 행동 카드 추가와 밸런스 조정에 유리합니다.", SOFT_BLUE, BLUE),
        card("전투 실행 흐름", "BattleManager는 아군/적 스폰, 턴 순서, 행동 실행, 승패 판정을 수행합니다. StageBattleExecutor는 전투 노드 진입 시 적 데이터를 해석하고 생존 아군의 전투 상태를 초기화한 뒤 전투를 시작합니다.", SOFT_CORAL, CORAL),
    ))
    story.append(Spacer(1, 6 * mm))
    story.append(para("전투 결과 연결", "H2"))
    story.append(FlowDiagram(["행동 선택", "수치 계산", "상태 갱신", "승패 판정", "스테이지 전달"], [TEAL, AMBER, BLUE, CORAL, GREEN], height=32 * mm))
    story.append(bullet_items([
        "플레이어 입력이 필요한 순간 UI 이벤트를 통해 행동 선택 UI가 표시됩니다.",
        "적 전멸 시 스테이지 클리어, 골드 획득, 다음 노드 진행으로 연결됩니다.",
        "아군 전멸 시 StageManager.GameOver가 전투 루프 중단과 게임오버 UI 표시를 담당합니다.",
        "전투 로그, 취소/대상 선택 UX, 애니메이션과 사운드는 계산 로직과 분리해 후속 개선 대상으로 남겨두는 것이 현재 상태에 맞습니다.",
    ]))

    story.append(PageBreak())
    story.append(para("5. 스테이지, 보상, 상점", "H1"))
    story.append(para("스테이지 진행은 하드코딩된 순서가 아니라 StageRunConfiguration, StageRouteConfiguration, StageNodeDefinition, StageNodeBehaviour 조합으로 구성됩니다.", "BodyK"))
    story.append(FlowDiagram(["StageRun\nConfiguration", "Route\nProvider", "Node\nDefinition", "Node\nBehaviour", "Executor"], [BLUE, TEAL, AMBER, CORAL, GREEN], height=32 * mm))
    story.append(Spacer(1, 6 * mm))
    story.append(two_cards(
        card("보상 흐름", "StageRewardExecutor가 보상 풀을 해석하고, WeightedRandomSelector로 후보를 뽑은 뒤 RewardApplicationResult로 적용 가능 여부를 확인합니다. UI가 준비되지 않은 경우 첫 적용 가능한 보상을 자동 적용하는 fallback도 있습니다.", SOFT_AMBER, AMBER),
        card("상점 흐름", "StageShopExecutor는 ShopPoolData에서 상품을 생성하고, RunShopStateRepository로 방문, 구매, 재고 상태를 유지합니다. 구매 실패 시 골드 차감이 롤백되는 방어 로직도 포함되어 있습니다.", SOFT_TEAL, TEAL),
    ))
    story.append(Spacer(1, 5 * mm))
    story.append(bullet_items([
        "RewardData는 최대 HP, 공격, 방어, 속도, 다음 전투 보호막, 행동 추가 등 보상 효과를 정의합니다.",
        "ShopOfferData는 가격, 재고, 가중치, 유니크 여부, 런당 1회 등장 여부를 관리합니다.",
        "RunEconomyManager는 골드 획득/소비와 변경 이벤트를 담당해 전투 결과와 상점 이용을 연결합니다.",
    ]))

    story.append(PageBreak())
    story.append(para("6. 저장/로드와 UI 연동", "H1"))
    story.append(two_cards(
        card("저장 데이터", "SaveData는 StoryData와 StageProgressData를 분리합니다. StageProgressData에는 라우트, 인벤토리, 덱, 골드, 상점 상태가 포함되어 중단 이후 이어하기를 위한 기본 구조가 마련되어 있습니다.", SOFT_GREEN, GREEN),
        card("복구 흐름", "GameInitializer는 SaveManager에서 읽은 데이터를 기반으로 InventoryManager, RunEconomyManager, RunShopStateRepository, StageManager, StoryManager를 순서대로 복구합니다.", SOFT_BLUE, BLUE),
    ))
    story.append(Spacer(1, 6 * mm))
    story.append(para("저장/로드 범위", "H2"))
    rows = [
        ["데이터 범위", "현재 반영"],
        ["스테이지 라우트", "StageManager.CaptureRouteSaveData / RestoreRouteFromSaveData"],
        ["인벤토리", "InventoryManager.ExportSaveData / InitializeFromLoad"],
        ["덱", "SaveData 구조에 PlayerDeckSaveData 포함"],
        ["경제", "EconomySaveData.currentGold 저장과 RunEconomyManager 복구"],
        ["상점", "ShopSaveData.shopStates와 RunShopStateRepository Import/Export"],
        ["스토리", "StorySaveData.activeStoryKeys와 StoryManager 복구"],
    ]
    table = Table([[para(c, "CardTitle" if r == 0 else "SmallK") for c in row] for r, row in enumerate(rows)], colWidths=[52 * mm, 116 * mm])
    table.setStyle(TableStyle([
        ("BACKGROUND", (0, 0), (-1, 0), INK),
        ("TEXTCOLOR", (0, 0), (-1, 0), colors.white),
        ("GRID", (0, 0), (-1, -1), 0.4, LINE),
        ("BACKGROUND", (0, 1), (-1, -1), colors.white),
        ("LEFTPADDING", (0, 0), (-1, -1), 6),
        ("RIGHTPADDING", (0, 0), (-1, -1), 6),
        ("TOPPADDING", (0, 0), (-1, -1), 5),
        ("BOTTOMPADDING", (0, 0), (-1, -1), 5),
    ]))
    story.append(table)

    story.append(PageBreak())
    story.append(para("7. 검증 결과와 남은 위험", "H1"))
    story.append(two_cards(
        card("자동 검증 근거", "Verification 폴더의 Unity EditMode 테스트 XML에서 보상 플로우 3개, 상점 플로우 3개 테스트가 Passed로 기록되어 있습니다. RewardWeightedSelectionTests는 0 가중치 제외, 중복 제거, 레거시 보상 목록 fallback을 검증합니다.", SOFT_GREEN, GREEN),
        card("주의할 표현", "전체 게임 플레이가 완전히 QA 완료되었다고 쓰면 과장입니다. 현재 정확한 표현은 보상/상점 주요 로직과 컴파일 로그는 검증했고, 저장/로드 전체 시나리오와 UI/연출은 Play Mode 수동 검증 및 폴리싱이 필요하다는 것입니다.", SOFT_CORAL, CORAL),
    ))
    story.append(Spacer(1, 6 * mm))
    story.append(para("검증 항목", "H2"))
    story.append(bullet_items([
        "stage-reward-flow-tests.xml: 3 total, 3 passed, 0 failed.",
        "stage-shop-flow-tests.xml: 3 total, 3 passed, 0 failed.",
        "green compile 로그: stage-reward-flow-green-compile.log, shopflow-green-compile.log.",
        "남은 검증: 저장 후 재실행 복구, 게임오버 이후 허브 복귀, DAG 노드 선택 UI, 실제 Unity Editor Play Mode에서의 장시간 런 진행.",
    ]))

    story.append(PageBreak())
    story.append(para("8. 향후 계획", "H1"))
    rows = [
        [card("1순위 - 안정화", "저장/로드 전체 시나리오, 게임오버, 허브 복귀, 재시작 흐름을 실제 Play Mode에서 반복 검증합니다.", SOFT_GREEN, GREEN),
         card("2순위 - 플레이 피드백", "전투 로그, 행동 선택 취소, 대상 선택, 피로도/Flow 표시, 피해 결과 피드백을 강화합니다.", SOFT_BLUE, BLUE)],
        [card("3순위 - 콘텐츠 확장", "보상 유형, 상점 풀, 스테이지별 노드 구성, 적 패턴과 보스 기믹을 확장합니다.", SOFT_AMBER, AMBER),
         card("4순위 - 그래픽/사운드", "AI 생성 에셋과 직접 제작 리소스의 톤을 맞추고, 애니메이션, 효과음, 배경음 적용 범위를 정리합니다.", SOFT_CORAL, CORAL)],
    ]
    grid = Table(rows, colWidths=[85 * mm, 85 * mm])
    grid.setStyle(TableStyle([
        ("VALIGN", (0, 0), (-1, -1), "TOP"),
        ("LEFTPADDING", (0, 0), (-1, -1), 0),
        ("RIGHTPADDING", (0, 0), (-1, -1), 0),
        ("TOPPADDING", (0, 0), (-1, -1), 3),
        ("BOTTOMPADDING", (0, 0), (-1, -1), 3),
    ]))
    story.append(grid)
    story.append(Spacer(1, 8 * mm))
    story.append(para("최종 정리", "H2"))
    story.append(para(
        "JolupProject는 초기의 턴제 전투 설계에서 출발해 현재는 전투, 스테이지 노드, 보상, 상점, 경제, 저장 구조가 연결된 로그라이크형 MVP로 확장되었습니다. "
        "최종 발표 또는 보고서에서는 구현 완료 영역과 검증 필요 영역을 분리해 설명하는 것이 가장 정확하며, 남은 기간에는 시스템을 더 크게 바꾸기보다 UI/UX와 플레이 검증 밀도를 높이는 방향이 적절합니다.",
        "BodyK",
    ))

    doc.build(story)
    print(OUT)


if __name__ == "__main__":
    build()
