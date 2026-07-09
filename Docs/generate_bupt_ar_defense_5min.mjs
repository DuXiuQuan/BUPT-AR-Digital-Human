import fs from "node:fs/promises";
import path from "node:path";
import { fileURLToPath } from "node:url";
import { Presentation, PresentationFile } from "file:///C:/Users/Ju%20Zexi/.cache/codex-runtimes/codex-primary-runtime/dependencies/node/node_modules/@oai/artifact-tool/dist/artifact_tool.mjs";

const __filename = fileURLToPath(import.meta.url);
const __dirname = path.dirname(__filename);
const outputPptx = path.join(__dirname, "BUPT_AR_Digital_Human_Defense_5min.pptx");
const qaDir = path.join(__dirname, "pptx_qa_preview");

const W = 1280;
const H = 720;
const C = {
  white: "#FFFFFF",
  ink: "#111827",
  muted: "#5B6475",
  blue: "#1E5BFF",
  deepBlue: "#123C9C",
  purple: "#7C3AED",
  cyan: "#06B6D4",
  lightBlue: "#EEF4FF",
  lavender: "#F3EFFF",
  line: "#D9E2F2",
  pale: "#F8FAFC",
  green: "#16A34A",
  orange: "#F97316",
};

async function writeBlob(file, blob) {
  await fs.mkdir(path.dirname(file), { recursive: true });
  await fs.writeFile(file, Buffer.from(await blob.arrayBuffer()));
}

function addText(slide, text, x, y, w, h, opts = {}) {
  const box = slide.shapes.add({
    geometry: "textbox",
    position: { left: x, top: y, width: w, height: h },
    fill: "none",
    line: { style: "solid", fill: "none", width: 0 },
  });
  box.text = text;
  box.text.style = {
    fontSize: opts.size ?? 22,
    bold: opts.bold ?? false,
    color: opts.color ?? C.ink,
    alignment: opts.align ?? "left",
    lineSpacing: opts.lineSpacing ?? 1.15,
  };
  return box;
}

function addTitle(slide, title, kicker = "综合实践课 II · 期末项目答辩") {
  addText(slide, kicker, 64, 34, 520, 26, { size: 17, bold: true, color: C.blue });
  addText(slide, title, 64, 72, 900, 62, { size: 40, bold: true, color: C.ink, lineSpacing: 1.05 });
  slide.shapes.add({ geometry: "rect", position: { left: 64, top: 142, width: 92, height: 5 }, fill: C.blue, line: { style: "solid", fill: C.blue, width: 0 } });
  slide.shapes.add({ geometry: "rect", position: { left: 162, top: 142, width: 42, height: 5 }, fill: C.purple, line: { style: "solid", fill: C.purple, width: 0 } });
}

function addFooter(slide, page) {
  addText(slide, "BUPT AR Digital Human", 64, 678, 360, 22, { size: 14, color: "#94A3B8" });
  addText(slide, String(page).padStart(2, "0"), 1160, 676, 56, 24, { size: 16, bold: true, color: "#94A3B8", align: "right" });
}

function addAccent(slide) {
  slide.shapes.add({ geometry: "rect", position: { left: 0, top: 0, width: 10, height: H }, fill: C.blue, line: { style: "solid", fill: C.blue, width: 0 } });
  slide.shapes.add({ geometry: "roundRect", position: { left: 1110, top: 34, width: 98, height: 10 }, fill: C.lightBlue, line: { style: "solid", fill: C.lightBlue, width: 0 }, borderRadius: "rounded-lg" });
  slide.shapes.add({ geometry: "roundRect", position: { left: 1162, top: 54, width: 46, height: 10 }, fill: C.lavender, line: { style: "solid", fill: C.lavender, width: 0 }, borderRadius: "rounded-lg" });
  slide.shapes.add({ geometry: "ellipse", position: { left: 1194, top: 88, width: 30, height: 30 }, fill: "#ECFEFF", line: { style: "solid", fill: C.line, width: 1 } });
}

function bulletList(slide, items, x, y, w, gap = 52) {
  items.forEach((item, i) => {
    const top = y + i * gap;
    slide.shapes.add({ geometry: "ellipse", position: { left: x, top: top + 10, width: 12, height: 12 }, fill: item.color || C.blue, line: { style: "solid", fill: item.color || C.blue, width: 0 } });
    addText(slide, item.text, x + 28, top, w - 28, 42, { size: item.size || 22, color: item.textColor || C.ink, bold: item.bold || false });
  });
}

function card(slide, x, y, w, h, title, body, color = C.blue) {
  slide.shapes.add({ geometry: "roundRect", position: { left: x, top: y, width: w, height: h }, fill: C.white, line: { style: "solid", fill: C.line, width: 1.4 }, borderRadius: "rounded-xl", shadow: "shadow-sm" });
  slide.shapes.add({ geometry: "rect", position: { left: x, top: y, width: 6, height: h }, fill: color, line: { style: "solid", fill: color, width: 0 } });
  addText(slide, title, x + 24, y + 20, w - 40, 30, { size: 22, bold: true, color });
  addText(slide, body, x + 24, y + 62, w - 44, h - 76, { size: 18, color: C.muted, lineSpacing: 1.2 });
}

function placeholder(slide, x, y, w, h, label, hint) {
  slide.shapes.add({ geometry: "roundRect", position: { left: x, top: y, width: w, height: h }, fill: C.pale, line: { style: "dash", fill: "#A8B4C8", width: 1.5 }, borderRadius: "rounded-xl" });
  addText(slide, label, x + 28, y + h / 2 - 38, w - 56, 36, { size: 24, bold: true, color: C.deepBlue, align: "center" });
  addText(slide, hint, x + 36, y + h / 2 + 4, w - 72, 44, { size: 16, color: C.muted, align: "center" });
}

function flowNode(slide, x, y, w, h, title, subtitle, color = C.blue) {
  slide.shapes.add({ geometry: "roundRect", position: { left: x, top: y, width: w, height: h }, fill: "#FFFFFF", line: { style: "solid", fill: color, width: 1.8 }, borderRadius: "rounded-xl", shadow: "shadow-sm" });
  addText(slide, title, x + 16, y + 16, w - 32, 28, { size: 21, bold: true, color });
  addText(slide, subtitle, x + 16, y + 50, w - 32, h - 58, { size: 15, color: C.muted, align: "center" });
}

function arrow(slide, x, y, w = 44) {
  addText(slide, "→", x, y, w, 40, { size: 32, bold: true, color: C.purple, align: "center" });
}

function notes(slide, text) {
  slide.speakerNotes.textFrame.setText(text);
  slide.speakerNotes.setVisible(true);
}

const ppt = Presentation.create({ slideSize: { width: W, height: H } });

// 1 Cover
{
  const slide = ppt.slides.add();
  slide.background.fill = C.white;
  addAccent(slide);
  addText(slide, "北京邮电大学《综合实践课 II》", 72, 58, 520, 28, { size: 18, bold: true, color: C.blue });
  addText(slide, "基于 Unity + AR Foundation 的\n北邮校徽识别数字人交互系统", 72, 170, 760, 150, { size: 52, bold: true, color: C.ink, lineSpacing: 1.02 });
  addText(slide, "扫描校徽，生成可交互校园数字人", 76, 338, 620, 42, { size: 25, color: C.muted });
  slide.shapes.add({ geometry: "roundRect", position: { left: 76, top: 412, width: 210, height: 42 }, fill: C.lightBlue, line: { style: "solid", fill: C.line, width: 1 }, borderRadius: "rounded-xl" });
  addText(slide, "AR 识别", 96, 420, 170, 28, { size: 18, bold: true, color: C.deepBlue, align: "center" });
  slide.shapes.add({ geometry: "roundRect", position: { left: 306, top: 412, width: 210, height: 42 }, fill: C.lavender, line: { style: "solid", fill: C.line, width: 1 }, borderRadius: "rounded-xl" });
  addText(slide, "文本问答", 326, 420, 170, 28, { size: 18, bold: true, color: C.purple, align: "center" });
  slide.shapes.add({ geometry: "roundRect", position: { left: 536, top: 412, width: 210, height: 42 }, fill: "#ECFEFF", line: { style: "solid", fill: C.line, width: 1 }, borderRadius: "rounded-xl" });
  addText(slide, "语音播报", 556, 420, 170, 28, { size: 18, bold: true, color: "#0891B2", align: "center" });
  placeholder(slide, 850, 116, 330, 470, "项目效果截图", "替换为手机扫描北邮校徽后出现数字人的截图");
  addText(slide, "汇报人：Ju Zexi · 2026", 76, 630, 420, 26, { size: 16, color: "#64748B" });
  notes(slide, "开场先用一句话说明项目：这是一个把北邮校徽变成交互入口的 AR 数字人系统。手机扫描校徽后生成数字人，用户可以输入问题，数字人通过语音和动作进行回应。强调本次答辩重点展示已经跑通的识别、问答、语音播报和动作联动。控制在 30 秒内。");
}

// 2 Project overview
{
  const slide = ppt.slides.add();
  slide.background.fill = C.white; addAccent(slide); addTitle(slide, "项目把校徽变成可交互入口"); addFooter(slide, 2);
  bulletList(slide, [
    { text: "扫描北邮校徽生成校园数字人", color: C.blue },
    { text: "支持文本问答与语音播报", color: C.purple },
    { text: "数字人具备挥手与说话动作", color: C.cyan },
    { text: "面向校园导览与交互展示", color: C.green },
  ], 78, 210, 560, 62);
  placeholder(slide, 720, 178, 430, 350, "真机 AR 效果", "建议替换为：手机摄像头识别 BUPTLogo 并生成 AvatarPrefab 的截图");
  addText(slide, "核心闭环", 720, 560, 140, 28, { size: 22, bold: true, color: C.deepBlue });
  addText(slide, "识别校徽 → 生成数字人 → 输入问题 → 语音回答", 860, 560, 360, 28, { size: 20, color: C.muted });
  notes(slide, "这一页讲项目整体效果，不展开技术细节。重点让听众知道系统已经形成完整闭环：校徽识别、数字人出现、用户提问、后端生成回复、Unity 播放语音并驱动动作。可以指着右侧截图位说明现场演示时看到的画面。约 35 秒。 ");
}

// 3 Background goals
{
  const slide = ppt.slides.add();
  slide.background.fill = C.white; addAccent(slide); addTitle(slide, "目标是让校园信息展示更自然"); addFooter(slide, 3);
  card(slide, 74, 194, 250, 230, "识别", "以北邮校徽作为 AR 触发入口，降低使用门槛。", C.blue);
  card(slide, 354, 194, 250, 230, "生成", "在校徽位置生成数字人，使展示从静态变为可感知。", C.purple);
  card(slide, 634, 194, 250, 230, "问答", "通过后端接入大模型，实现自然语言文本回复。", C.cyan);
  card(slide, 914, 194, 250, 230, "播报", "通过语音合成和 Talking 动作提升亲和力。", C.green);
  addText(slide, "设计目标", 84, 502, 150, 30, { size: 24, bold: true, color: C.deepBlue });
  addText(slide, "实现一个“可看、可问、可说”的 AR 校园数字人原型。", 84, 542, 850, 34, { size: 26, bold: true, color: C.ink });
  notes(slide, "这一页从需求角度解释为什么做这个项目。传统校园信息展示往往是网页、海报或文字说明，而 AR 数字人能让入口更直观、交互更自然。四个关键词是识别、生成、问答、播报，最后收束到可看、可问、可说。约 35 秒。 ");
}

// 4 Architecture
{
  const slide = ppt.slides.add();
  slide.background.fill = C.white; addAccent(slide); addTitle(slide, "系统分为 Unity 前端和 TypeScript 后端"); addFooter(slide, 4);
  flowNode(slide, 70, 250, 230, 124, "Unity 手机端", "AR 展示\nUI 输入\n动作与音频播放", C.blue);
  arrow(slide, 312, 288);
  flowNode(slide, 366, 250, 240, 124, "TypeScript Backend", "请求校验\nAPI 调度\n密钥保护", C.purple);
  arrow(slide, 622, 288);
  flowNode(slide, 680, 190, 220, 102, "DeepSeek", "生成文本回复", C.deepBlue);
  flowNode(slide, 680, 338, 220, 102, "火山引擎 TTS", "把回复转为音频", C.orange);
  arrow(slide, 914, 288);
  flowNode(slide, 970, 250, 230, 124, "Unity 播放", "显示回复\n播放 audioUrl\n同步 Talking", C.cyan);
  addText(slide, "安全设计", 84, 510, 150, 30, { size: 23, bold: true, color: C.deepBlue });
  addText(slide, "DeepSeek 与火山引擎密钥只保存在后端 .env，Unity 客户端不直接接触第三方 API Key。", 236, 510, 860, 58, { size: 21, color: C.muted });
  notes(slide, "这一页解释架构。手机端负责看得见的部分：AR、UI、数字人动作和音频播放；后端负责看不见但关键的部分：调用 DeepSeek 和火山语音服务。强调 API Key 放在后端，不放 Unity，这是安全和工程化的关键点。约 40 秒。 ");
}

// 5 AR recognition
{
  const slide = ppt.slides.add();
  slide.background.fill = C.white; addAccent(slide); addTitle(slide, "AR Foundation 负责识别校徽并放置数字人"); addFooter(slide, 5);
  bulletList(slide, [
    { text: "Reference Image Library 中配置 BUPTLogo", color: C.blue },
    { text: "ARTrackedImageManager 监听图片识别状态", color: C.purple },
    { text: "识别成功后实例化 AvatarPrefab", color: C.cyan },
    { text: "通过 offset、rotation、scale 调整姿态与大小", color: C.green },
  ], 80, 196, 545, 58);
  placeholder(slide, 700, 172, 430, 180, "Unity 配置截图", "替换为 Hierarchy / Inspector：ARTrackedImageManager、Reference Image Library");
  placeholder(slide, 700, 380, 430, 180, "AR 真机截图", "替换为手机识别 BUPTLogo 后数字人站在校徽上的画面");
  addText(slide, "关键脚本：ARLogoAvatarSpawner", 82, 520, 500, 32, { size: 22, bold: true, color: C.deepBlue });
  addText(slide, "只在首次识别时生成数字人，Tracking 时显示，跟踪丢失时隐藏。", 82, 558, 530, 52, { size: 20, color: C.muted });
  notes(slide, "这一页讲 AR 部分。重点不是代码，而是流程：先在 Reference Image Library 里放入 BUPTLogo，然后 ARTrackedImageManager 识别图片，识别到目标后生成 AvatarPrefab。项目中还加入了位置、旋转和缩放参数，解决模型不在合适位置的问题。约 40 秒。 ");
}

// 6 Avatar animation
{
  const slide = ppt.slides.add();
  slide.background.fill = C.white; addAccent(slide); addTitle(slide, "数字人动作通过统一控制器管理"); addFooter(slide, 6);
  placeholder(slide, 72, 180, 430, 300, "Animator 状态机截图", "替换为 AvatarAnimatorController：Idle / Wave / Talking");
  card(slide, 560, 184, 190, 160, "Idle", "默认待机状态，交互结束后回到这里。", C.deepBlue);
  card(slide, 780, 184, 190, 160, "Wave", "扫描生成时播放一次，用于欢迎。", C.purple);
  card(slide, 1000, 184, 190, 160, "Talking", "播放语音时循环，结束后停止。", C.cyan);
  addText(slide, "对外接口", 560, 410, 160, 30, { size: 24, bold: true, color: C.deepBlue });
  addText(slide, "PlayWave()    StartTalking()    StopTalking()    ResetToIdle()", 560, 456, 610, 36, { size: 24, bold: true, color: C.ink });
  addText(slide, "聊天系统只调用 AvatarController，不直接操作 Animator，降低耦合。", 560, 512, 600, 48, { size: 20, color: C.muted });
  notes(slide, "这一页讲数字人动作。模型来自 Mixamo，整理成 AvatarPrefab。Animator 只保留三个核心状态：Idle、Wave 和 Talking。外部逻辑不直接改 Animator 参数，而是统一调用 AvatarController，这样后续无论文本还是语音交互都能复用同一套动作接口。约 40 秒。 ");
}

// 7 Chat TTS flow
{
  const slide = ppt.slides.add();
  slide.background.fill = C.white; addAccent(slide); addTitle(slide, "文本问答和语音播报形成闭环"); addFooter(slide, 7);
  flowNode(slide, 82, 232, 180, 100, "输入问题", "Unity 文本框", C.blue);
  arrow(slide, 270, 262, 38);
  flowNode(slide, 322, 232, 190, 100, "DeepSeek 回复", "后端生成 reply/action", C.deepBlue);
  arrow(slide, 520, 262, 38);
  flowNode(slide, 572, 232, 180, 100, "火山 TTS", "把 reply 合成音频", C.orange);
  arrow(slide, 760, 262, 38);
  flowNode(slide, 812, 232, 190, 100, "返回 audioUrl", "后端保存音频文件", C.purple);
  arrow(slide, 1010, 262, 38);
  flowNode(slide, 1062, 232, 150, 100, "数字人说话", "播放时 Talking", C.cyan);
  addText(slide, "后端接口", 86, 430, 140, 30, { size: 24, bold: true, color: C.deepBlue });
  addText(slide, "POST /chat-tts 返回 { reply, action, audioUrl }", 240, 430, 650, 34, { size: 24, bold: true, color: C.ink });
  addText(slide, "Unity 下载 audioUrl 播放音频，播放开始调用 StartTalking，播放结束调用 StopTalking。", 86, 486, 900, 46, { size: 21, color: C.muted });
  placeholder(slide, 916, 430, 250, 138, "问答 UI 截图", "替换为输入问题和数字人回复的界面");
  notes(slide, "这一页讲交互闭环。用户输入文本后，Unity 请求后端的 /chat-tts。后端先调用 DeepSeek 得到回答，再调用火山语音合成生成音频文件，并把 audioUrl 返回给 Unity。Unity 播放这段音频，同时让数字人进入 Talking 动作。约 40 秒。 ");
}

// 8 Challenges
{
  const slide = ppt.slides.add();
  slide.background.fill = C.white; addAccent(slide); addTitle(slide, "关键问题通过工程化拆分解决"); addFooter(slide, 8);
  const rows = [
    ["AR 模型位置不稳定", "加入 positionOffset、rotationOffset、scaleMultiplier 参数"],
    ["API Key 不能放 Unity", "统一放在后端 .env，由 TypeScript 后端转发"],
    ["手机不能访问 localhost", "使用局域网 IP 调试，演示阶段接入 Cloudflare Tunnel"],
    ["语音与动作不同步", "播放音频时 StartTalking，播放结束 StopTalking"],
  ];
  addText(slide, "问题", 104, 178, 220, 32, { size: 24, bold: true, color: C.white, align: "center" });
  slide.shapes.add({ geometry: "roundRect", position: { left: 72, top: 168, width: 420, height: 48 }, fill: C.deepBlue, line: { style: "solid", fill: C.deepBlue, width: 0 }, borderRadius: "rounded-lg" });
  slide.shapes.add({ geometry: "roundRect", position: { left: 520, top: 168, width: 620, height: 48 }, fill: C.purple, line: { style: "solid", fill: C.purple, width: 0 }, borderRadius: "rounded-lg" });
  addText(slide, "解决方案", 544, 178, 220, 32, { size: 24, bold: true, color: C.white, align: "center" });
  rows.forEach((r, i) => {
    const y = 238 + i * 88;
    slide.shapes.add({ geometry: "roundRect", position: { left: 72, top: y, width: 420, height: 62 }, fill: C.pale, line: { style: "solid", fill: C.line, width: 1 }, borderRadius: "rounded-lg" });
    slide.shapes.add({ geometry: "roundRect", position: { left: 520, top: y, width: 620, height: 62 }, fill: "#FFFFFF", line: { style: "solid", fill: C.line, width: 1 }, borderRadius: "rounded-lg" });
    addText(slide, r[0], 96, y + 17, 360, 28, { size: 20, bold: true, color: C.ink });
    addText(slide, r[1], 544, y + 15, 560, 32, { size: 19, color: C.muted });
  });
  notes(slide, "这一页展示项目不是简单拼接，而是解决了实际工程问题。AR 部分要调模型位置和缩放；API Key 不能放客户端，所以引入后端；手机不能访问 localhost，所以使用局域网或公网隧道；语音和动作同步通过播放音频状态驱动。约 40 秒。 ");
}

// 9 Results and roadmap
{
  const slide = ppt.slides.add();
  slide.background.fill = C.white; addAccent(slide); addTitle(slide, "当前原型已跑通完整交互链路"); addFooter(slide, 9);
  placeholder(slide, 72, 176, 420, 320, "最终效果截图", "替换为：扫描校徽、数字人显示、回复文本和语音播放中的画面");
  addText(slide, "当前实现", 548, 174, 160, 32, { size: 25, bold: true, color: C.deepBlue });
  bulletList(slide, [
    { text: "扫描校徽生成数字人", color: C.blue },
    { text: "文本问答与语音播报", color: C.purple },
    { text: "播放语音联动 Talking 动作", color: C.cyan },
  ], 552, 226, 570, 54);
  addText(slide, "未来扩展", 548, 426, 160, 32, { size: 25, bold: true, color: C.deepBlue });
  flowNode(slide, 548, 482, 150, 82, "语音输入", "录音上传识别\n作为扩展", C.orange);
  arrow(slide, 700, 500, 34);
  flowNode(slide, 740, 482, 150, 82, "知识库", "接入校园资料", C.blue);
  arrow(slide, 892, 500, 34);
  flowNode(slide, 932, 482, 180, 82, "表情口型", "更自然的数字人", C.purple);
  notes(slide, "这一页总结效果和未来。当前稳定链路是：扫描校徽、生成数字人、文本问答、语音播报、动作联动。语音输入如果现场还不稳定，就不要说成已完成，可以说已经预留为未来扩展方向。后续还可以接校园知识库、表情和口型同步。约 40 秒。 ");
}

// 10 Thanks
{
  const slide = ppt.slides.add();
  slide.background.fill = C.white;
  addAccent(slide);
  addText(slide, "谢谢聆听", 86, 172, 520, 72, { size: 58, bold: true, color: C.ink });
  addText(slide, "欢迎老师批评指正", 90, 260, 420, 40, { size: 28, color: C.muted });
  slide.shapes.add({ geometry: "rect", position: { left: 92, top: 336, width: 124, height: 6 }, fill: C.blue, line: { style: "solid", fill: C.blue, width: 0 } });
  addText(slide, "项目关键词", 90, 394, 180, 28, { size: 22, bold: true, color: C.deepBlue });
  addText(slide, "Unity / AR Foundation / Mixamo / TypeScript / DeepSeek / 火山引擎 TTS", 90, 438, 710, 32, { size: 22, color: C.muted });
  placeholder(slide, 830, 150, 310, 360, "现场演示入口", "可替换为二维码、演示截图或项目仓库结构截图");
  addText(slide, "Q & A", 92, 572, 200, 42, { size: 34, bold: true, color: C.purple });
  notes(slide, "结束时简短收束：本项目完成了基于校徽识别的 AR 数字人交互原型，重点价值是把静态校园标识转化为可交互入口。随后进入现场演示或回答问题。约 20 到 30 秒。 ");
}

await fs.mkdir(qaDir, { recursive: true });
for (const [index, slide] of ppt.slides.items.entries()) {
  const stem = `slide-${String(index + 1).padStart(2, "0")}`;
  await writeBlob(path.join(qaDir, `${stem}.png`), await ppt.export({ slide, format: "png", scale: 1 }));
  const layout = await slide.export({ format: "layout" });
  await fs.writeFile(path.join(qaDir, `${stem}.layout.json`), await layout.text(), "utf8");
}
await writeBlob(path.join(qaDir, "montage.webp"), await ppt.export({ format: "webp", montage: true, scale: 1 }));

const pptx = await PresentationFile.exportPptx(ppt);
await pptx.save(outputPptx);
console.log(outputPptx);
