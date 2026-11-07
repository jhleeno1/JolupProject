const C = {
  ink: "#17202A",
  paper: "#F7F3EA",
  mint: "#2CB6A3",
  amber: "#F2B84B",
  coral: "#E66A5C",
  blue: "#4D77B8",
  plum: "#704C8C",
  gray: "#667085",
  white: "#FFFFFF",
};

const asset = (ctx, name) => `${ctx.assetDir}/${name}`;

function text(ctx, slide, value, x, y, width, height, opts = {}) {
  return ctx.addText(slide, {
    text: value,
    x,
    y,
    width,
    height,
    fontSize: opts.size ?? 26,
    bold: opts.bold ?? false,
    color: opts.color ?? C.ink,
    typeface: opts.face ?? ctx.fonts.body,
    fill: opts.fill ?? "#00000000",
    align: opts.align ?? "left",
    valign: opts.valign ?? "top",
    insets: opts.insets ?? { left: 0, right: 0, top: 0, bottom: 0 },
  });
}

function rect(ctx, slide, x, y, width, height, fill, line = "#00000000") {
  return ctx.addShape(slide, { x, y, width, height, fill, line: ctx.line(line, line === "#00000000" ? 0 : 2) });
}

function pill(ctx, slide, value, x, y, width, fill, color = C.white) {
  rect(ctx, slide, x, y, width, 34, fill);
  text(ctx, slide, value, x + 16, y + 6, width - 32, 24, { size: 15, bold: true, color });
}

function footer(ctx, slide, n) {
  text(ctx, slide, `Unity Roguelike Thesis · ${String(n).padStart(2, "0")}`, 860, 675, 350, 24, {
    size: 13,
    color: "#7B8490",
    align: "right",
  });
}

function header(ctx, slide, kicker, title, subtitle) {
  pill(ctx, slide, kicker, 70, 44, 180, C.mint);
  text(ctx, slide, title, 70, 92, 760, 92, { size: 34, bold: true, face: ctx.fonts.title, color: C.ink });
  if (subtitle) text(ctx, slide, subtitle, 72, 190, 780, 42, { size: 18, color: C.gray });
}

function bulletList(ctx, slide, items, x, y, width, opts = {}) {
  items.forEach((item, i) => {
    const yy = y + i * (opts.gap ?? 58);
    rect(ctx, slide, x, yy + 7, 9, 9, opts.color ?? C.mint);
    text(ctx, slide, item, x + 24, yy, width - 24, opts.height ?? 44, {
      size: opts.size ?? 21,
      color: opts.textColor ?? C.ink,
    });
  });
}

function card(ctx, slide, title, body, x, y, width, height, accent) {
  rect(ctx, slide, x, y, width, height, C.white, "#E7E0D3");
  rect(ctx, slide, x, y, 8, height, accent);
  text(ctx, slide, title, x + 24, y + 22, width - 48, 32, { size: 21, bold: true, color: C.ink });
  text(ctx, slide, body, x + 24, y + 62, width - 48, height - 82, { size: 17, color: C.gray });
}

function base(slide) {
  slide.background.fill = C.paper;
}

export async function titleSlide(presentation, ctx) {
  const slide = presentation.slides.add();
  base(slide);
  await ctx.addImage(slide, { path: asset(ctx, "map_front.png"), x: 690, y: 0, width: 590, height: 720, fit: "cover" });
  rect(ctx, slide, 0, 0, 760, 720, C.ink);
  rect(ctx, slide, 700, 0, 120, 720, "#17202ADD");
  pill(ctx, slide, "졸업논문 발표", 72, 70, 150, C.amber, C.ink);
  text(ctx, slide, "Unity를 활용한\n로그라이크 게임 개발", 70, 152, 590, 150, {
    size: 48,
    bold: true,
    color: C.white,
    face: ctx.fonts.title,
  });
  text(ctx, slide, "턴제 전투 · DAG 스테이지 · 보상/저장 시스템 · 생성형 AI 활용 평가", 74, 330, 570, 64, {
    size: 22,
    color: "#DDE7E5",
  });
  text(ctx, slide, "미디어SW 21017104 안성범", 74, 585, 480, 36, { size: 21, color: C.amber, bold: true });
  footer(ctx, slide, 1);
  return slide;
}

export async function thesisSlide(presentation, ctx) {
  const slide = presentation.slides.add();
  base(slide);
  header(ctx, slide, "핵심 주장", "구현 성과와 AI 활용을 함께 검증한 프로젝트", "논문의 힘은 실제 시스템 구현과 AI 활용의 한계를 동시에 다룬다는 점에 있다.");
  card(ctx, slide, "구현 목표", "Unity와 C#으로 턴제 로그라이크의 핵심 진행 루프를 구현한다.", 76, 258, 330, 170, C.mint);
  card(ctx, slide, "분석 목표", "생성형 AI가 개인 개발에서 생산성과 구조 설계에 주는 효과를 확인한다.", 474, 258, 330, 170, C.amber);
  card(ctx, slide, "평가 결론", "AI는 보조 도구로 유용하지만 책임 분리와 화면 검증은 개발자가 주도해야 한다.", 872, 258, 330, 170, C.coral);
  text(ctx, slide, "발표 흐름", 76, 514, 170, 32, { size: 22, bold: true });
  bulletList(ctx, slide, ["문제의식", "게임 루프", "시스템 구조", "AI 활용 효과", "한계와 개선"], 76, 560, 1080, { gap: 30, size: 20, color: C.blue });
  footer(ctx, slide, 2);
  return slide;
}

export async function scopeSlide(presentation, ctx) {
  const slide = presentation.slides.add();
  base(slide);
  header(ctx, slide, "연구 범위", "그래픽 완성도보다 게임 진행 구조에 집중", "전투, 스테이지, 보상, 저장을 연결해 반복 플레이가 가능한 기본 구조를 만든다.");
  bulletList(ctx, slide, [
    "턴제 전투: 속도 기반 턴 순서, 공격/방어 행동, 체력/보호막/Flow 자원 처리",
    "스테이지 진행: 선형 진행과 DAG 기반 분기 라우트 구조",
    "보상/상점: 가중치 기반 보상 후보 생성, 골드 기반 구매 흐름",
    "저장/초기화: Easy Save 3 기반 진행 상태 저장과 사망 후 초기화",
  ], 84, 255, 670, { gap: 78, size: 22, color: C.mint });
  await ctx.addImage(slide, { path: asset(ctx, "boss_attack.png"), x: 840, y: 205, width: 315, height: 315, fit: "contain" });
  rect(ctx, slide, 815, 520, 370, 58, C.ink);
  text(ctx, slide, "핵심은 '보이는 장면'보다\n반복 플레이를 지탱하는 구조", 838, 531, 330, 44, { size: 18, bold: true, color: C.white, align: "center" });
  footer(ctx, slide, 3);
  return slide;
}

export async function loopSlide(presentation, ctx) {
  const slide = presentation.slides.add();
  base(slide);
  header(ctx, slide, "게임 루프", "전투와 선택이 다음 진행을 만든다", "논문은 메인 화면에서 전투, 보상, 스테이지 선택, 다음 노드 실행으로 이어지는 반복 구조를 설명한다.");
  const nodes = [
    ["메인/시작", C.blue],
    ["전투", C.coral],
    ["보상 선택", C.amber],
    ["스테이지 선택", C.mint],
    ["다음 노드", C.plum],
  ];
  nodes.forEach(([label, color], i) => {
    const x = 82 + i * 232;
    rect(ctx, slide, x, 314, 158, 92, color);
    text(ctx, slide, label, x + 14, 342, 130, 34, { size: 22, bold: true, color: C.white, align: "center" });
    if (i < nodes.length - 1) text(ctx, slide, "→", x + 176, 334, 45, 45, { size: 38, bold: true, color: C.ink });
  });
  text(ctx, slide, "패배 시 현재 진행 상태를 정리하고 다시 도전하는 구조가 로그라이크의 긴장감을 만든다.", 155, 494, 970, 40, {
    size: 23,
    bold: true,
    color: C.ink,
    align: "center",
  });
  footer(ctx, slide, 4);
  return slide;
}

export async function combatSlide(presentation, ctx) {
  const slide = presentation.slides.add();
  base(slide);
  header(ctx, slide, "전투 시스템", "BattleManager가 턴 흐름과 판정을 조율", "속도 기반 턴 순서와 행동 선택, 피해 계산, 사망 판정이 전투의 핵심이다.");
  card(ctx, slide, "턴 순서", "아군과 적 유닛을 배치하고 속도 값을 기준으로 행동 순서를 결정한다.", 78, 248, 338, 160, C.blue);
  card(ctx, slide, "행동 처리", "플레이어는 UI로 공격/방어를 선택하고 적은 보유 행동 목록과 전투 규칙에 따라 움직인다.", 470, 248, 338, 160, C.coral);
  card(ctx, slide, "자원 규칙", "피로도, Flow, 보호막, 공격/방어 보너스가 피해량과 선택 비용에 영향을 준다.", 862, 248, 338, 160, C.mint);
  await ctx.addImage(slide, { path: asset(ctx, "vfx_burst.png"), x: 458, y: 430, width: 365, height: 130, fit: "cover" });
  text(ctx, slide, "전투 설계의 평가 포인트: 단순 공격 반복이 아니라 자원 관리와 행동 선택이 결과에 영향을 주는가", 120, 594, 1040, 38, {
    size: 22,
    bold: true,
    align: "center",
  });
  footer(ctx, slide, 5);
  return slide;
}

export async function stageSlide(presentation, ctx) {
  const slide = presentation.slides.add();
  base(slide);
  header(ctx, slide, "스테이지 진행", "StageManager와 DAG 라우트가 선택지를 만든다", "노드 종류에 따라 전투, 보상, 상점 실행기가 분리되어 동작한다.");
  const pts = [[130, 330, "Start", C.blue], [330, 245, "Battle", C.coral], [330, 415, "Reward", C.amber], [570, 245, "Shop", C.plum], [570, 415, "Battle", C.coral], [820, 330, "Boss", C.ink]];
  pts.forEach(([x, y, label, color]) => {
    rect(ctx, slide, x, y, 128, 70, color);
    text(ctx, slide, label, x + 10, y + 22, 108, 28, { size: 20, bold: true, color: C.white, align: "center" });
  });
  [["→", 270, 300], ["→", 270, 385], ["→", 510, 300], ["→", 510, 385], ["→", 750, 300], ["→", 750, 385]].forEach(([v, x, y]) => text(ctx, slide, v, x, y, 45, 45, { size: 34, bold: true }));
  card(ctx, slide, "구조적 장점", "노드 실행 책임을 분리하면 새로운 노드나 콘텐츠를 추가할 때 전체 흐름을 덜 흔들 수 있다.", 945, 260, 245, 190, C.mint);
  footer(ctx, slide, 6);
  return slide;
}

export async function rewardSlide(presentation, ctx) {
  const slide = presentation.slides.add();
  base(slide);
  header(ctx, slide, "보상·상점·저장", "반복 플레이를 유지하는 지원 시스템", "보상 후보 생성, 상점 구매, 저장/불러오기는 전투 루프를 지속 가능한 게임 구조로 만든다.");
  card(ctx, slide, "RewardData / Pool", "ScriptableObject 기반 데이터로 보상 종류와 가중치를 관리한다.", 78, 252, 332, 180, C.amber);
  card(ctx, slide, "Shop Executor", "상점 노드에서 상품 후보와 구매 가능 여부를 판단하고 골드 소비를 반영한다.", 474, 252, 332, 180, C.plum);
  card(ctx, slide, "SaveManager", "Easy Save 3로 라우트, 인벤토리, 골드, 상점, 스토리 진행 정보를 저장한다.", 870, 252, 332, 180, C.blue);
  text(ctx, slide, "심사 대응 포인트", 78, 528, 200, 30, { size: 22, bold: true });
  bulletList(ctx, slide, ["저장 성공 케이스", "보상 후보 추첨 예시", "사망 후 초기화 범위"], 304, 526, 850, { gap: 38, size: 21, color: C.coral });
  footer(ctx, slide, 7);
  return slide;
}

export async function aiSlide(presentation, ctx) {
  const slide = presentation.slides.add();
  base(slide);
  header(ctx, slide, "AI 활용 평가", "생산성 보조에는 강하지만 최종 판단은 개발자 몫", "논문은 생성형 AI를 코드 작성, 구조 검토, 에셋 초안, 오류 분석, 리팩터링에 활용했다고 정리한다.");
  card(ctx, slide, "효과", "반복 코드 작성 속도 향상\n시스템 구조 초안 검토\n오류 원인 탐색 보조\n그래픽 에셋 초안 제작", 80, 248, 485, 240, C.mint);
  card(ctx, slide, "한계", "갓 파일·갓 펑션 유도\n프로젝트 맥락 오해\nUnity 화면·배치 판단 부족\n결과물 검증 필요", 715, 248, 485, 240, C.coral);
  text(ctx, slide, "핵심 결론: AI는 개발을 대체한 것이 아니라 판단과 검증이 붙었을 때 생산성을 높인 보조 도구였다.", 118, 584, 1044, 42, {
    size: 23,
    bold: true,
    align: "center",
  });
  footer(ctx, slide, 8);
  return slide;
}

export async function evaluationSlide(presentation, ctx) {
  const slide = presentation.slides.add();
  base(slide);
  header(ctx, slide, "논문 평가", "방어 가능한 구현 논문, 근거 보강 시 설득력 상승", "구현 범위는 충분하나 정량 검증과 시각 자료가 보강되면 완성도가 크게 올라간다.");
  const rows = [
    ["주제 적합성", "4.5 / 5", C.mint],
    ["구현 충실도", "4.0 / 5", C.blue],
    ["논리 구성", "3.8 / 5", C.amber],
    ["분석 깊이", "3.5 / 5", C.coral],
    ["발표 가능성", "4.2 / 5", C.plum],
  ];
  rows.forEach(([label, score, color], i) => {
    const y = 238 + i * 64;
    text(ctx, slide, label, 116, y, 220, 34, { size: 22, bold: true });
    rect(ctx, slide, 360, y + 6, 560, 18, "#E6DED1");
    rect(ctx, slide, 360, y + 6, 560 * (parseFloat(score) / 5), 18, color);
    text(ctx, slide, score, 960, y - 2, 130, 34, { size: 22, bold: true, color });
  });
  text(ctx, slide, "보완 우선순위: 흐름도/표 추가 → 테스트·플레이 근거 추가 → AI 활용 구체 사례 제시", 96, 596, 1088, 40, {
    size: 22,
    bold: true,
    align: "center",
  });
  footer(ctx, slide, 9);
  return slide;
}

export async function closeSlide(presentation, ctx) {
  const slide = presentation.slides.add();
  base(slide);
  rect(ctx, slide, 0, 0, 1280, 720, C.ink);
  text(ctx, slide, "결론", 80, 70, 160, 42, { size: 24, bold: true, color: C.amber });
  text(ctx, slide, "Unity 기반 로그라이크의\n핵심 구조는 구현되었다", 78, 142, 780, 120, {
    size: 44,
    bold: true,
    color: C.white,
    face: ctx.fonts.title,
  });
  bulletList(ctx, slide, [
    "전투, 스테이지, 보상, 저장 시스템이 하나의 반복 루프로 연결된다.",
    "DAG 스테이지와 ScriptableObject 데이터 구조는 향후 확장 가능성을 만든다.",
    "AI는 속도와 아이디어에는 도움을 주지만 구조 분리와 실제 검증은 사람의 책임이다.",
  ], 86, 340, 720, { gap: 70, size: 23, color: C.amber, textColor: "#E7ECEB" });
  await ctx.addImage(slide, { path: asset(ctx, "boss_attack.png"), x: 845, y: 105, width: 330, height: 330, fit: "contain" });
  rect(ctx, slide, 828, 504, 370, 72, C.amber);
  text(ctx, slide, "다음 단계: 보스/적 다양화,\n밸런스 테스트, 콘텐츠 확장", 858, 516, 310, 48, { size: 20, bold: true, color: C.ink, align: "center" });
  footer(ctx, slide, 10);
  return slide;
}
