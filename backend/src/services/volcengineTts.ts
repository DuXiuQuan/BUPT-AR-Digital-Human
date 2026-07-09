import { randomBytes, randomUUID } from "node:crypto";
import tls from "node:tls";

const EVENT_SESSION_FINISHED = 152;
const EVENT_TTS_RESPONSE = 352;
const EVENT_CONNECTION_FINISHED = 52;
const EVENT_FINISH_CONNECTION = 2;

type VolcengineTtsConfig = {
  endpoint: string;
  appId: string;
  accessToken: string;
  resourceId: string;
  voiceType: string;
  format: string;
};

type ParsedVolcengineFrame = {
  event: number | null;
  messageType: number;
  payload: Buffer;
};

type PendingFrame = {
  opcode: number;
  chunks: Buffer[];
};

export async function synthesizeSpeech(text: string, sessionId: string): Promise<Buffer> {
  const config = getConfig();
  const requestId = randomUUID();
  const audioChunks: Buffer[] = [];

  return new Promise<Buffer>((resolve, reject) => {
    const endpoint = new URL(config.endpoint);
    const socket = tls.connect({
      host: endpoint.hostname,
      port: endpoint.port === "" ? 443 : Number(endpoint.port),
      servername: endpoint.hostname
    });

    let settled = false;
    let handshakeComplete = false;
    let receiveBuffer: Buffer = Buffer.alloc(0);
    let pendingFrame: PendingFrame | null = null;

    const timeout = setTimeout(() => {
      fail(new Error(`Volcengine TTS WebSocket timeout. RequestId=${requestId}.`));
    }, 30000);

    socket.on("secureConnect", () => {
      socket.write(buildHandshakeRequest(endpoint, config, requestId));
    });

    socket.on("data", (chunk) => {
      try {
        receiveBuffer = Buffer.concat([receiveBuffer, chunk]);

        if (!handshakeComplete) {
          const headerEnd = receiveBuffer.indexOf("\r\n\r\n");
          if (headerEnd < 0) {
            return;
          }

          const responseHeader = receiveBuffer.subarray(0, headerEnd).toString("utf8");
          receiveBuffer = receiveBuffer.subarray(headerEnd + 4);
          validateHandshakeResponse(responseHeader, requestId);
          handshakeComplete = true;

          const textFrame = buildVolcengineFrame(
            0x10,
            Buffer.from(JSON.stringify(buildRequestBody(text, sessionId, config)), "utf8")
          );
          socket.write(buildClientWebSocketFrame(textFrame));
        }

        while (true) {
          const parsed = tryReadServerWebSocketFrame(receiveBuffer);
          if (parsed == null) {
            break;
          }

          receiveBuffer = parsed.remaining;

          if (parsed.opcode === 0x8) {
            fail(new Error(`Volcengine TTS WebSocket closed by server. RequestId=${requestId}.`));
            return;
          }

          if (parsed.opcode === 0x9) {
            socket.write(buildClientWebSocketFrame(parsed.payload, 0xA));
            continue;
          }

          const message = collectMessage(parsed, pendingFrame);
          pendingFrame = message.pendingFrame;
          if (message.payload == null || message.opcode !== 0x2) {
            continue;
          }

          const volcFrame = parseVolcengineFrame(message.payload, requestId);
          if (volcFrame.messageType === 0xF) {
            fail(new Error(`Volcengine TTS error frame. RequestId=${requestId}. ${bufferToSafeText(volcFrame.payload)}`));
            return;
          }

          if (volcFrame.event === EVENT_TTS_RESPONSE) {
            audioChunks.push(volcFrame.payload);
          } else if (volcFrame.event === EVENT_SESSION_FINISHED) {
            checkSessionFinished(volcFrame.payload, requestId);
            finish();
            return;
          } else if (volcFrame.event === EVENT_CONNECTION_FINISHED) {
            finish();
            return;
          }
        }
      } catch (error) {
        fail(error);
      }
    });

    socket.on("error", fail);
    socket.on("end", () => {
      if (!settled && audioChunks.length > 0) {
        finish();
      }
    });

    function finish(): void {
      if (settled) {
        return;
      }

      settled = true;
      clearTimeout(timeout);
      socket.destroy();

      const audio = Buffer.concat(audioChunks);
      if (audio.length === 0) {
        reject(new Error(`Volcengine TTS returned no audio frames. RequestId=${requestId}.`));
        return;
      }

      resolve(audio);
    }

    function fail(error: unknown): void {
      if (settled) {
        return;
      }

      settled = true;
      clearTimeout(timeout);
      socket.destroy();
      reject(error instanceof Error ? error : new Error(String(error)));
    }
  });
}

export function getConfiguredAudioFormat(): string {
  return getEnv("VOLCENGINE_TTS_FORMAT", "mp3");
}

function getConfig(): VolcengineTtsConfig {
  const endpoint = getEnv("VOLCENGINE_TTS_ENDPOINT", "wss://openspeech.bytedance.com/api/v3/tts/unidirectional/stream");
  if (!endpoint.toLowerCase().startsWith("wss://")) {
    throw new Error("VOLCENGINE_TTS_ENDPOINT must be the WebSocket URL from the Volcengine TTS V3 document.");
  }

  return {
    endpoint,
    appId: getOptionalEnv("VOLCENGINE_TTS_APP_ID"),
    accessToken: getRequiredEnv("VOLCENGINE_TTS_ACCESS_TOKEN"),
    resourceId: getEnv("VOLCENGINE_TTS_RESOURCE_ID", "seed-tts-2.0"),
    voiceType: getRequiredEnv("VOLCENGINE_TTS_VOICE_TYPE"),
    format: getEnv("VOLCENGINE_TTS_FORMAT", "mp3")
  };
}

function buildHandshakeRequest(endpoint: URL, config: VolcengineTtsConfig, requestId: string): string {
  const key = randomBytes(16).toString("base64");
  const path = `${endpoint.pathname}${endpoint.search}`;
  const headers: Record<string, string> = {
    Host: endpoint.host,
    Upgrade: "websocket",
    Connection: "Upgrade",
    "Sec-WebSocket-Key": key,
    "Sec-WebSocket-Version": "13",
    "X-Api-Resource-Id": config.resourceId,
    "X-Api-Request-Id": requestId
  };

  if (config.appId !== "") {
    headers["X-Api-App-Key"] = config.appId;
    headers["X-Api-Access-Key"] = config.accessToken;
  } else {
    headers["X-Api-Key"] = config.accessToken;
  }

  return [
    `GET ${path} HTTP/1.1`,
    ...Object.entries(headers).map(([name, value]) => `${name}: ${value}`),
    "",
    ""
  ].join("\r\n");
}

function validateHandshakeResponse(responseHeader: string, requestId: string): void {
  const statusLine = responseHeader.split("\r\n")[0] ?? "";
  if (!statusLine.includes(" 101 ")) {
    throw new Error(`Volcengine TTS WebSocket handshake failed. RequestId=${requestId}. Header=${responseHeader.slice(0, 1000)}`);
  }
}

function buildVolcengineFrame(secondByte: number, payload: Buffer): Buffer {
  const header = Buffer.alloc(8);
  header[0] = 0x11;
  header[1] = secondByte;
  header[2] = 0x10;
  header[3] = 0x00;
  header.writeUInt32BE(payload.length, 4);
  return Buffer.concat([header, payload]);
}

function buildFinishConnectionFrame(): Buffer {
  return buildVolcengineFrame(0x14, Buffer.from("{}", "utf8"));
}

function buildRequestBody(text: string, sessionId: string, config: VolcengineTtsConfig) {
  return {
    namespace: "BidirectionalTTS",
    user: {
      uid: sessionId
    },
    req_params: {
      text,
      speaker: config.voiceType,
      audio_params: {
        format: config.format,
        sample_rate: 24000
      }
    }
  };
}

function buildClientWebSocketFrame(payload: Buffer, opcode = 0x2): Buffer {
  const payloadLength = payload.length;
  const lengthBytes = getWebSocketLengthBytes(payloadLength);
  const header = Buffer.alloc(2 + lengthBytes.length + 4);
  header[0] = 0x80 | opcode;
  header[1] = 0x80 | getWebSocketLengthMarker(payloadLength);
  lengthBytes.copy(header, 2);

  const maskOffset = 2 + lengthBytes.length;
  const mask = randomBytes(4);
  mask.copy(header, maskOffset);

  const maskedPayload = Buffer.alloc(payloadLength);
  for (let i = 0; i < payloadLength; i += 1) {
    maskedPayload[i] = payload[i] ^ mask[i % 4];
  }

  return Buffer.concat([header, maskedPayload]);
}

function getWebSocketLengthMarker(payloadLength: number): number {
  if (payloadLength < 126) {
    return payloadLength;
  }

  if (payloadLength <= 0xffff) {
    return 126;
  }

  return 127;
}

function getWebSocketLengthBytes(payloadLength: number): Buffer {
  if (payloadLength < 126) {
    return Buffer.alloc(0);
  }

  if (payloadLength <= 0xffff) {
    const bytes = Buffer.alloc(2);
    bytes.writeUInt16BE(payloadLength, 0);
    return bytes;
  }

  const bytes = Buffer.alloc(8);
  bytes.writeBigUInt64BE(BigInt(payloadLength), 0);
  return bytes;
}

function tryReadServerWebSocketFrame(buffer: Buffer): { fin: boolean; opcode: number; payload: Buffer; remaining: Buffer } | null {
  if (buffer.length < 2) {
    return null;
  }

  const firstByte = buffer[0];
  const secondByte = buffer[1];
  const fin = (firstByte & 0x80) !== 0;
  const opcode = firstByte & 0x0f;
  const masked = (secondByte & 0x80) !== 0;
  let payloadLength = secondByte & 0x7f;
  let offset = 2;

  if (payloadLength === 126) {
    if (buffer.length < offset + 2) {
      return null;
    }

    payloadLength = buffer.readUInt16BE(offset);
    offset += 2;
  } else if (payloadLength === 127) {
    if (buffer.length < offset + 8) {
      return null;
    }

    const bigLength = buffer.readBigUInt64BE(offset);
    if (bigLength > BigInt(Number.MAX_SAFE_INTEGER)) {
      throw new Error("WebSocket frame is too large.");
    }

    payloadLength = Number(bigLength);
    offset += 8;
  }

  let mask: Buffer | null = null;
  if (masked) {
    if (buffer.length < offset + 4) {
      return null;
    }

    mask = buffer.subarray(offset, offset + 4);
    offset += 4;
  }

  if (buffer.length < offset + payloadLength) {
    return null;
  }

  const payload = Buffer.from(buffer.subarray(offset, offset + payloadLength));
  if (mask != null) {
    for (let i = 0; i < payload.length; i += 1) {
      payload[i] = payload[i] ^ mask[i % 4];
    }
  }

  return {
    fin,
    opcode,
    payload,
    remaining: buffer.subarray(offset + payloadLength)
  };
}

function collectMessage(
  frame: { fin: boolean; opcode: number; payload: Buffer },
  pendingFrame: PendingFrame | null
): { opcode: number | null; payload: Buffer | null; pendingFrame: PendingFrame | null } {
  if (frame.opcode === 0x0) {
    if (pendingFrame == null) {
      throw new Error("Received unexpected WebSocket continuation frame.");
    }

    pendingFrame.chunks.push(frame.payload);
    if (!frame.fin) {
      return { opcode: null, payload: null, pendingFrame };
    }

    return {
      opcode: pendingFrame.opcode,
      payload: Buffer.concat(pendingFrame.chunks),
      pendingFrame: null
    };
  }

  if (!frame.fin) {
    return {
      opcode: null,
      payload: null,
      pendingFrame: {
        opcode: frame.opcode,
        chunks: [frame.payload]
      }
    };
  }

  return { opcode: frame.opcode, payload: frame.payload, pendingFrame: null };
}

function parseVolcengineFrame(payload: Buffer, requestId: string): ParsedVolcengineFrame {
  if (payload.length < 4) {
    throw new Error(`Volcengine TTS returned malformed frame. RequestId=${requestId}.`);
  }

  const headerSize = (payload[0] & 0x0f) * 4;
  const messageType = payload[1] >> 4;
  const flags = payload[1] & 0x0f;

  if (payload.length < headerSize) {
    throw new Error(`Volcengine TTS frame header is incomplete. RequestId=${requestId}.`);
  }

  if (messageType === 0xF) {
    const errorPayload = payload.length > headerSize + 4 ? payload.subarray(headerSize + 4) : Buffer.alloc(0);
    return { event: null, messageType, payload: errorPayload };
  }

  if (flags !== 0x4) {
    const contentLength = payload.readUInt32BE(headerSize);
    return {
      event: null,
      messageType,
      payload: payload.subarray(headerSize + 4, headerSize + 4 + contentLength)
    };
  }

  let offset = headerSize;
  const event = payload.readUInt32BE(offset);
  offset += 4;

  const sessionIdLength = payload.readUInt32BE(offset);
  offset += 4 + sessionIdLength;

  const contentLength = payload.readUInt32BE(offset);
  offset += 4;

  return {
    event,
    messageType,
    payload: payload.subarray(offset, offset + contentLength)
  };
}

function checkSessionFinished(payload: Buffer, requestId: string): void {
  if (payload.length === 0) {
    return;
  }

  const text = bufferToSafeText(payload);
  try {
    const parsed = JSON.parse(text) as { status_code?: unknown; message?: unknown };
    if (parsed.status_code == null || parsed.status_code === 20000000 || parsed.status_code === "20000000") {
      return;
    }

    throw new Error(`Volcengine TTS session failed. RequestId=${requestId}. ${text}`);
  } catch (error) {
    if (error instanceof SyntaxError) {
      return;
    }

    throw error;
  }
}

function bufferToSafeText(buffer: Buffer): string {
  const text = buffer.toString("utf8").trim();
  if (text === "") {
    return "<empty>";
  }

  return text.slice(0, 1000);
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

function getOptionalEnv(name: string): string {
  const value = process.env[name]?.trim();
  if (value == null || value === "" || value.startsWith("your_")) {
    return "";
  }

  return value;
}
