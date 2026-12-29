import axiosClient from "../api/axiosClient";

export const getConversations = async () => {
  const response = await axiosClient.get("/conversations");
  return response.data;
};

export const createConversation = async (title) => {
  const response = await axiosClient.post("/conversations", {
    title,
  });
  return response.data;
};

export const getMessages = async (conversationId) => {
  const response = await axiosClient.get(
    `/conversations/${conversationId}/messages`,
  );
  return response.data;
};

export const sendChatMessage = async (conversationId, content) => {
  const response = await axiosClient.post(
    `/chat/conversations/${conversationId}/messages`,
    { content },
  );
  return response.data;
};

export const renameConversation = async (conversationId, title) => {
  const response = await axiosClient.put(`/conversations/${conversationId}`, { title });
  return response.data;
};

export const deleteConversation = async (conversationId) => {
  await axiosClient.delete(`/conversations/${conversationId}`);
};

// Shared Server-Sent Events reader for normal sends and edited-message regeneration.
const streamRequest = async (url, content, onChunk, signal) => {
  const baseUrl = import.meta.env.VITE_API_BASE_URL;
  const token = localStorage.getItem("token");

  if (!token) {
    throw new Error("Authentication token not found. Please log in again.");
  }

  const response = await fetch(
    `${baseUrl}${url}`,
    {
      method: "POST",
      headers: {
        "Content-Type": "application/json",
        Authorization: `Bearer ${token}`,
      },
      body: JSON.stringify({ content }),
      signal,
    },
  );

  if (!response.ok) {
    const errorText = await response.text();

    let message = `Chat request failed (${response.status}).`;

    try {
      const errorData = JSON.parse(errorText);
      message = errorData.message || message;
    } catch {
      if (errorText) message = errorText;
    }

    throw new Error(message);
  }

  if (!response.body) {
    throw new Error("Streaming response is not supported by this browser.");
  }

  const reader = response.body.getReader();
  const decoder = new TextDecoder();

  let buffer = "";
  let eventName = "message";
  let dataLines = [];
  let completed = false;

  const processEvent = () => {
    if (dataLines.length === 0) {
      eventName = "message";
      return;
    }

    const data = dataLines.join("\n");
    dataLines = [];

    if (data === "[DONE]") {
      completed = true;
      eventName = "message";
      return;
    }

    if (eventName === "error") {
      let message = "The AI service encountered an error.";

      try {
        const errorData = JSON.parse(data);
        message = errorData.error || message;
      } catch {
        message = data;
      }

      throw new Error(message);
    }

    let chunk;

    try {
      chunk = JSON.parse(data);
    } catch {
      chunk = data;
    }

    if (typeof chunk === "string" && chunk.length > 0) {
      onChunk(chunk);
    }

    eventName = "message";
  };

  try {
    while (!completed) {
      const { value, done } = await reader.read();

      if (done) {
        buffer += decoder.decode();
        break;
      }

      buffer += decoder.decode(value, { stream: true });

      const lines = buffer.split(/\r?\n/);
      buffer = lines.pop() ?? "";

      for (const line of lines) {
        if (line === "") {
          processEvent();
          if (completed) break;
          continue;
        }

        if (line.startsWith(":")) {
          continue;
        }

        if (line.startsWith("event:")) {
          eventName = line.slice(6).trim();
          continue;
        }

        if (line.startsWith("data:")) {
          dataLines.push(line.slice(5).replace(/^ /, ""));
        }
      }
    }

    if (!completed && (buffer || dataLines.length > 0)) {
      if (buffer.startsWith("data:")) {
        dataLines.push(buffer.slice(5).replace(/^ /, ""));
      }
      processEvent();
    }

    if (!completed) {
      throw new Error("The AI response stream ended unexpectedly.");
    }
  } finally {
    reader.releaseLock();
  }
};


export const streamChatMessage = (conversationId, content, onChunk, signal) =>
  streamRequest(
    `/chat/conversations/${conversationId}/messages/stream`,
    content,
    onChunk,
    signal,
  );

export const streamEditedMessage = (conversationId, messageId, content, onChunk, signal) =>
  streamRequest(
    `/chat/conversations/${conversationId}/messages/${messageId}/edit/stream`,
    content,
    onChunk,
    signal,
  );

export const getConversationBranches = async (conversationId) => {
  const response = await axiosClient.get(`/conversations/${conversationId}/branches`);
  return response.data;
};

export const activateConversationBranch = async (conversationId, branchId) => {
  const response = await axiosClient.put(`/conversations/${conversationId}/branches/${branchId}/activate`);
  return response.data;
};
