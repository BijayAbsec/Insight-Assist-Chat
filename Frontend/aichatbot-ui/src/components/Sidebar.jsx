import { useMemo, useState } from "react";
import { ChevronLeft, ChevronRight, LogOut, MessageSquare, MoreHorizontal, Plus, Search, Trash2, X } from "lucide-react";

function getDateLabel(value) {
  if (!value) return "PREVIOUS 7 DAYS";
  const date = new Date(value);
  if (Number.isNaN(date.getTime())) return "PREVIOUS 7 DAYS";
  const today = new Date();
  const startToday = new Date(today.getFullYear(), today.getMonth(), today.getDate());
  const startDate = new Date(date.getFullYear(), date.getMonth(), date.getDate());
  const days = Math.floor((startToday - startDate) / 86400000);
  return days <= 0 ? "TODAY" : days <= 7 ? "PREVIOUS 7 DAYS" : "OLDER";
}

function formatTime(value) {
  if (!value) return "";
  const date = new Date(value);
  return Number.isNaN(date.getTime()) ? "" : date.toLocaleTimeString([], { hour: "numeric", minute: "2-digit" });
}

export default function Sidebar({ conversations, activeConversation, onSelect, onNewChat, onDelete, onRename, onTogglePin, pinnedIds = [], onLogout, user, collapsed, onToggle }) {
  const [search, setSearch] = useState("");
  const [menuId, setMenuId] = useState(null);
  const filtered = useMemo(() => conversations.filter((item) => (item.title || "New conversation").toLowerCase().includes(search.toLowerCase())), [conversations, search]);
  const groups = ["PINNED", "TODAY", "PREVIOUS 7 DAYS", "OLDER"];
  const dateOf = (item) => item.updatedAt || item.createdAt || item.createdAtUtc;

  return (
    <aside className={`chat-sidebar ${collapsed ? "is-collapsed" : ""}`}>
      <div className="sidebar-topline">
        {!collapsed && <h2>Conversations</h2>}
        <button className="sidebar-collapse" onClick={onToggle} title={collapsed ? "Expand sidebar" : "Collapse sidebar"}>
          {collapsed ? <ChevronRight size={18} /> : <ChevronLeft size={18} />}
        </button>
      </div>
      <button className="new-chat-btn" onClick={onNewChat} title="New chat">
        <Plus size={18} /> {!collapsed && <><span>New chat</span><kbd>Ctrl + K</kbd></>}
      </button>
      {!collapsed && <label className="conversation-search"><Search size={15} /><input value={search} onChange={(e) => setSearch(e.target.value)} placeholder="Search conversations" /><button onClick={() => setSearch("")} aria-label="Clear search">{search && <X size={14} />}</button></label>}
      <div className="conversation-list">
        {groups.map((group) => {
          const items = group === "PINNED"
            ? filtered.filter((item) => pinnedIds.includes(item.id))
            : filtered.filter((item) => !pinnedIds.includes(item.id) && getDateLabel(dateOf(item)) === group);
          if (!items.length) return null;
          return <section className="conversation-group" key={group}>
            {!collapsed && <div className="conversation-group-label">{group}</div>}
            {items.map((item) => <div key={item.id} className={`conversation-item ${activeConversation?.id === item.id ? "active" : ""}`}>
              <button className="conversation-select" onClick={() => onSelect(item)} title={item.title}>
                <MessageSquare size={16} />
                {!collapsed && <span className="conversation-copy"><strong>{item.title || "New conversation"}</strong><small>{formatTime(dateOf(item)) || " "}</small></span>}
              </button>
              {!collapsed && <div className="conversation-actions">
                <button className="conversation-more" onClick={() => setMenuId(menuId === item.id ? null : item.id)} title="Conversation options"><MoreHorizontal size={18} /></button>
                {menuId === item.id && <div className="conversation-menu">
                  <button onClick={() => { setMenuId(null); onTogglePin(item.id); }}><span className="conversation-menu-symbol pin-symbol" aria-hidden="true">📌</span><span>{pinnedIds.includes(item.id) ? "Unpin" : "Pin"}</span></button>
                  <button onClick={() => { setMenuId(null); onRename(item); }}><span className="conversation-menu-symbol rename-symbol" aria-hidden="true">✎</span><span>Rename</span></button>
                  <button className="delete-menu-item" onClick={() => { setMenuId(null); onDelete(item.id); }}><Trash2 size={14} /> Delete chat</button>
                </div>}
              </div>}
            </div>)}
          </section>;
        })}
        {!filtered.length && !collapsed && <div className="empty-conversations">No conversations found.</div>}
      </div>
      <div className="sidebar-footer">
        <div className="user-info">
          <div className="user-avatar">{user?.fullName?.charAt(0)?.toUpperCase() || "U"}</div>
          {!collapsed && <div className="user-details"><strong>{user?.fullName || "User"}</strong><small>Insight Assist</small></div>}
        </div>
        {!collapsed && <button className="logout-btn" onClick={onLogout} title="Logout"><LogOut size={17} /></button>}
      </div>
    </aside>
  );
}
