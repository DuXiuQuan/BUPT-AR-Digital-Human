import "dotenv/config";
import cors from "cors";
import express from "express";
import path from "node:path";
import { fileURLToPath } from "node:url";
import chatRouter from "./routes/chat.js";
import chatTtsRouter from "./routes/chatTts.js";
import voiceChatRouter from "./routes/voiceChat.js";

const app = express();
const parsedPort = Number(process.env.PORT ?? 3000);
const port = Number.isFinite(parsedPort) ? parsedPort : 3000;
const __filename = fileURLToPath(import.meta.url);
const __dirname = path.dirname(__filename);
const publicDir = path.resolve(__dirname, "../public");
const uploadsDir = path.resolve(__dirname, "../uploads");

app.use(cors());
app.use(express.json({ limit: "1mb" }));
app.use("/audio", express.static(path.join(publicDir, "audio")));
app.use("/uploads", express.static(uploadsDir));

app.get("/health", (_req, res) => {
  res.json({ ok: true });
});

app.use("/chat", chatRouter);
app.use("/chat-tts", chatTtsRouter);
app.use("/voice-chat", voiceChatRouter);

app.listen(port, "0.0.0.0", () => {
  console.log(`digitalman backend listening on 0.0.0.0:${port}`);
});
