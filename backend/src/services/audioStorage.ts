import { randomUUID } from "node:crypto";
import { mkdir, writeFile } from "node:fs/promises";
import path from "node:path";
import { fileURLToPath } from "node:url";

const __filename = fileURLToPath(import.meta.url);
const __dirname = path.dirname(__filename);
const backendRoot = path.resolve(__dirname, "../..");
const audioDir = path.join(backendRoot, "public", "audio");

export async function saveAudioFile(audioBuffer: Buffer, format: string): Promise<string> {
  if (audioBuffer.length === 0) {
    throw new Error("Cannot save empty TTS audio buffer.");
  }

  const extension = normalizeAudioExtension(format);
  await mkdir(audioDir, { recursive: true });

  const filename = `${randomUUID()}.${extension}`;
  const outputPath = path.join(audioDir, filename);
  await writeFile(outputPath, audioBuffer);

  return filename;
}

export function buildAudioUrl(filename: string): string {
  const publicBaseUrl = process.env.PUBLIC_BASE_URL?.trim() || "http://localhost:3000";
  return `${publicBaseUrl.replace(/\/+$/, "")}/audio/${encodeURIComponent(filename)}`;
}

function normalizeAudioExtension(format: string): string {
  const normalized = format.trim().toLowerCase();
  if (/^[a-z0-9_]+$/.test(normalized)) {
    return normalized;
  }

  throw new Error(`Invalid audio format for file extension: ${format}`);
}
