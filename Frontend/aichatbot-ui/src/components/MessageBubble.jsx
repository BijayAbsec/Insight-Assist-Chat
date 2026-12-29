import { useEffect, useState } from "react";
import { Copy, Share2, Pencil, Check, X, Send } from "lucide-react";
import InsightMark from "./InsightMark";

export default function MessageBubble({ message, user, onEdit, onSaveEdit, editingDisabled = false }) {
  const isUser = message.role?.toLowerCase() === "user";
  const name = isUser ? (user?.fullName || "You") : "Insight Assist";
  const time = message.createdAt || message.createdAtUtc;
  const formattedTime = time
    ? new Date(time).toLocaleTimeString([], { hour: "numeric", minute: "2-digit" })
    : "";
  const [copied, setCopied] = useState(false);
  const [editing, setEditing] = useState(false);
  const [editedContent, setEditedContent] = useState(message.content || "");

  useEffect(() => {
    if (!editing) setEditedContent(message.content || "");
  }, [message.content, editing]);

  const copyMessage = async () => {
    const text = message.content || "";
    try {
      await navigator.clipboard.writeText(text);
    } catch {
      const textArea = document.createElement("textarea");
      textArea.value = text;
      textArea.style.position = "fixed";
      textArea.style.opacity = "0";
      document.body.appendChild(textArea);
      textArea.select();
      document.execCommand("copy");
      textArea.remove();
    }
    setCopied(true);
    window.setTimeout(() => setCopied(false), 1600);
  };

  const shareMessage = async () => {
    const text = message.content || "";
    try {
      if (navigator.share) await navigator.share({ text });
      else await navigator.clipboard.writeText(text);
    } catch (error) {
      if (error?.name !== "AbortError") {
        try { await navigator.clipboard.writeText(text); } catch { /* Clipboard unavailable. */ }
      }
    }
  };

  const beginEdit = () => {
    if (editingDisabled) return;
    setEditedContent(message.content || "");
    setEditing(true);
    onEdit?.(message);
  };

  const cancelEdit = () => {
    setEditing(false);
    setEditedContent(message.content || "");
  };

  const submitEdit = async () => {
    const value = editedContent.trim();
    if (!value || value === (message.content || "").trim() || editingDisabled) return;
    await onSaveEdit?.(message, value);
    setEditing(false);
  };

  return (
    <div className={`message-row ${isUser ? "user-row" : "assistant-row"}`}>
      {!isUser && <InsightMark size={34} className="message-avatar bot-icon" />}

      {isUser ? (
        <div className="user-message-stack">
          {editing ? (
            <div className="user-message-edit-box">
              <textarea
                autoFocus
                value={editedContent}
                onChange={(event) => setEditedContent(event.target.value)}
                onKeyDown={(event) => {
                  if ((event.ctrlKey || event.metaKey) && event.key === "Enter") {
                    event.preventDefault();
                    submitEdit();
                  }
                  if (event.key === "Escape") cancelEdit();
                }}
                aria-label="Edit your message"
              />
              <div className="user-message-edit-actions">
                <button type="button" className="edit-cancel-btn" onClick={cancelEdit}>
                  <X size={14} /> Cancel
                </button>
                <button
                  type="button"
                  className="edit-submit-btn"
                  onClick={submitEdit}
                  disabled={!editedContent.trim() || editedContent.trim() === (message.content || "").trim()}
                >
                  <Send size={14} /> Save & submit
                </button>
              </div>
              <small>Ctrl + Enter to submit · Esc to cancel</small>
            </div>
          ) : (
            <>
              <div className="message-text user-message-bubble">{message.content}</div>
              <div className="user-message-actions" aria-label="Message actions">
                <button type="button" onClick={copyMessage} title={copied ? "Copied" : "Copy message"} aria-label="Copy message">
                  {copied ? <Check size={15} /> : <Copy size={15} />}
                </button>
                <button type="button" onClick={shareMessage} title="Share message" aria-label="Share message">
                  <Share2 size={15} />
                </button>
                <button type="button" onClick={beginEdit} title="Edit message" aria-label="Edit message" disabled={editingDisabled}>
                  <Pencil size={15} />
                </button>
              </div>
            </>
          )}
        </div>
      ) : (
        <div className="message-content">
          <div className="message-meta">
            <strong>{name}</strong>
            {formattedTime && <time>{formattedTime}</time>}
          </div>
          <div className="message-text">{message.content}</div>
        </div>
      )}

      {isUser && (
        <div className="message-avatar user-icon">
          {user?.fullName?.charAt(0)?.toUpperCase() || "U"}
        </div>
      )}
    </div>
  );
}
