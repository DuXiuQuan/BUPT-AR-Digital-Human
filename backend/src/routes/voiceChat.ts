import { randomUUID } from "node:crypto";
import { mkdirSync } from "node:fs";
import { unlink } from "node:fs/promises";
import path from "node:path";
import { fileURLToPath } from "node:url";
import { Router } from "express";
import multer, { MulterError } from "multer";
import { buildAudioUrl, saveAudioFile } from "../services/audioStorage.js";
import { createChatReply } from "../services/deepseek.js";
import { recognizeSpeechFromUrl } from "../services/volcengineAsr.js";
import { getConfiguredAudioFormat, synthesizeSpeech } from "../services/volcengineTts.js";
import { VoiceChatResponse } from "../types/chat.js";

const router = Router();
const __filename = fileURLToPath(import.meta.url);
const __dirname = path.dirname(__filename);
const backendRoot = path.resolve(__dirname, "../..");
const uploadDir = path.join(backendRoot, "uploads", "voice");

mkdirSync(uploadDir, { recursive: true });

const allowedMimeTypes = new Set([
  "audio/wav",
  "audio/wave",
  "audio/x-wav",
  "audio/mpeg",
  "audio/mp3"
]);

const allowedExtensions = new Set([".wav", ".mp3"]);

const upload = multer({
  storage: multer.diskStorage({
    destination: (_req, _file, callback) => {
      callback(null, uploadDir);
    },
    filename: (_req, file, callback) => {
      const extension = getAudioExtension(file.originalname, file.mimetype);
      callback(null, `${randomUUID()}${extension}`);
    }
  }),
  limits: {
    fileSize: 10 * 1024 * 1024,
    files: 1
  },
  fileFilter: (_req, file, callback) => {
    if (isAllowedAudioFile(file)) {
      callback(null, true);
      return;
    }

    callback(new Error(`Unsupported audio file type. MIME=${file.mimetype}, Name=${file.originalname}`));
  }
});

router.post("/", (req, res) => {
  upload.single("audio")(req, res, async (uploadError: unknown) => {
    if (uploadError != null) {
      console.error("POST /voice-chat upload failed:", sanitizeError(uploadError));
      return res.status(400).json({
        error: getUploadErrorMessage(uploadError)
      });
    }

    const uploadedFile = req.file;
    if (uploadedFile == null) {
      return res.status(400).json({
        error: "Missing audio file. Upload multipart/form-data with field name 'audio'."
      });
    }

    const sessionId = normalizeSessionId(req.body?.sessionId);
    const uploadedAudioUrl = buildUploadedAudioUrl(uploadedFile.filename);
    const audioFormat = getAudioFormat(uploadedFile.filename, uploadedFile.mimetype);

    try {
      console.log(`POST /voice-chat: ASR submit. File=${uploadedFile.filename}, Format=${audioFormat}, Url=${uploadedAudioUrl}`);
      warnIfLocalPublicBaseUrl();

      const recognizedText = await recognizeSpeechFromUrl({
        audioUrl: uploadedAudioUrl,
        audioFormat,
        sessionId
      });

      if (recognizedText.trim() === "") {
        return res.status(400).json({
          error: "No speech recognized from uploaded audio."
        });
      }

      const chatResponse = await createChatReply({
        sessionId,
        message: recognizedText
      });

      let audioUrl = "";
      try {
        const audioBuffer = await synthesizeSpeech(chatResponse.reply, sessionId);
        const filename = await saveAudioFile(audioBuffer, getConfiguredAudioFormat());
        audioUrl = buildAudioUrl(filename);
      } catch (ttsError) {
        console.error("POST /voice-chat TTS failed. Returning text response without audio:", sanitizeError(ttsError));
      }

      const response: VoiceChatResponse = {
        recognizedText,
        reply: chatResponse.reply,
        action: chatResponse.action,
        audioUrl
      };

      return res.json(response);
    } catch (error) {
      console.error("POST /voice-chat failed:", sanitizeError(error));
      return res.status(500).json({
        error: getPublicErrorMessage(error)
      });
    } finally {
      await deleteUploadedFile(uploadedFile.path);
    }
  });
});

function isAllowedAudioFile(file: Express.Multer.File): boolean {
  const extension = path.extname(file.originalname).toLowerCase();
  return allowedMimeTypes.has(file.mimetype.toLowerCase()) || allowedExtensions.has(extension);
}

function getAudioExtension(originalName: string, mimeType: string): string {
  const extension = path.extname(originalName).toLowerCase();
  if (allowedExtensions.has(extension)) {
    return extension;
  }

  if (mimeType.toLowerCase() === "audio/mpeg" || mimeType.toLowerCase() === "audio/mp3") {
    return ".mp3";
  }

  return ".wav";
}

function getAudioFormat(filename: string, mimeType: string): string {
  const extension = path.extname(filename).toLowerCase();
  if (extension === ".mp3" || mimeType.toLowerCase() === "audio/mpeg" || mimeType.toLowerCase() === "audio/mp3") {
    return "mp3";
  }

  return "wav";
}

function buildUploadedAudioUrl(filename: string): string {
  const publicBaseUrl = process.env.PUBLIC_BASE_URL?.trim() || "http://localhost:3000";
  return `${publicBaseUrl.replace(/\/+$/, "")}/uploads/voice/${encodeURIComponent(filename)}`;
}

function warnIfLocalPublicBaseUrl(): void {
  const publicBaseUrl = process.env.PUBLIC_BASE_URL?.trim() || "http://localhost:3000";
  if (/^https?:\/\/(localhost|127\.0\.0\.1|10\.|172\.(1[6-9]|2\d|3[0-1])\.|192\.168\.)/i.test(publicBaseUrl)) {
    console.warn(
      "POST /voice-chat: PUBLIC_BASE_URL appears to be local or LAN-only. Volcengine ASR must fetch the uploaded audio URL from the public internet. Use ngrok/cloudflared or another public HTTPS URL for local ASR testing."
    );
  }
}

function normalizeSessionId(rawSessionId: unknown): string {
  if (typeof rawSessionId !== "string") {
    return "demo";
  }

  const trimmed = rawSessionId.trim();
  return trimmed === "" ? "demo" : trimmed.slice(0, 100);
}

async function deleteUploadedFile(filePath: string): Promise<void> {
  try {
    await unlink(filePath);
  } catch (error) {
    console.error("POST /voice-chat failed to delete uploaded temp file:", sanitizeError(error));
  }
}

function getUploadErrorMessage(error: unknown): string {
  if (error instanceof MulterError) {
    if (error.code === "LIMIT_FILE_SIZE") {
      return "Audio file is too large. Maximum size is 10MB.";
    }

    return `Audio upload failed: ${error.code}`;
  }

  if (error instanceof Error) {
    return error.message;
  }

  return "Audio upload failed.";
}

function getPublicErrorMessage(error: unknown): string {
  if (!(error instanceof Error)) {
    return "Voice chat failed. Check backend logs.";
  }

  const message = error.message;
  if (message.includes("VOLCENGINE_ASR")) {
    return "ASR configuration is missing or invalid. Check backend .env.";
  }

  if (message.includes("Volcengine ASR")) {
    return "ASR failed. Check uploaded audio URL, PUBLIC_BASE_URL, and Volcengine ASR configuration.";
  }

  if (message.includes("DEEPSEEK")) {
    return "DeepSeek request failed. Check backend logs and API configuration.";
  }

  return "Voice chat failed. Check backend logs.";
}

function sanitizeError(error: unknown): string {
  const message = error instanceof Error ? error.message : String(error);
  return message.replace(/(X-Api-Key|X-Api-Access-Key|VOLCENGINE_(?:ASR|TTS)_[A-Z_]*KEY|VOLCENGINE_TTS_ACCESS_TOKEN)=\S+/gi, "$1=<hidden>");
}

export default router;
