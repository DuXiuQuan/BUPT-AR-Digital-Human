import "dotenv/config";
import cors from "cors";
import express from "express";
import chatRouter from "./routes/chat.js";

const app = express();
const parsedPort = Number(process.env.PORT ?? 3000);
const port = Number.isFinite(parsedPort) ? parsedPort : 3000;

app.use(cors());
app.use(express.json({ limit: "1mb" }));

app.get("/health", (_req, res) => {
  res.json({ ok: true });
});

app.use("/chat", chatRouter);

app.listen(port, "0.0.0.0", () => {
  console.log(`digitalman backend listening on 0.0.0.0:${port}`);
});
