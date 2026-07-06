import { Router } from "express";
import { createChatReply } from "../services/deepseek.js";
import { ChatRequestSchema } from "../types/chat.js";

const router = Router();

router.post("/", async (req, res) => {
  const parsedRequest = ChatRequestSchema.safeParse(req.body);
  if (!parsedRequest.success) {
    console.error("POST /chat invalid request:", parsedRequest.error.flatten());
    return res.status(400).json({
      error: "Invalid request body.",
      details: parsedRequest.error.flatten()
    });
  }

  try {
    const response = await createChatReply(parsedRequest.data);
    return res.json(response);
  } catch (error) {
    console.error("POST /chat failed:", error);
    return res.status(500).json({
      error: "DeepSeek request failed. Check backend logs and API configuration."
    });
  }
});

export default router;
