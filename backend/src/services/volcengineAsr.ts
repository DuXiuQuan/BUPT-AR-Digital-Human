import { randomUUID } from "node:crypto";
import { setTimeout as delay } from "node:timers/promises";

type VolcengineAsrConfig = {
  submitEndpoint: string;
  queryEndpoint: string;
  apiKey: string;
  resourceId: string;
  pollIntervalMs: number;
  timeoutMs: number;
};

type SubmitAsrTaskInput = {
  audioUrl: string;
  audioFormat: string;
  sessionId: string;
};

type QueryResult = {
  statusCode: string;
  statusMessage: string;
  bodyText: string;
  recognizedText: string;
  hasResult: boolean;
};

export async function recognizeSpeechFromUrl(input: SubmitAsrTaskInput): Promise<string> {
  const config = getConfig();
  const requestId = randomUUID();

  await submitAsrTask(config, requestId, input);
  return pollAsrResult(config, requestId);
}

async function submitAsrTask(config: VolcengineAsrConfig, requestId: string, input: SubmitAsrTaskInput): Promise<void> {
  const body = {
    user: {
      uid: input.sessionId
    },
    audio: {
      format: input.audioFormat,
      url: input.audioUrl
    },
    request: {
      model_name: "bigmodel",
      enable_itn: true
    }
  };

  const response = await fetch(config.submitEndpoint, {
    method: "POST",
    headers: buildHeaders(config, requestId, true),
    body: JSON.stringify(body)
  });

  const statusCode = getHeader(response, "X-Api-Status-Code");
  const statusMessage = getHeader(response, "X-Api-Message");
  const responseText = await response.text();

  if (!response.ok || statusCode !== "20000000") {
    throw new Error(
      `Volcengine ASR submit failed. RequestId=${requestId}. HttpStatus=${response.status}. StatusCode=${statusCode || "<empty>"}. Message=${statusMessage || "<empty>"}. Body=${safeBody(responseText)}`
    );
  }
}

async function pollAsrResult(config: VolcengineAsrConfig, requestId: string): Promise<string> {
  const startedAt = Date.now();
  let lastResult: QueryResult | null = null;

  while (Date.now() - startedAt <= config.timeoutMs) {
    const queryResult = await queryAsrResult(config, requestId);
    lastResult = queryResult;

    if (queryResult.statusCode === "20000000" && queryResult.hasResult) {
      return queryResult.recognizedText;
    }

    if (isAsrStillProcessing(queryResult.statusCode)) {
      await delay(config.pollIntervalMs);
      continue;
    }

    if (queryResult.statusCode !== "" && queryResult.statusCode !== "20000000") {
      throw new Error(
        `Volcengine ASR query failed. RequestId=${requestId}. StatusCode=${queryResult.statusCode}. Message=${queryResult.statusMessage || "<empty>"}. Body=${safeBody(queryResult.bodyText)}`
      );
    }

    await delay(config.pollIntervalMs);
  }

  throw new Error(
    `Volcengine ASR timeout. RequestId=${requestId}. LastStatusCode=${lastResult?.statusCode || "<empty>"}. LastMessage=${lastResult?.statusMessage || "<empty>"}. LastBody=${safeBody(lastResult?.bodyText ?? "")}`
  );
}

async function queryAsrResult(config: VolcengineAsrConfig, requestId: string): Promise<QueryResult> {
  const response = await fetch(config.queryEndpoint, {
    method: "POST",
    headers: buildHeaders(config, requestId, false),
    body: "{}"
  });

  const statusCode = getHeader(response, "X-Api-Status-Code");
  const statusMessage = getHeader(response, "X-Api-Message");
  const bodyText = await response.text();

  if (!response.ok) {
    throw new Error(
      `Volcengine ASR query HTTP failed. RequestId=${requestId}. HttpStatus=${response.status}. StatusCode=${statusCode || "<empty>"}. Message=${statusMessage || "<empty>"}. Body=${safeBody(bodyText)}`
    );
  }

  return {
    statusCode,
    statusMessage,
    bodyText,
    ...extractRecognizedText(bodyText)
  };
}

function buildHeaders(config: VolcengineAsrConfig, requestId: string, includeSequence: boolean): Record<string, string> {
  const headers: Record<string, string> = {
    "Content-Type": "application/json",
    "X-Api-Key": config.apiKey,
    "X-Api-Resource-Id": config.resourceId,
    "X-Api-Request-Id": requestId
  };

  if (includeSequence) {
    headers["X-Api-Sequence"] = "-1";
  }

  return headers;
}

function extractRecognizedText(bodyText: string): { recognizedText: string; hasResult: boolean } {
  if (bodyText.trim() === "") {
    return { recognizedText: "", hasResult: false };
  }

  let parsed: unknown;
  try {
    parsed = JSON.parse(bodyText);
  } catch {
    return { recognizedText: "", hasResult: false };
  }

  const raw = parsed as Record<string, unknown>;
  const directText = getText(raw);
  if (directText !== "") {
    return { recognizedText: directText, hasResult: true };
  }

  const result = raw.result;
  if (Array.isArray(result)) {
    return {
      recognizedText: result.map(getText).filter(Boolean).join("").trim(),
      hasResult: true
    };
  }

  if (result != null && typeof result === "object") {
    return {
      recognizedText: getText(result as Record<string, unknown>),
      hasResult: true
    };
  }

  return { recognizedText: "", hasResult: false };
}

function getText(value: unknown): string {
  if (value == null || typeof value !== "object" || Array.isArray(value)) {
    return "";
  }

  const text = (value as Record<string, unknown>).text;
  return typeof text === "string" ? text.trim() : "";
}

function isAsrStillProcessing(statusCode: string): boolean {
  return statusCode === "" || statusCode === "20000001";
}

function getConfig(): VolcengineAsrConfig {
  return {
    submitEndpoint: getEnv("VOLCENGINE_ASR_SUBMIT_ENDPOINT", "https://openspeech.bytedance.com/api/v3/auc/bigmodel/submit"),
    queryEndpoint: getEnv("VOLCENGINE_ASR_QUERY_ENDPOINT", "https://openspeech.bytedance.com/api/v3/auc/bigmodel/query"),
    apiKey: getRequiredEnv("VOLCENGINE_ASR_API_KEY"),
    resourceId: getEnv("VOLCENGINE_ASR_RESOURCE_ID", "volc.seedasr.auc"),
    pollIntervalMs: getPositiveIntegerEnv("VOLCENGINE_ASR_POLL_INTERVAL_MS", 1500),
    timeoutMs: getPositiveIntegerEnv("VOLCENGINE_ASR_TIMEOUT_MS", 30000)
  };
}

function getHeader(response: Response, name: string): string {
  return response.headers.get(name)?.trim() ?? "";
}

function safeBody(body: string): string {
  const cleaned = body.trim();
  return cleaned === "" ? "<empty>" : cleaned.slice(0, 1000);
}

function getRequiredEnv(name: string): string {
  const value = process.env[name]?.trim();
  if (value == null || value === "") {
    throw new Error(`${name} is not configured.`);
  }

  return value;
}

function getEnv(name: string, fallback: string): string {
  const value = process.env[name]?.trim();
  return value == null || value === "" ? fallback : value;
}

function getPositiveIntegerEnv(name: string, fallback: number): number {
  const value = process.env[name]?.trim();
  if (value == null || value === "") {
    return fallback;
  }

  const parsed = Number(value);
  if (!Number.isFinite(parsed) || parsed <= 0) {
    throw new Error(`${name} must be a positive number.`);
  }

  return Math.floor(parsed);
}
