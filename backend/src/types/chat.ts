import { z } from "zod";

export const ChatActionSchema = z.enum(["idle", "wave", "talk"]);

export const ChatRequestSchema = z.object({
  sessionId: z.string().trim().min(1).max(100),
  message: z.string().trim().min(1).max(2000)
});

export const ChatResponseSchema = z.object({
  reply: z.string().trim().min(1),
  action: ChatActionSchema
}).strip();

export const ChatTtsResponseSchema = ChatResponseSchema.extend({
  audioUrl: z.string()
}).strip();

export const VoiceChatResponseSchema = ChatTtsResponseSchema.extend({
  recognizedText: z.string().trim().min(1)
}).strip();

export type ChatAction = z.infer<typeof ChatActionSchema>;
export type ChatRequest = z.infer<typeof ChatRequestSchema>;
export type ChatResponse = z.infer<typeof ChatResponseSchema>;
export type ChatTtsResponse = z.infer<typeof ChatTtsResponseSchema>;
export type VoiceChatResponse = z.infer<typeof VoiceChatResponseSchema>;
