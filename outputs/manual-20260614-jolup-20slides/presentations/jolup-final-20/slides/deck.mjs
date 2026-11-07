const C = {
  ink: "#1D252C",
  paper: "#F6F1E7",
  white: "#FFFFFF",
  muted: "#69737D",
  line: "#DDD4C5",
  mint: "#1F9E8A",
  amber: "#D89A25",
  coral: "#D9594C",
  blue: "#3D6EA8",
  plum: "#6E4C83",
  dark: "#111821",
};

function setFonts(ctx) {
  ctx.fonts.title = "Malgun Gothic";
  ctx.fonts.body = "Malgun Gothic";
  ctx.fonts.mono = "Consolas";
}

function rect(ctx, slide, x, y, width, height, fill, line = "#00000000", lw = 0) {
  return ctx.addShape(slide, {
    x,
    y,
    width,
    height,
    fill,
    line: ctx.line(line, lw),
  });
}

function text(ctx, slide, value, x, y, width, height, opts = {}) {
  return ctx.addText(slide, {
    text: value,
    x,
    y,
    width,
    height,
    fontSize: opts.size ?? 22,
    bold: opts.bold ?? false,
    color: opts.color ?? C.ink,
    typeface: opts.face ?? ctx.fonts.body,
    align: opts.align ?? "left",
    valign: opts.valign ?? "top",
    fill: opts.fill ?? "#00000000",
    insets: opts.insets ?? { left: 0, right: 0, top: 0, bottom: 0 },
  });
}

function base(slide) {
  slide.background.fill = C.paper;
}

function pill(ctx, slide, label, x, y, width, color = C.mint) {
  rect(ctx, slide, x, y, width, 32, color);
  text(ctx, slide, label, x + 14, y + 5, width - 28, 23, {
    size: 14,
    bold: true,
    color: C.white,
    align: "center",
    valign: "middle",
  });
}

function footer(ctx, slide, n, source = "졸업프로젝트 논문 및 프로젝트 산출물 기반") {
  text(ctx, slide, source, 70, 674, 730, 22, { size: 11, color: "#7E8790" });
  text(ctx, slide, String(n).padStart(2, "0"), 1150, 670, 60, 26, {
    size: 15,
    bold: true,
    color: "#7E8790",
    align: "right",
  });
}

function header(ctx, slide, n, kicker, title, subtitle, source) {
  pill(ctx, slide, kicker, 70, 42, 168, C.mint);
  text(ctx, slide, title, 70, 88, 830, 86, {
    size: 34,
    bold: true,
    face: ctx.fonts.title,
    color: C.ink,
  });
  if (subtitle) {
    text(ctx, slide, subtitle, 72, 178, 890, 42, { size: 17, color: C.muted });
  }
  footer(ctx, slide, n, source);
}

function bulletList(ctx, slide, items, x, y, width, opts = {}) {
  const gap = opts.gap ?? 54;
  items.forEach((item, i) => {
    const yy = y + i * gap;
    rect(ctx, slide, x, yy + 8, 9, 9, opts.color ?? C.mint);
    text(ctx, slide, item, x + 24, yy, width - 24, opts.height ?? 43, {
      size: opts.size ?? 19,
      color: opts.textColor ?? C.ink,
    });
  });
}

function card(ctx, slide, title, body, x, y, width, height, accent = C.mint) {
  rect(ctx, slide, x, y, width, height, C.white, C.line, 1.4);
  rect(ctx, slide, x, y, 8, height, accent);
  text(ctx, slide, title, x + 24, y + 20, width - 48, 30, {
    size: 20,
    bold: true,
    color: C.ink,
  });
  text(ctx, slide, body, x + 24, y + 60, width - 48, height - 76, {
    size: 16,
    color: C.muted,
  });
}

async function image(ctx, slide, name, x, y, width, height, fit = "contain") {
  await ctx.addImage(slide, {
    path: `${ctx.assetDir}/${name}`,
    x,
    y,
    width,
    height,
    fit,
  });
}

function stat(ctx, slide, value, label, x, y, color) {
  rect(ctx, slide, x, y, 178, 86, C.white, C.line, 1.2);
  text(ctx, slide, value, x + 18, y + 14, 142, 34, { size: 27, bold: true, color });
  text(ctx, slide, label, x + 18, y + 50, 142, 24, { size: 14, color: C.muted });
}

function flow(ctx, slide, items, x, y, boxW, boxH, gap) {
  items.forEach((item, i) => {
    const xx = x + i * (boxW + gap);
    rect(ctx, slide, xx, y, boxW, boxH, item.color);
    text(ctx, slide, item.label, xx + 10, y + 22, boxW - 20, 30, {
      size: 20,
      bold: true,
      color: C.white,
      align: "center",
      valign: "middle",
    });
    if (i < items.length - 1) {
      text(ctx, slide, ">", xx + boxW + 12, y + 26, gap - 24, 28, {
        size: 28,
        bold: true,
        color: C.ink,
        align: "center",
      });
    }
  });
}

function makeSlide(presentation, ctx) {
  setFonts(ctx);
  const slide = presentation.slides.add();
  base(slide);
  return slide;
}

export async function slide01(presentation, ctx) {
  const slide = makeSlide(presentation, ctx);
  rect(ctx, slide, 0, 0, 760, 720, C.dark);
  await image(ctx, slide, "map_front.png", 690, 0, 590, 720, "cover");
  rect(ctx, slide, 690, 0, 132, 720, "#111821E6");
  pill(ctx, slide, "졸업프로젝트 발표", 72, 70, 160, C.amber);
  text(ctx, slide, "Unity를 사용한\n로그라이크 게임 개발", 70, 150, 610, 135, {
    size: 46,
    bold: true,
    color: C.white,
    face: ctx.fonts.title,
  });
  text(ctx, slide, "이제 전투, DAG 스테이지, 보상/상점/저장 시스템과 생성형 AI 활용 평가", 74, 330, 570, 74, {
    size: 21,
    color: "#DCE8E4",
  });
  text(ctx, slide, "미디어SW 21017104 안성범", 74, 585, 420, 34, {
    size: 20,
    color: C.amber,
    bold: true,
  });
  text(ctx, slide, "기존 발표자료 및 졸업프로젝트 논문 기반", 70, 674, 500, 22, {
    size: 11,
    color: "#8C969E",
  });
  text(ctx, slide, "01", 594, 670, 48, 26, {
    size: 15,
    bold: true,
    color: "#8C969E",
    align: "right",
  });
  return slide;
}

export async function slide02(presentation, ctx) {
  const slide = makeSlide(presentation, ctx);
  header(ctx, slide, 2, "발표 흐름", "구현 구조와 AI 활용 평가를 함께 설명한다", "프로젝트에 구현된 기능을 먼저 정리하고, 개발 과정에서 AI가 준 효과와 한계를 뒤에서 분리해 다룬다.", "논문 목차, 기존 발표자료");
  const items = [
    ["01", "연구 배경과 범위", "왜 로그라이크 구조를 구현 대상으로 삼았는가"],
    ["02", "전체 게임 루프", "전투, 보상, 스테이지 선택이 반복되는 진행 구조"],
    ["03", "핵심 시스템", "전투, DAG 스테이지, 보상, 상점, 저장"],
    ["04", "AI 활용 평가", "생산성 향상과 검증 필요성을 함께 분석"],
    ["05", "결론과 개선 방향", "보스/적 다양화, 밸런스 조정, 콘텐츠 확장"],
  ];
  items.forEach(([no, title, body], i) => {
    const y = 245 + i * 72;
    text(ctx, slide, no, 88, y, 52, 38, { size: 28, bold: true, color: C.mint, align: "center" });
    rect(ctx, slide, 160, y + 7, 2, 44, i === items.length - 1 ? "#00000000" : C.line, C.line, 1);
    text(ctx, slide, title, 194, y, 330, 28, { size: 21, bold: true });
    text(ctx, slide, body, 528, y + 2, 610, 28, { size: 18, color: C.muted });
  });
  return slide;
}

export async function slide03(presentation, ctx) {
  const slide = makeSlide(presentation, ctx);
  header(ctx, slide, 3, "연구 배경", "짧은 개발 기간 안에 여러 시스템을 연결해야 했다", "로그라이크는 반복 플레이, 선택 기반 성장, 전투와 보상 연결이 핵심이라 구조 설계 난도가 높다.", "논문 1.1 연구 배경 및 목적");
  card(ctx, slide, "문제 인식", "전투 로직, 스테이지 구조, 보상 처리, 저장 기능이 서로 맞물려야 하므로 단일 기능 구현보다 연결 구조가 중요했다.", 76, 260, 340, 190, C.coral);
  card(ctx, slide, "개발 목표", "Unity와 C# 기반으로 이제 전투 방식의 로그라이크 게임 핵심 루프를 구현하는 것을 목표로 삼았다.", 470, 260, 340, 190, C.mint);
  card(ctx, slide, "분석 목표", "생성형 AI를 코드 작성, 구조 설계, 오류 분석, 문서화 보조에 사용하며 효과와 한계를 함께 분석했다.", 864, 260, 340, 190, C.amber);
  text(ctx, slide, "핵심은 그래픽 완성도보다 게임 진행을 지탱하는 시스템 구조다.", 150, 545, 980, 42, {
    size: 26,
    bold: true,
    align: "center",
  });
  return slide;
}

export async function slide04(presentation, ctx) {
  const slide = makeSlide(presentation, ctx);
  header(ctx, slide, 4, "연구 범위", "전투부터 저장까지 반복 플레이의 최소 구조를 구현했다", "그래픽 리소스 완성보다 전투와 진행 시스템의 연결을 중심으로 범위를 정했다.", "논문 1.2 연구 범위 및 방법");
  bulletList(ctx, slide, [
    "이제 전투 시스템: 속도 기반 턴 순서, 공격/방어 행동, 체력·보호막·Flow 자원 처리",
    "스테이지 진행: 선형 진행과 DAG 기반 분기 경로를 포함한 다음 노드 선택 구조",
    "보상/상점: RewardData, RewardPoolData, 상점 데이터와 골드 기반 구매 흐름",
    "저장/초기화: Easy Save 3를 사용해 진행 상태, 인벤토리, 골드, 상점 상태를 저장",
  ], 92, 250, 760, { gap: 70, size: 20, color: C.mint });
  await image(ctx, slide, "01_overall_game_structure.png", 885, 245, 290, 290);
  text(ctx, slide, "시스템 연결을 검증 가능한 형태로 구성", 880, 550, 305, 34, { size: 18, bold: true, align: "center" });
  return slide;
}

export async function slide05(presentation, ctx) {
  const slide = makeSlide(presentation, ctx);
  header(ctx, slide, 5, "관련 기술", "장르 구조, Unity 구현, AI 보조를 하나의 개발 흐름으로 사용했다", "논문은 로그라이크 특성, Unity/C# 기반 개발, 생성형 AI 활용을 관련 기술로 정리한다.", "논문 2장 관련 기술");
  card(ctx, slide, "로그라이크 특성", "반복 플레이, 선택에 따른 성장, 실패 후 초기화, 보상 선택이 플레이 경험을 만든다.", 78, 258, 330, 190, C.coral);
  card(ctx, slide, "Unity / C#", "게임 오브젝트, UI, 씬 구성과 C# 스크립트로 전투·스테이지·저장 로직을 구현했다.", 474, 258, 330, 190, C.blue);
  card(ctx, slide, "생성형 AI", "코드 작성, 오류 분석, 리팩터링 방향, 그래픽 에셋 초안, 문서 작업 보조에 활용했다.", 870, 258, 330, 190, C.amber);
  text(ctx, slide, "AI는 대체 수단이 아니라 검토와 수정이 필요한 개발 보조 도구로 다뤘다.", 126, 566, 1030, 40, { size: 24, bold: true, align: "center" });
  return slide;
}

export async function slide06(presentation, ctx) {
  const slide = makeSlide(presentation, ctx);
  header(ctx, slide, 6, "전체 구조", "게임은 전투, 보상, 선택, 다음 스테이지가 반복되는 흐름으로 동작한다", "메인 화면에서 시작해 전투에 진입하고, 승리 후 보상과 스테이지 선택으로 이어진다.", "논문 3.2 전체 게임 구조");
  await image(ctx, slide, "01_overall_game_structure.png", 82, 240, 520, 330);
  bulletList(ctx, slide, [
    "GameStateManager는 Title, Lobby, InGame 상태를 구분한다.",
    "GameInitializer는 저장 데이터 로드와 초기화 순서를 담당한다.",
    "StageManager는 현재 노드와 다음 진행 경로를 관리한다.",
    "전투, 보상, 상점 노드는 종류에 따라 별도 실행 흐름으로 처리된다.",
  ], 650, 246, 520, { gap: 62, size: 19, color: C.blue });
  return slide;
}

export async function slide07(presentation, ctx) {
  const slide = makeSlide(presentation, ctx);
  header(ctx, slide, 7, "상태 관리", "초기화와 상태 전환이 전투 루프의 진입점을 안정화한다", "게임 시작, 저장 데이터 로드, 파티·인벤토리·스테이지 루트 생성이 순서 있게 수행된다.", "논문 3.2, 3.5");
  flow(ctx, slide, [
    { label: "Title", color: C.blue },
    { label: "Lobby", color: C.mint },
    { label: "InGame", color: C.coral },
    { label: "GameOver", color: C.plum },
  ], 92, 305, 190, 82, 56);
  card(ctx, slide, "GameInitializer", "게임 시작 또는 저장 데이터 로드 시 필요한 초기화 순서를 제어한다.", 94, 470, 330, 130, C.mint);
  card(ctx, slide, "GameStateManager", "화면과 진행 흐름을 Title, Lobby, InGame 등 상위 상태로 구분한다.", 474, 470, 330, 130, C.blue);
  card(ctx, slide, "SaveManager", "스테이지 진행, 인벤토리, 골드, 상점 상태와 같은 진행 정보를 저장한다.", 854, 470, 330, 130, C.amber);
  return slide;
}

export async function slide08(presentation, ctx) {
  const slide = makeSlide(presentation, ctx);
  header(ctx, slide, 8, "전투 시스템", "BattleManager가 턴 흐름과 전투 종료를 조율한다", "아군과 적 유닛을 배치하고, 속도 값을 기준으로 행동 순서를 결정한다.", "논문 3.3 이제 전투 시스템");
  await image(ctx, slide, "02_turn_based_combat_system.png", 84, 235, 520, 340);
  card(ctx, slide, "전투 시작", "아군과 적 유닛을 전투 필드에 배치하고 살아 있는 유닛 목록을 가져온다.", 650, 245, 505, 105, C.blue);
  card(ctx, slide, "턴 순서", "각 유닛의 속도 값을 기준으로 행동 순서를 정렬한다.", 650, 375, 505, 105, C.mint);
  card(ctx, slide, "전투 종료", "적이 모두 사망하면 스테이지 클리어, 아군이 모두 사망하면 게임 오버로 이어진다.", 650, 505, 505, 105, C.coral);
  return slide;
}

export async function slide09(presentation, ctx) {
  const slide = makeSlide(presentation, ctx);
  header(ctx, slide, 9, "행동 처리", "플레이어 선택과 적 행동이 같은 전투 규칙 안에서 처리된다", "플레이어는 UI로 공격 또는 방어 행동을 선택하고, 적은 보유 행동 목록과 규칙에 따라 행동한다.", "논문 3.3 이제 전투 시스템");
  flow(ctx, slide, [
    { label: "행동 선택", color: C.blue },
    { label: "ActionInstance", color: C.mint },
    { label: "비용 계산", color: C.amber },
    { label: "피해/방어", color: C.coral },
  ], 84, 290, 190, 82, 58);
  bulletList(ctx, slide, [
    "플레이어 행동은 UI 입력을 기다린 뒤 전투 로직에 반영된다.",
    "공격과 방어가 충돌하면 피해, 방어 값, Flow 자원 변화가 계산된다.",
    "Unit 클래스는 체력, 보호막, Flow, 공격/방어 보너스 같은 상태를 관리한다.",
  ], 128, 455, 990, { gap: 52, size: 20, color: C.coral });
  return slide;
}

export async function slide10(presentation, ctx) {
  const slide = makeSlide(presentation, ctx);
  header(ctx, slide, 10, "전투 규칙", "Flow와 행동 비용은 단순 공격 반복을 줄이는 장치다", "CombatRuleSet은 턴 자원, Flow 계산, 행동 사용 비용 같은 전투 규칙을 분리해 관리한다.", "논문 3.3 이제 전투 시스템");
  stat(ctx, slide, "속도", "턴 순서 결정", 104, 255, C.blue);
  stat(ctx, slide, "Flow", "전투 자원", 322, 255, C.mint);
  stat(ctx, slide, "보호막", "피해 흡수", 540, 255, C.amber);
  stat(ctx, slide, "비용", "반복 사용 제어", 758, 255, C.coral);
  card(ctx, slide, "규칙 분리", "EscalatingActionUseCostRule, LogFlowRule, TurnResourceRule처럼 전투 계산을 규칙 단위로 나누어 적용한다.", 145, 430, 470, 140, C.mint);
  card(ctx, slide, "설계 의미", "전투 결과가 단순 피해량만이 아니라 행동 선택과 자원 관리의 영향을 받도록 구성했다.", 665, 430, 470, 140, C.blue);
  return slide;
}

export async function slide11(presentation, ctx) {
  const slide = makeSlide(presentation, ctx);
  header(ctx, slide, 11, "스테이지 진행", "StageManager는 현재 노드와 다음 경로를 관리한다", "각 노드는 전투, 보상, 상점 등으로 구분되며 노드 종류에 따라 실행 방식이 달라진다.", "논문 3.4 스테이지 진행 시스템");
  await image(ctx, slide, "03_stage_progression_system.png", 82, 230, 535, 350);
  bulletList(ctx, slide, [
    "StageNodeDefinition은 노드의 정적 데이터를 가진다.",
    "StageNodeRuntimeData는 실행 중 생성된 노드 상태를 가진다.",
    "IStageRouteProvider는 현재 노드와 다음 선택지를 제공한다.",
    "StageManager는 노드 완료 결과를 받아 다음 진행으로 연결한다.",
  ], 660, 245, 510, { gap: 58, size: 19, color: C.mint });
  return slide;
}

export async function slide12(presentation, ctx) {
  const slide = makeSlide(presentation, ctx);
  header(ctx, slide, 12, "DAG 경로", "분기형 스테이지는 플레이어 선택에 따라 진행 흐름이 달라진다", "선형 진행 외에 DAG 기반 분기 구조를 적용해 여러 다음 스테이지 중 하나를 선택할 수 있게 했다.", "논문 3.4, 정리.txt DAG 구조");
  await image(ctx, slide, "04_dag_stage_branch_structure.png", 82, 228, 540, 355);
  card(ctx, slide, "선택지 제공", "현재 노드를 완료하면 IStageRouteProvider가 선택 가능한 다음 노드 목록을 제공한다.", 680, 258, 440, 120, C.blue);
  card(ctx, slide, "진행 상태", "완료된 노드, 부모/자식 연결, 표시 정보가 런타임 데이터로 관리된다.", 680, 408, 440, 120, C.mint);
  text(ctx, slide, "같은 순서만 반복하지 않도록 스테이지 진행에 선택 구조를 넣었다.", 650, 565, 520, 34, { size: 21, bold: true, align: "center" });
  return slide;
}

export async function slide13(presentation, ctx) {
  const slide = makeSlide(presentation, ctx);
  header(ctx, slide, 13, "실행 분리", "노드의 의미와 실행 책임을 분리해 확장성을 확보했다", "전투, 보상, 상점 노드는 같은 StageManager에서 출발하지만 실제 실행은 별도 실행기로 나뉜다.", "정리.txt StageExecutionServiceRegistry");
  card(ctx, slide, "StageNodeDefinition", "노드 이름, 타입, 전투 데이터, 보상 풀, 상점 데이터처럼 정적인 정보를 가진다.", 88, 260, 330, 170, C.blue);
  card(ctx, slide, "StageNodeBehaviour", "노드가 실행될 때 어떤 동작을 할지 담당한다.", 474, 260, 330, 170, C.mint);
  card(ctx, slide, "Execution Registry", "전투, 보상, 상점 실행 책임을 IStageBattleExecutor, IStageRewardExecutor, IStageShopExecutor로 분리한다.", 860, 260, 330, 170, C.amber);
  text(ctx, slide, "새 노드가 필요할 때 StageManager 전체를 흔들기보다 Definition과 Behaviour를 추가하는 방향이다.", 104, 536, 1080, 52, { size: 23, bold: true, align: "center" });
  return slide;
}

export async function slide14(presentation, ctx) {
  const slide = makeSlide(presentation, ctx);
  header(ctx, slide, 14, "보상 시스템", "전투 이후 선택 가능한 성장 요소를 제공한다", "RewardData와 RewardPoolData를 사용해 보상 종류와 가중치를 데이터로 관리한다.", "논문 3.5 보상 및 저장 시스템");
  await image(ctx, slide, "05_reward_and_save_system.png", 80, 230, 520, 345);
  bulletList(ctx, slide, [
    "보상 후보는 가중치 기반으로 추첨된다.",
    "플레이어는 여러 보상 후보 중 하나를 선택한다.",
    "보상은 최대 체력 증가, 공격력 증가, 방어력 증가, 속도 증가, 보호막 부여, 액션 추가 등으로 구성된다.",
    "선택 결과는 이후 전투 흐름에 영향을 준다.",
  ], 650, 245, 520, { gap: 56, size: 18, color: C.amber });
  return slide;
}

export async function slide15(presentation, ctx) {
  const slide = makeSlide(presentation, ctx);
  header(ctx, slide, 15, "상점 시스템", "골드를 사용해 진행 중 강화 효과를 구매한다", "상점 노드에서는 상점 데이터와 현재 골드, 상품 상태를 기준으로 구매 가능 여부를 판단한다.", "논문 4.1 구현 결과");
  card(ctx, slide, "진입 조건", "스테이지 진행 중 상점 노드에 진입하면 상점 UI와 상품 목록이 표시된다.", 92, 260, 330, 150, C.plum);
  card(ctx, slide, "구매 판단", "현재 골드와 상품 상태를 기준으로 구매 가능 여부를 결정한다.", 474, 260, 330, 150, C.amber);
  card(ctx, slide, "상태 반영", "구매한 상품은 즉시 플레이어 상태나 인벤토리에 반영된다.", 856, 260, 330, 150, C.mint);
  flow(ctx, slide, [
    { label: "상점 노드", color: C.plum },
    { label: "상품 후보", color: C.blue },
    { label: "골드 확인", color: C.amber },
    { label: "효과 적용", color: C.mint },
  ], 136, 505, 190, 72, 52);
  return slide;
}

export async function slide16(presentation, ctx) {
  const slide = makeSlide(presentation, ctx);
  header(ctx, slide, 16, "저장과 초기화", "로그라이크의 실패와 재시작 구조를 저장 범위와 분리했다", "SaveManager는 Easy Save 3를 사용해 진행 상태를 저장하고, 패배 또는 재시작 시 초기화 범위를 정리한다.", "논문 3.5, 4.1");
  bulletList(ctx, slide, [
    "저장 대상: 스테이지 루트 진행 상태, 인벤토리, 골드, 상점 상태, 스토리 진행 정보",
    "게임 오버 또는 재시작 시 전투 필드, 스테이지 진행, 화폐, 상점, 인벤토리, UI 상태를 정리",
    "스토리 데이터처럼 영구적으로 유지되는 데이터는 별도 저장 영역으로 분리",
  ], 100, 250, 760, { gap: 72, size: 20, color: C.blue });
  card(ctx, slide, "설계 의미", "로그라이크의 초기화와 장기 보존 데이터를 구분해, 반복 플레이 구조와 저장 기능이 충돌하지 않도록 했다.", 895, 292, 280, 210, C.coral);
  return slide;
}

export async function slide17(presentation, ctx) {
  const slide = makeSlide(presentation, ctx);
  header(ctx, slide, 17, "구현 결과", "핵심 시스템이 하나의 반복 가능한 게임 루프로 연결됐다", "논문은 전투, 보상, 스테이지 선택, 상점, 저장 기능을 포함한 로그라이크 기본 구조 구현을 결과로 정리한다.", "논문 4.1 구현 결과");
  stat(ctx, slide, "전투", "턴 순서와 행동 처리", 94, 255, C.coral);
  stat(ctx, slide, "스테이지", "DAG 선택 경로", 312, 255, C.mint);
  stat(ctx, slide, "보상", "가중치 기반 후보", 530, 255, C.amber);
  stat(ctx, slide, "상점", "골드 기반 구매", 748, 255, C.plum);
  stat(ctx, slide, "저장", "진행 상태 보존", 966, 255, C.blue);
  text(ctx, slide, "구현의 초점은 완성된 콘텐츠 양보다 전투와 진행 시스템을 연결하는 구조였다.", 140, 455, 1000, 44, { size: 25, bold: true, align: "center" });
  text(ctx, slide, "각 기능은 매니저, 실행 서비스, ScriptableObject 데이터로 분리되어 이후 확장과 수정이 가능한 형태로 구성됐다.", 176, 520, 930, 48, { size: 19, color: C.muted, align: "center" });
  return slide;
}

export async function slide18(presentation, ctx) {
  const slide = makeSlide(presentation, ctx);
  header(ctx, slide, 18, "AI 활용 효과", "반복 작업과 구조 검토에서 생산성을 높였다", "생성형 AI는 코드 작성, 오류 분석, 구조 설계 보조, 그래픽 에셋 초안, 문서 작업에 활용됐다.", "논문 4.2 AI 사용의 효과");
  card(ctx, slide, "코드 작성", "전투, 보상, 스테이지 진행처럼 반복 로직이 많은 기능의 기본 구조 작성에 도움을 받았다.", 88, 255, 330, 160, C.blue);
  card(ctx, slide, "구조 설계", "매니저 구조, 실행 서비스, ScriptableObject 데이터 구조를 검토하는 데 활용했다.", 474, 255, 330, 160, C.mint);
  card(ctx, slide, "오류 분석", "컴파일 오류, 참조 오류, 실행 순서 문제의 원인 후보를 빠르게 좁히는 데 사용했다.", 860, 255, 330, 160, C.coral);
  card(ctx, slide, "에셋 초안", "ComfyUI와 Krita를 함께 사용해 그래픽 에셋 제작 과정을 보조했다.", 282, 465, 330, 130, C.amber);
  card(ctx, slide, "문서화", "테스트 시나리오 정리, 리팩터링 방향 정리, 발표 자료 구성에 활용했다.", 668, 465, 330, 130, C.plum);
  return slide;
}

export async function slide19(presentation, ctx) {
  const slide = makeSlide(presentation, ctx);
  header(ctx, slide, 19, "AI 활용 한계", "AI 결과는 그대로 적용하기보다 검증과 수정이 필요했다", "논문은 과도하게 큰 파일/함수 생성, 프로젝트 맥락 오해, 시각 요소 판단 부족을 한계로 정리한다.", "논문 4.3 한계점");
  card(ctx, slide, "책임 집중", "AI가 생성한 코드가 한 파일이나 한 함수에 많은 역할을 몰아넣는 경우가 있었다.", 88, 255, 330, 170, C.coral);
  card(ctx, slide, "맥락 오해", "실제 Unity 화면, 에디터 상태, 프로젝트 구조를 완전히 이해하지 못하는 경우가 있었다.", 474, 255, 330, 170, C.amber);
  card(ctx, slide, "시각 판단 부족", "그래픽 에셋과 UI 배치가 의도한 분위기나 실제 화면과 맞지 않는 경우가 있었다.", 860, 255, 330, 170, C.plum);
  text(ctx, slide, "대응 방향: 개발자가 실제 실행 결과를 확인하고, 구조를 분리하며, 필요한 부분만 선택적으로 반영한다.", 110, 535, 1060, 48, { size: 24, bold: true, align: "center" });
  return slide;
}

export async function slide20(presentation, ctx) {
  const slide = makeSlide(presentation, ctx);
  rect(ctx, slide, 0, 0, 1280, 720, C.dark);
  text(ctx, slide, "결론", 78, 70, 170, 38, { size: 24, bold: true, color: C.amber });
  text(ctx, slide, "Unity 기반 로그라이크의\n핵심 진행 구조를 구현했다", 76, 140, 720, 122, {
    size: 43,
    bold: true,
    color: C.white,
    face: ctx.fonts.title,
  });
  bulletList(ctx, slide, [
    "전투, 보상, 스테이지 선택, 상점, 저장이 하나의 반복 루프로 연결됐다.",
    "DAG 스테이지와 ScriptableObject 데이터 구조는 이후 확장을 위한 기반이 된다.",
    "AI는 개발 속도와 구조 검토를 도왔지만, 최종 판단과 검증은 개발자가 수행해야 한다.",
  ], 86, 340, 720, { gap: 68, size: 22, color: C.amber, textColor: "#E7ECEB" });
  card(ctx, slide, "향후 개선 방향", "보스와 적 종류 추가, 밸런스 조정, 스테이지 노드·보상·상점 상품·플레이어 액션·이벤트/스토리 요소 확장", 875, 160, 305, 190, C.amber);
  await image(ctx, slide, "boss_attack.png", 890, 395, 260, 210);
  footer(ctx, slide, 20, "논문 5장 결론 및 향후 개선 방향");
  return slide;
}
