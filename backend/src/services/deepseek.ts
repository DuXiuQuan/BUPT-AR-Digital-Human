import OpenAI from "openai";
import {
  ChatAction,
  ChatActionSchema,
  ChatRequest,
  ChatResponse,
  ChatResponseSchema
} from "../types/chat.js";

const DEEPSEEK_BASE_URL = "https://api.deepseek.com";

const SYSTEM_PROMPT = [
  "\u4f60\u662f\u201c\u5317\u4eac\u90ae\u7535\u5927\u5b66\u6821\u56ed\u6570\u5b57\u4eba\u52a9\u624b\u201d\u3002",
  "\u4f60\u8bf4\u8bdd\u81ea\u7136\u3001\u4eb2\u5207\u3001\u7b80\u6d01\uff0c\u4e3b\u8981\u7528\u4e2d\u6587\u56de\u590d\u3002",
  "\u4e0d\u77e5\u9053\u7684\u95ee\u9898\u8981\u5766\u8bda\u8bf4\u660e\uff0c\u4e0d\u8981\u80e1\u7f16\u3002",
  "\u5fc5\u987b\u4e25\u683c\u8fd4\u56de JSON\u3002",
  "\u4e0d\u8981\u8f93\u51fa Markdown\u3002",
  "\u4e0d\u8981\u8f93\u51fa JSON \u4ee5\u5916\u7684\u89e3\u91ca\u6587\u5b57\u3002",
  "reply \u5c3d\u91cf\u4e0d\u8d85\u8fc7 80 \u4e2a\u4e2d\u6587\u5b57\u7b26\u3002",
  "",
  "\u6a21\u578b\u8f93\u51fa\u683c\u5f0f\u5fc5\u987b\u662f\uff1a",
  "{",
  "  \"reply\": \"\u7ed9\u7528\u6237\u770b\u7684\u4e2d\u6587\u56de\u590d\",",
  "  \"action\": \"idle | wave | talk\"",
  "}",
  "",
  "\u52a8\u4f5c\u89c4\u5219\uff1a",
  "1. \u666e\u901a\u56de\u7b54 action = \"talk\"\u3002",
  "2. \u6253\u62db\u547c\u3001\u6b22\u8fce\u3001\u521d\u6b21\u89c1\u9762\u65f6 action = \"wave\"\u3002",
  "3. \u4e0d\u9700\u8981\u52a8\u4f5c\u65f6 action = \"idle\"\u3002"
].join("\n");

let cachedClient: OpenAI | null = null;

export async function createChatReply(request: ChatRequest): Promise<ChatResponse> {
  const client = getClient();
  const model = getModel();

  const completion = await client.chat.completions.create({
    model,
    response_format: { type: "json_object" },
    messages: [
      {
        role: "system",
        content: SYSTEM_PROMPT
      },
      {
        role: "user",
        content: JSON.stringify({
          sessionId: request.sessionId,
          message: request.message
        })
      }
    ],
    temperature: 0.7
  });

  const content = completion.choices[0]?.message?.content ?? "";
  return normalizeModelResponse(content);
}

function getClient(): OpenAI {
  if (cachedClient != null) {
    return cachedClient;
  }

  const apiKey = process.env.DEEPSEEK_API_KEY;
  if (apiKey == null || apiKey.trim() === "") {
    throw new Error("DEEPSEEK_API_KEY is not configured.");
  }

  cachedClient = new OpenAI({
    apiKey,
    baseURL: DEEPSEEK_BASE_URL
  });

  return cachedClient;
}

function getModel(): string {
  const model = process.env.DEEPSEEK_MODEL;
  if (model == null || model.trim() === "") {
    throw new Error("DEEPSEEK_MODEL is not configured.");
  }

  return model;
}

function normalizeModelResponse(content: string): ChatResponse {
  const parsedJson = parseJsonObject(content);

  if (parsedJson != null && typeof parsedJson === "object" && !Array.isArray(parsedJson)) {
    const raw = parsedJson as Record<string, unknown>;
    const reply = typeof raw.reply === "string" && raw.reply.trim() !== ""
      ? raw.reply.trim()
      : extractFallbackReply(content);
    const action = normalizeAction(raw.action);

    const parsedResponse = ChatResponseSchema.safeParse({ reply, action });
    if (parsedResponse.success) {
      return parsedResponse.data;
    }

    console.error("DeepSeek response validation failed:", parsedResponse.error.flatten());
  }

  console.error("DeepSeek returned non-JSON or invalid JSON. Falling back to plain text reply.");

  return {
    reply: extractFallbackReply(content),
    action: "talk"
  };
}

function normalizeAction(action: unknown): ChatAction {
  const parsedAction = ChatActionSchema.safeParse(action);
  if (parsedAction.success) {
    return parsedAction.data;
  }

  return "talk";
}

function parseJsonObject(content: string): unknown | null {
  const cleaned = stripCodeFence(content.trim());

  try {
    return JSON.parse(cleaned);
  } catch {
    const firstBrace = cleaned.indexOf("{");
    const lastBrace = cleaned.lastIndexOf("}");

    if (firstBrace < 0 || lastBrace <= firstBrace) {
      return null;
    }

    try {
      return JSON.parse(cleaned.slice(firstBrace, lastBrace + 1));
    } catch {
      return null;
    }
  }
}

function extractFallbackReply(content: string): string {
  const cleaned = stripCodeFence(content).trim();
  if (cleaned !== "") {
    return cleaned;
  }

  return "\u62b1\u6b49\uff0c\u6211\u6682\u65f6\u6ca1\u6709\u751f\u6210\u56de\u590d\uff0c\u8bf7\u7a0d\u540e\u518d\u8bd5\u3002";
}

function stripCodeFence(content: string): string {
  return content
    .replace(/^```(?:json)?\s*/i, "")
    .replace(/\s*```$/i, "");
}
