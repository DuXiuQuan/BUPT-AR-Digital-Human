import { Router } from "express";
import { buildAudioUrl, saveAudioFile } from "../services/audioStorage.js";
import { createChatReply } from "../services/deepseek.js";
import { getConfiguredAudioFormat, synthesizeSpeech } from "../services/volcengineTts.js";
import { ChatRequestSchema, ChatTtsResponse } from "../types/chat.js";

const router = Router();

router.post("/", async (req, res) => {
  const parsedRequest = ChatRequestSchema.safeParse(req.body);
  if (!parsedRequest.success) {
    console.error("POST /chat-tts invalid request:", parsedRequest.error.flatten());
    return res.status(400).json({
      error: "Invalid request body.",
      details: parsedRequest.error.flatten()
    });
  }

  try {
    const chatResponse = await createChatReply(parsedRequest.data);
    let audioUrl = "";

    try {
      const audioBuffer = await synthesizeSpeech(chatResponse.reply, parsedRequest.data.sessionId);
      const filename = await saveAudioFile(audioBuffer, getConfiguredAudioFormat());
      audioUrl = buildAudioUrl(filename);
    } catch (ttsError) {
      console.error("POST /chat-tts TTS failed. Returning text response without audio:", sanitizeError(ttsError));
    }

    const response: ChatTtsResponse = {
      reply: chatResponse.reply,
      action: chatResponse.action,
      audioUrl
    };

    return res.json(response);
  } catch (error) {
    console.error("POST /chat-tts DeepSeek failed:", error);
    return res.status(500).json({
      error: "DeepSeek request failed. Check backend logs and API configuration."
    });
  }
});

function sanitizeError(error: unknown): string {
  if (error instanceof Error) {
    return error.message.replace(/(X-Api-Key|X-Api-Access-Key|VOLCENGINE_TTS_ACCESS_TOKEN)=\S+/gi, "$1=<hidden>");
  }

  return String(error);
}

export default router;
