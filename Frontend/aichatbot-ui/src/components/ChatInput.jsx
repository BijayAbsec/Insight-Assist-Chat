import { useEffect, useRef, useState } from "react";
import { Plus, Send, Square, Mic, MicOff, X, Pencil } from "lucide-react";

export default function ChatInput({ onSend, onStop, loading, draftRequest, onCancelEdit }) {
  const [content, setContent] = useState("");
  const [listening, setListening] = useState(false);
  const [voiceError, setVoiceError] = useState("");
  const recognitionRef = useRef(null);
  const contentRef = useRef("");
  const voiceBaseRef = useRef("");

  useEffect(() => {
    contentRef.current = content;
  }, [content]);

  useEffect(() => {
    if (draftRequest) setContent(draftRequest.text || "");
  }, [draftRequest?.id]);

  useEffect(() => () => {
    recognitionRef.current?.stop();
  }, []);

  const handleSubmit = () => {
    const value = content.trim();
    if (!value || loading) return;
    recognitionRef.current?.stop();
    onSend(value);
    setContent("");
    if (draftRequest) onCancelEdit?.();
  };

  const toggleVoice = () => {
    setVoiceError("");
    if (listening) {
      recognitionRef.current?.stop();
      setListening(false);
      return;
    }

    const SpeechRecognition = window.SpeechRecognition || window.webkitSpeechRecognition;
    if (!SpeechRecognition) {
      setVoiceError("Voice input is not supported in this browser. Please use Chrome or Edge.");
      return;
    }

    const recognition = new SpeechRecognition();
    recognition.lang = "en-IN";
    recognition.continuous = true;
    recognition.interimResults = true;
    recognition.maxAlternatives = 1;
    recognitionRef.current = recognition;

    // Keep the text that existed before recording separate from the speech result.
    // The Web Speech API returns the complete results list on each event; rebuilding
    // the transcript prevents previously received words from being appended again.
    voiceBaseRef.current = contentRef.current.trim();

    recognition.onstart = () => setListening(true);
    recognition.onresult = (event) => {
      const finalParts = [];
      const interimParts = [];

      for (let index = 0; index < event.results.length; index += 1) {
        const result = event.results[index];
        const transcript = result[0]?.transcript?.trim();
        if (!transcript) continue;
        if (result.isFinal) finalParts.push(transcript);
        else interimParts.push(transcript);
      }

      const spoken = [...finalParts, ...interimParts].join(" ").replace(/\s+/g, " ").trim();
      const base = voiceBaseRef.current;
      const nextContent = [base, spoken].filter(Boolean).join(base && spoken ? " " : "");
      setContent(nextContent);
      contentRef.current = nextContent;
    };
    recognition.onerror = (event) => {
      setListening(false);
      if (event.error === "not-allowed") setVoiceError("Microphone permission was denied. Allow microphone access in your browser.");
      else if (event.error !== "no-speech" && event.error !== "aborted") setVoiceError("Voice input could not start. Please try again.");
    };
    recognition.onend = () => {
      setListening(false);
      if (recognitionRef.current === recognition) recognitionRef.current = null;
    };
    try {
      recognition.start();
    } catch {
      setListening(false);
      setVoiceError("Voice input is already starting. Please try again.");
    }
  };

  const handleKeyDown = (event) => {
    if (event.key === "Enter" && !event.shiftKey) {
      event.preventDefault();
      handleSubmit();
    }
  };

  return <div className="composer-area">
    {draftRequest && (
      <div className="composer-edit-banner" role="status">
        <div className="composer-edit-label"><Pencil size={14} /><span>Editing your message</span></div>
        <button type="button" onClick={() => { setContent(""); onCancelEdit?.(); }} aria-label="Cancel editing" title="Cancel editing"><X size={16} /></button>
      </div>
    )}
    <div className={`chat-input-wrapper ${listening ? "is-listening" : ""} ${draftRequest ? "is-editing" : ""}`}>

      <button className="composer-attach" title="Add attachment" type="button" aria-label="Add attachment"><Plus size={20} /></button>
      <textarea value={content} onChange={(event) => setContent(event.target.value)} onKeyDown={handleKeyDown} placeholder="Ask a follow-up question..." rows={1} disabled={loading} />
      <button className={`voice-btn ${listening ? "voice-listening" : ""}`} type="button" onClick={toggleVoice} disabled={loading} title={listening ? "Stop voice input" : "Start voice input"} aria-label={listening ? "Stop voice input" : "Start voice input"}>
        {listening ? <MicOff size={18} /> : <Mic size={18} />}
      </button>
      {loading ? <button className="send-btn stop-btn" onClick={onStop} title="Stop generating" aria-label="Stop generating"><Square size={15} /></button> : <button className="send-btn" onClick={handleSubmit} disabled={!content.trim()} title={draftRequest ? "Submit revised message" : "Send message"} aria-label={draftRequest ? "Submit revised message" : "Send message"}><Send size={18} /></button>}
    </div>
    {draftRequest && <div className="composer-edit-actions"><button type="button" className="edit-cancel-btn" onClick={() => { setContent(""); onCancelEdit?.(); }}>Cancel</button><span>Submitting sends this revised prompt as a new chat turn.</span></div>}
    {listening && <div className="voice-status"><span /> Listening… speak now, then select the microphone to stop.</div>}
    {voiceError && <div className="voice-error" role="status">{voiceError}</div>}
  </div>;
}
