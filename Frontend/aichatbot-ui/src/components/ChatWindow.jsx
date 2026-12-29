import { useEffect, useRef } from "react";
import { MoreHorizontal, ChevronLeft, ChevronRight } from "lucide-react";
import InsightMark from "./InsightMark";
import MessageBubble from "./MessageBubble";
import ChatInput from "./ChatInput";

export default function ChatWindow({ conversation, messages, branches = [], onSwitchBranch, onSend, onStop, onEditMessage, onSaveEditMessage, loading, error, user }) {
  const bottomRef = useRef(null);
  const activeBranchIndex = Math.max(0, branches.findIndex((branch) => branch.isActive));
  const hasMultipleBranches = branches.length > 1;
  useEffect(() => { bottomRef.current?.scrollIntoView({ behavior: "smooth", block: "end" }); }, [messages, loading]);

  return <main className="chat-main">
    <header className="chat-titlebar">
      <div className="chat-title-mark" />
      <h2>{conversation?.title || "New chat"}</h2>
      {hasMultipleBranches && (
        <div className="branch-version-control" aria-label="Conversation versions">
          <button type="button" title="Previous version" aria-label="Previous version"
            disabled={loading || activeBranchIndex <= 0}
            onClick={() => onSwitchBranch?.(branches[activeBranchIndex - 1]?.id)}>
            <ChevronLeft size={16} />
          </button>
          <span>Version {activeBranchIndex + 1} of {branches.length}</span>
          <button type="button" title="Next version" aria-label="Next version"
            disabled={loading || activeBranchIndex >= branches.length - 1}
            onClick={() => onSwitchBranch?.(branches[activeBranchIndex + 1]?.id)}>
            <ChevronRight size={16} />
          </button>
        </div>
      )}
      <button className="titlebar-more" title="More options"><MoreHorizontal size={20} /></button>
    </header>
    <section className="messages-container">
      {messages.length === 0 && !loading ? <div className="empty-chat"><InsightMark size={48} className="empty-chat-mark" /><h2>How can I help you today?</h2><p>Ask a question to start a conversation.</p></div> : messages.map((message) => <MessageBubble key={message.id} message={message} user={user} onEdit={onEditMessage} onSaveEdit={onSaveEditMessage} editingDisabled={loading} />)}
      {loading && (
        <div className="generation-status" role="status" aria-live="polite">
          <div className="generation-status-label">
            <span className="typing-dot" />
            <span>Insight Assist is thinking...</span>
          </div>
          <div className="generation-progress" aria-label="Generating response">
            <span className="generation-progress-indicator" />
          </div>
        </div>
      )}
      {error && <div className="chat-error">{error}</div>}
      <div ref={bottomRef} />
    </section>
    <footer className="chat-footer">
      <ChatInput onSend={onSend} onStop={onStop} loading={loading} />
      <p>Insight Assist may make mistakes. Verify important information.</p>
    </footer>
  </main>;
}
