import { useCallback, useEffect, useRef, useState } from "react";
import { Menu } from "lucide-react";
import { useNavigate } from "react-router-dom";
import { useAuth } from "../context/AuthContext";

import Sidebar from "../components/Sidebar";
import ChatWindow from "../components/ChatWindow";

import {
  getConversations,
  createConversation,
  getMessages,
  streamChatMessage,
  deleteConversation,
  renameConversation,
  streamEditedMessage,
  getConversationBranches,
  activateConversationBranch,
} from "../services/chatService";

export default function Dashboard() {
  const { user, logout } = useAuth();
  const navigate = useNavigate();

  const [conversations, setConversations] = useState([]);
  const [activeConversation, setActiveConversation] = useState(null);
  const [messages, setMessages] = useState([]);
  const [branches, setBranches] = useState([]);
  const [loading, setLoading] = useState(false);
  const [pageLoading, setPageLoading] = useState(true);
  const [error, setError] = useState("");
  const [sidebarCollapsed, setSidebarCollapsed] = useState(false);
  const [pinnedIds, setPinnedIds] = useState(() => {
    try { return JSON.parse(localStorage.getItem("insightAssistPinned") || "[]"); }
    catch { return []; }
  });

  const abortControllerRef = useRef(null);

  const loadConversations = useCallback(async () => {
    try {
      const data = await getConversations();
      setConversations(data);

      if (data.length > 0) {
        setActiveConversation((current) => current && data.some((item) => item.id === current.id)
          ? data.find((item) => item.id === current.id)
          : data[0]);
      }
    } catch (err) {
      setError(err.response?.data?.message || "Unable to load conversations.");
    } finally {
      setPageLoading(false);
    }
  }, []);

  useEffect(() => {
    loadConversations();
  }, [loadConversations]);

  useEffect(() => {
    const onKeyDown = (event) => {
      if ((event.ctrlKey || event.metaKey) && event.key.toLowerCase() === "k") {
        event.preventDefault();
        handleNewChat();
      }
    };
    window.addEventListener("keydown", onKeyDown);
    return () => window.removeEventListener("keydown", onKeyDown);
  });

  useEffect(() => {
    if (!activeConversation) {
      setMessages([]);
      return;
    }

    let cancelled = false;

    const loadHistory = async () => {
      setError("");
      setMessages([]);

      try {
        const [data, branchData] = await Promise.all([
          getMessages(activeConversation.id),
          getConversationBranches(activeConversation.id),
        ]);

        if (!cancelled) {
          setMessages(data);
          setBranches(branchData);
        }
      } catch (err) {
        if (!cancelled) {
          setError(err.response?.data?.message || "Unable to load messages.");
        }
      }
    };

    loadHistory();

    return () => {
      cancelled = true;
    };
  }, [activeConversation?.id]);

  const handleSwitchBranch = async (branchId) => {
    if (!activeConversation || loading || branchId === activeConversation.activeBranchId) return;
    setError("");
    try {
      await activateConversationBranch(activeConversation.id, branchId);
      const [branchData, messageData, conversationData] = await Promise.all([
        getConversationBranches(activeConversation.id),
        getMessages(activeConversation.id),
        getConversations(),
      ]);
      setBranches(branchData);
      setMessages(messageData);
      const updated = conversationData.find((item) => item.id === activeConversation.id);
      if (updated) {
        setActiveConversation(updated);
        setConversations(conversationData);
      }
    } catch (err) {
      setError(err.response?.data?.message || err.message || "Unable to switch conversation version.");
    }
  };

  const handleNewChat = async () => {
    setError("");

    try {
      const conversation = await createConversation("New Conversation");

      setConversations((previous) => [conversation, ...previous]);

      setActiveConversation(conversation);
      setMessages([]);
    } catch (err) {
      setError(err.response?.data?.message || "Unable to create conversation.");
    }
  };

  const handleSendMessage = async (content) => {
    if (loading) return;

    setError("");

    let conversation = activeConversation;

    try {
      if (!conversation) {
        conversation = await createConversation(content.slice(0, 50));

        setConversations((previous) => [conversation, ...previous]);

        setActiveConversation(conversation);
      }

      const userMessageId = `temp-user-${Date.now()}`;
      const assistantMessageId = `temp-assistant-${Date.now()}`;

      setMessages((previous) => [
        ...previous,
        {
          id: userMessageId,
          role: "User",
          content,
        },
        {
          id: assistantMessageId,
          role: "Assistant",
          content: "",
        },
      ]);

      setLoading(true);

      const controller = new AbortController();
      abortControllerRef.current = controller;

      let fullResponse = "";

      await streamChatMessage(
        conversation.id,
        content,
        (chunk) => {
          fullResponse += chunk;

          setMessages((previous) =>
            previous.map((message) =>
              message.id === assistantMessageId
                ? {
                    ...message,
                    content: fullResponse,
                  }
                : message,
            ),
          );
        },
        controller.signal,
      );

      // Reload persisted messages after successful generation.
      const savedMessages = await getMessages(conversation.id);
      setMessages(savedMessages);

      // Refresh conversation information.
      const updatedConversations = await getConversations();
      setConversations(updatedConversations);

      const updatedConversation = updatedConversations.find(
        (item) => item.id === conversation.id,
      );

      if (updatedConversation) {
        setActiveConversation(updatedConversation);
      }
    } catch (err) {
      if (err.name !== "AbortError") {
        setError(
          err.message || "Unable to get an AI response. Please try again.",
        );
      }

      // The backend saves the user message before generation.
      // Reload persisted history to remove temporary UI messages.
      if (conversation) {
        try {
          const savedMessages = await getMessages(conversation.id);
          setMessages(savedMessages);
        } catch {
          // Keep the current UI if history cannot be reloaded.
        }
      }
    } finally {
      setLoading(false);
      abortControllerRef.current = null;
    }
  };

  const handleStopGeneration = () => {
    abortControllerRef.current?.abort();
  };

  const handleEditUserMessage = (message) => {
    // The message component switches to its inline editor; no bottom-composer draft is needed.
    if (loading || !message?.id) return;
  };

  const handleSaveEditedMessage = async (message, revisedContent) => {
    if (loading || !activeConversation || !message?.id) return;

    setError("");
    const conversationId = activeConversation.id;
    const messageIndex = messages.findIndex((item) => item.id === message.id);
    if (messageIndex < 0) return;

    // Keep the current branch visible until the server creates and activates the new branch.
    const assistantMessageId = `temp-edited-assistant-${Date.now()}`;
    setMessages((previous) => [
      ...previous.slice(0, messageIndex),
      { ...message, content: revisedContent },
      { id: assistantMessageId, role: "Assistant", content: "" },
    ]);
    setLoading(true);

    const controller = new AbortController();
    abortControllerRef.current = controller;
    let fullResponse = "";

    try {
      await streamEditedMessage(
        conversationId,
        message.id,
        revisedContent,
        (chunk) => {
          fullResponse += chunk;
          setMessages((previous) => previous.map((item) =>
            item.id === assistantMessageId ? { ...item, content: fullResponse } : item
          ));
        },
        controller.signal,
      );

      const [savedMessages, updatedConversations, updatedBranches] = await Promise.all([
        getMessages(conversationId),
        getConversations(),
        getConversationBranches(conversationId),
      ]);
      setMessages(savedMessages);
      setBranches(updatedBranches);
      setConversations(updatedConversations);
      const updatedConversation = updatedConversations.find((item) => item.id === conversationId);
      if (updatedConversation) setActiveConversation(updatedConversation);
    } catch (err) {
      if (err.name !== "AbortError") {
        setError(err.message || "Unable to regenerate the edited message.");
      }
      try {
        setMessages(await getMessages(conversationId));
      } catch {
        // Retain the optimistic state if history reload also fails.
      }
    } finally {
      setLoading(false);
      abortControllerRef.current = null;
    }
  };

  const handleRenameConversation = async (conversation) => {
    const nextTitle = window.prompt("Rename chat", conversation.title || "New conversation");
    const title = nextTitle?.trim();
    if (!title || title === conversation.title) return;

    try {
      const updated = await renameConversation(conversation.id, title);
      setConversations((previous) => previous.map((item) => item.id === conversation.id ? { ...item, ...updated } : item));
      setActiveConversation((current) => current?.id === conversation.id ? { ...current, ...updated } : current);
      setError("");
    } catch (err) {
      setError(err.response?.data?.message || err.message || "Unable to rename conversation.");
    }
  };

  const handleTogglePin = (id) => {
    setPinnedIds((previous) => {
      const next = previous.includes(id) ? previous.filter((value) => value !== id) : [...previous, id];
      localStorage.setItem("insightAssistPinned", JSON.stringify(next));
      return next;
    });
  };

  const handleDeleteConversation = async (id) => {
    const confirmed = window.confirm(
      "Are you sure you want to delete this conversation?",
    );

    if (!confirmed) return;

    if (activeConversation?.id === id) {
      abortControllerRef.current?.abort();
    }

    try {
      await deleteConversation(id);

      const remaining = conversations.filter((item) => item.id !== id);

      setConversations(remaining);

      if (activeConversation?.id === id) {
        setActiveConversation(remaining[0] || null);
        setMessages([]);
      }
    } catch (err) {
      setError(err.response?.data?.message || "Unable to delete conversation.");
    }
  };

  const handleLogout = () => {
    abortControllerRef.current?.abort();
    logout();
    navigate("/login", { replace: true });
  };

  if (pageLoading) {
    return <div className="dashboard-loading">Loading chatbot...</div>;
  }

  return (
    <div className="app-shell">
      <header className="app-header">
        <button className="mobile-menu-btn" onClick={() => setSidebarCollapsed((value) => !value)} title="Toggle conversations"><Menu size={20} /></button>
        <div className="brand-lockup">
          <img className="rassai-logo" src="/rassai-logo.png" alt="Rassai Software and Consultancy" />
        </div>
        <div className="header-divider" />
        <h1>Insight Assist™ Chat</h1>
        <div className="header-spacer" />
        <div className="header-account"><span>{user?.fullName || "User"}</span><div className="header-avatar">{user?.fullName?.charAt(0)?.toUpperCase() || "U"}</div></div>
      </header>
      <div className="dashboard-layout">
      <Sidebar
        conversations={conversations}
        activeConversation={activeConversation}
        onSelect={setActiveConversation}
        onNewChat={handleNewChat}
        onDelete={handleDeleteConversation}
        onRename={handleRenameConversation}
        onTogglePin={handleTogglePin}
        pinnedIds={pinnedIds}
        onLogout={handleLogout}
        user={user}
        collapsed={sidebarCollapsed}
        onToggle={() => setSidebarCollapsed((value) => !value)}
      />

      <ChatWindow
        conversation={activeConversation}
        messages={messages}
        branches={branches}
        onSwitchBranch={handleSwitchBranch}
        onSend={handleSendMessage}
        onStop={handleStopGeneration}
        onEditMessage={handleEditUserMessage}
        onSaveEditMessage={handleSaveEditedMessage}
        loading={loading}
        error={error}
        user={user}
      />
      </div>
    </div>
  );
}
