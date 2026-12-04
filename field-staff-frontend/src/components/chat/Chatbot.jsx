import { useCallback, useEffect, useRef, useState } from "react";
import ReactMarkdown from "react-markdown";
import remarkGfm from "remark-gfm";

import ChatChart from "./ChatChart";
import chatService from "../../services/chatService";

const BUTTON_SIZE = 56; // matches h-14 w-14
const DRAG_THRESHOLD_PX = 4;

const ROLE_QUESTIONS = {
    FieldStaff: [
        "Show me my pending tasks",
        "Show me my completed tasks",
        "Show me my in progress tasks",
        "How many tasks do I have?",
    ],
    Supervisor: [
        "Show me today's tasks",
        "Which tasks are overdue?",
        "Show me staff workload",
        "Give me an operational summary",
    ],
    Admin: [
        "Give me an overall operational summary",
        "How many tasks are overdue?",
        "Show me staff workload",
        "Show me all service tasks",
    ],
};

function clampPosition(x, y) {
    const maxX = Math.max(0, window.innerWidth - BUTTON_SIZE);
    const maxY = Math.max(0, window.innerHeight - BUTTON_SIZE);

    return {
        x: Math.max(0, Math.min(x, maxX)),
        y: Math.max(0, Math.min(y, maxY)),
    };
}

function createMessage(role, content, chart = null) {
    const uniqueId =
        typeof crypto !== "undefined" && crypto.randomUUID
            ? crypto.randomUUID()
            : `${Date.now()}-${Math.random().toString(36).slice(2, 9)}`;

    return {
        id: uniqueId,
        role,
        content,
        chart,
    };
}

function Chatbot({ roleName }) {
    const suggestedQuestions = ROLE_QUESTIONS[roleName?.trim()] || [
        "Give me an operational summary",
    ];

    const [isOpen, setIsOpen] = useState(false);
    const [messages, setMessages] = useState([]);
    const [input, setInput] = useState("");
    const [loading, setLoading] = useState(false);
    const [conversationId, setConversationId] = useState(null);

    const [conversations, setConversations] = useState([]);
    const [historyLoading, setHistoryLoading] = useState(false);
    const [isDraggingUI, setIsDraggingUI] = useState(false);

    const [position, setPosition] = useState(() =>
        clampPosition(window.innerWidth - 80, window.innerHeight - 80)
    );

    const messagesEndRef = useRef(null);
    const inputRef = useRef(null);
    const historyInitialized = useRef(false);
    const isMountedRef = useRef(true);
    const requestSeqRef = useRef(0);

    const dragState = useRef({
        pointerId: null,
        dragging: false,
        moved: false,
        startX: 0,
        startY: 0,
        offsetX: 0,
        offsetY: 0,
    });

    useEffect(() => {
        isMountedRef.current = true;
        return () => {
            isMountedRef.current = false;
        };
    }, []);

    // Keep floating button inside viewport when window resizes
    useEffect(() => {
        const handleResize = () => {
            setPosition((prev) => clampPosition(prev.x, prev.y));
        };

        window.addEventListener("resize", handleResize);
        return () => window.removeEventListener("resize", handleResize);
    }, []);

    // Scroll to the latest message
    useEffect(() => {
        if (isOpen) {
            messagesEndRef.current?.scrollIntoView({
                behavior: "smooth",
            });
        }
    }, [messages, loading, isOpen]);

    // Focus input and handle Escape when open
    useEffect(() => {
        if (!isOpen) return;

        inputRef.current?.focus();

        const handleKeyDown = (event) => {
            if (event.key === "Escape") {
                setIsOpen(false);
            }
        };

        window.addEventListener("keydown", handleKeyDown);
        return () => window.removeEventListener("keydown", handleKeyDown);
    }, [isOpen]);

    const loadConversations = useCallback(async () => {
        try {
            if (isMountedRef.current) {
                setHistoryLoading(true);
            }

            const response = await chatService.getConversations();
            const savedConversations = Array.isArray(response)
                ? response
                : Array.isArray(response?.data)
                  ? response.data
                  : [];

            if (isMountedRef.current) {
                setConversations(savedConversations);
            }

            return savedConversations;
        } catch (error) {
            console.error("Failed to load conversations:", error);
            return [];
        } finally {
            if (isMountedRef.current) {
                setHistoryLoading(false);
            }
        }
    }, []);

    const loadExistingConversation = useCallback(async (id) => {
        if (!id) return;

        const seq = ++requestSeqRef.current;

        try {
            if (isMountedRef.current) {
                setHistoryLoading(true);
            }

            const response = await chatService.getConversationDetails(id);
            if (!response || !isMountedRef.current || seq !== requestSeqRef.current) {
                return;
            }

            const rawMessages = Array.isArray(response.messages)
                ? response.messages
                : [];

            const restoredMessages = rawMessages.map((msg, index) => ({
                id: msg.messageId ?? `${id}-${index}`,
                role: msg.sender,
                content: msg.messageContent ?? "",
                chart: msg.chart || null,
            }));

            setConversationId(response.conversationId ?? id);
            setMessages(restoredMessages);
            setInput("");
        } catch (error) {
            console.error("Failed to load conversation:", error);
        } finally {
            if (isMountedRef.current && seq === requestSeqRef.current) {
                setHistoryLoading(false);
            }
        }
    }, []);

    // Initialize chatbot history once on first open
    useEffect(() => {
        if (!isOpen || historyInitialized.current) return;

        historyInitialized.current = true;

        const initializeChat = async () => {
            const savedConversations = await loadConversations();
            if (!isMountedRef.current) return;

            if (savedConversations.length > 0 && savedConversations[0]?.conversationId) {
                await loadExistingConversation(savedConversations[0].conversationId);
            }
        };

        initializeChat();
    }, [isOpen, loadConversations, loadExistingConversation]);

    const sendMessage = async (rawMessage) => {
        const trimmed = rawMessage.trim();
        if (!trimmed || loading || historyLoading) return;

        const seq = ++requestSeqRef.current;
        const userMessage = createMessage("user", trimmed);

        setMessages((prev) => [...prev, userMessage]);
        setInput("");
        setLoading(true);

        try {
            let activeConversationId = conversationId;

            if (!activeConversationId) {
                const conversation = await chatService.createConversation();
                if (!isMountedRef.current || seq !== requestSeqRef.current) return;

                activeConversationId =
                    conversation?.conversationId ?? conversation?.data?.conversationId;

                if (!activeConversationId) {
                    throw new Error("Missing conversationId from createConversation");
                }

                setConversationId(activeConversationId);
                await loadConversations();
                if (!isMountedRef.current || seq !== requestSeqRef.current) return;
            }

            const response = await chatService.sendMessage(
                activeConversationId,
                trimmed
            );
            if (!isMountedRef.current || seq !== requestSeqRef.current) return;

            const replyText =
                response?.reply ??
                response?.data?.reply ??
                "I didn't receive a response. Please try again.";

            const chartData = response?.chart ?? response?.data?.chart ?? null;

            setMessages((prev) => [
                ...prev,
                createMessage("assistant", replyText, chartData),
            ]);
        } catch (error) {
            console.error("Chat error:", error);
            if (!isMountedRef.current || seq !== requestSeqRef.current) return;

            setMessages((prev) => [
                ...prev,
                createMessage(
                    "assistant",
                    "Something went wrong. Please try again."
                ),
            ]);
        } finally {
            if (isMountedRef.current && seq === requestSeqRef.current) {
                setLoading(false);
                inputRef.current?.focus();
            }
        }
    };

    const handleSendMessage = (e) => {
        e.preventDefault();
        sendMessage(input);
    };

    const handleClearChat = () => {
        if (loading || historyLoading) return;

        requestSeqRef.current += 1;
        setMessages([]);
        setInput("");
        setConversationId(null);
        inputRef.current?.focus();
    };

    const handleNewChat = () => {
        if (loading || historyLoading) return;

        requestSeqRef.current += 1;
        setConversationId(null);
        setMessages([]);
        setInput("");
        inputRef.current?.focus();
    };

    const handleSelectConversation = async (id) => {
        if (loading || historyLoading || id === conversationId) return;

        await loadExistingConversation(id);
    };

    // Drag floating assistant button cleanly without blocking clicks
    const handlePointerDown = (e) => {
        if (e.button !== 0 && e.pointerType === "mouse") return;

        dragState.current = {
            pointerId: e.pointerId,
            dragging: true,
            moved: false,
            startX: e.clientX,
            startY: e.clientY,
            offsetX: e.clientX - position.x,
            offsetY: e.clientY - position.y,
        };
    };

    const handlePointerMove = (e) => {
        const state = dragState.current;
        if (!state.dragging || state.pointerId !== e.pointerId) return;

        const deltaX = e.clientX - state.startX;
        const deltaY = e.clientY - state.startY;

        if (
            !state.moved &&
            (Math.abs(deltaX) > DRAG_THRESHOLD_PX ||
                Math.abs(deltaY) > DRAG_THRESHOLD_PX)
        ) {
            state.moved = true;
            setIsDraggingUI(true);
        }

        if (!state.moved) return;

        setPosition(
            clampPosition(
                e.clientX - state.offsetX,
                e.clientY - state.offsetY
            )
        );
    };

    const handlePointerUp = (e) => {
        const state = dragState.current;
        if (!state.dragging || state.pointerId !== e.pointerId) return;

        const wasDragged = state.moved;

        dragState.current = {
            pointerId: null,
            dragging: false,
            moved: false,
            startX: 0,
            startY: 0,
            offsetX: 0,
            offsetY: 0,
        };

        setIsDraggingUI(false);

        if (!wasDragged) {
            setIsOpen((prev) => !prev);
        }
    };

    const handlePointerCancel = () => {
        dragState.current = {
            pointerId: null,
            dragging: false,
            moved: false,
            startX: 0,
            startY: 0,
            offsetX: 0,
            offsetY: 0,
        };
        setIsDraggingUI(false);
    };

    return (
        <>
            {/* Floating Assistant Button */}
            <button
                type="button"
                onPointerDown={handlePointerDown}
                onPointerMove={handlePointerMove}
                onPointerUp={handlePointerUp}
                onPointerCancel={handlePointerCancel}
                style={{
                    position: "fixed",
                    left: `${position.x}px`,
                    top: `${position.y}px`,
                    touchAction: "none",
                    cursor: isDraggingUI ? "grabbing" : "grab",
                }}
                className="z-50 flex h-14 w-14 items-center justify-center
                    rounded-full bg-blue-600 text-white shadow-lg
                    transition hover:scale-105 hover:bg-blue-700
                    focus:outline-none focus:ring-2 focus:ring-blue-500
                    focus:ring-offset-2"
                title="AI Assistant"
                aria-label="Toggle AI Assistant"
                aria-expanded={isOpen}
            >
                {isOpen ? (
                    <span className="text-2xl leading-none" aria-hidden="true">
                        &times;
                    </span>
                ) : (
                    <svg
                        xmlns="http://www.w3.org/2000/svg"
                        className="h-7 w-7"
                        fill="none"
                        viewBox="0 0 24 24"
                        stroke="currentColor"
                        strokeWidth={2}
                        aria-hidden="true"
                    >
                        <path
                            strokeLinecap="round"
                            strokeLinejoin="round"
                            d="M8 10h.01M12 10h.01M16 10h.01M21 12c0 4.418-4.03 8-9 8a10.2 10.2 0 01-4-.8L3 20l1.2-3.6A7.5 7.5 0 013 12c0-4.418 4.03-8 9-8s9 3.582 9 8z"
                        />
                    </svg>
                )}
            </button>

            {/* Chat Window */}
            {isOpen && (
                <div
                    role="dialog"
                    aria-label="AI Operational Assistant"
                    className="fixed bottom-24 right-6 z-50 flex
                        h-[650px] w-[calc(100vw-2rem)] max-w-[850px]
                        flex-col overflow-hidden rounded-xl border
                        border-gray-200 bg-white shadow-2xl"
                >
                    {/* Header */}
                    <div
                        className="flex shrink-0 items-center justify-between
                            bg-blue-600 px-5 py-4 text-white"
                    >
                        <div>
                            <h2 className="font-semibold">
                                AI Operational Assistant
                            </h2>

                            <p className="text-xs text-blue-100">
                                Your field operations assistant
                                {conversations.length > 0
                                    ? ` · ${conversations.length} saved`
                                    : ""}
                            </p>
                        </div>

                        <div className="flex items-center gap-2">
                            <button
                                type="button"
                                onClick={handleClearChat}
                                disabled={
                                    messages.length === 0 ||
                                    loading ||
                                    historyLoading
                                }
                                title="Clear conversation"
                                className="rounded px-2.5 py-1.5 text-sm
                                    transition hover:bg-blue-700
                                    disabled:cursor-not-allowed
                                    disabled:opacity-40"
                            >
                                Clear
                            </button>

                            <button
                                type="button"
                                onClick={() => setIsOpen(false)}
                                className="rounded px-2 py-1 text-xl
                                    leading-none transition hover:bg-blue-700"
                                aria-label="Close chatbot"
                            >
                                <span aria-hidden="true">&times;</span>
                            </button>
                        </div>
                    </div>

                    {/* Split Body: Sidebar + Chat Area */}
                    <div className="flex min-h-0 flex-1 overflow-hidden">
                        {/* Left Sidebar */}
                        <div className="flex w-64 shrink-0 flex-col border-r border-gray-200 bg-gray-50 p-3">
                            <button
                                type="button"
                                onClick={handleNewChat}
                                disabled={loading || historyLoading}
                                className="w-full rounded-lg bg-blue-600 px-4 py-2 text-sm font-medium text-white transition hover:bg-blue-700 disabled:cursor-not-allowed disabled:opacity-50"
                            >
                                + New Chat
                            </button>

                            <h3 className="mb-3 mt-5 px-2 text-xs font-semibold uppercase tracking-wide text-gray-500">
                                Recent Chats
                            </h3>

                            <div className="flex-1 space-y-1 overflow-y-auto">
                                {historyLoading && conversations.length === 0 ? (
                                    <p className="px-2 text-sm text-gray-500">
                                        Loading conversations...
                                    </p>
                                ) : conversations.length === 0 ? (
                                    <p className="px-2 text-sm text-gray-500">
                                        No conversations yet.
                                    </p>
                                ) : (
                                    conversations.map((conversation) => (
                                        <button
                                            key={conversation.conversationId}
                                            type="button"
                                            onClick={() =>
                                                handleSelectConversation(
                                                    conversation.conversationId
                                                )
                                            }
                                            disabled={loading || historyLoading}
                                            className={`w-full truncate rounded-lg px-3 py-2 text-left text-sm transition disabled:cursor-not-allowed disabled:opacity-50 ${
                                                conversationId ===
                                                conversation.conversationId
                                                    ? "bg-blue-100 font-medium text-blue-700"
                                                    : "text-gray-700 hover:bg-gray-200"
                                            }`}
                                        >
                                            {conversation.title ||
                                                `Conversation ${conversation.conversationId}`}
                                        </button>
                                    ))
                                )}
                            </div>
                        </div>

                        {/* Right Chat Area */}
                        <div className="flex min-h-0 min-w-0 flex-1 flex-col">
                            {/* Messages */}
                            <div className="flex-1 space-y-4 overflow-y-auto bg-gray-50 p-4">
                                {historyLoading && messages.length === 0 && (
                                    <div className="flex h-full items-center justify-center">
                                        <p className="text-sm text-gray-500">
                                            Loading conversation...
                                        </p>
                                    </div>
                                )}

                                {/* Welcome Screen */}
                                {!historyLoading && messages.length === 0 && (
                                    <div className="flex min-h-full flex-col justify-center gap-4">
                                        <div className="text-center">
                                            <div className="mb-3 text-4xl">
                                                <span role="img" aria-label="Robot">
                                                    🤖
                                                </span>
                                            </div>

                                            <h3 className="font-semibold text-gray-800">
                                                How can I help you?
                                            </h3>

                                            <p className="mt-1 text-sm text-gray-500">
                                                Ask me about your service operations.
                                            </p>
                                        </div>

                                        {/* Suggested Questions */}
                                        <div className="space-y-2">
                                            <p className="text-xs font-semibold uppercase tracking-wide text-gray-400">
                                                Suggested questions
                                            </p>

                                            {suggestedQuestions.map((question) => (
                                                <button
                                                    key={question}
                                                    type="button"
                                                    onClick={() =>
                                                        sendMessage(question)
                                                    }
                                                    disabled={
                                                        loading || historyLoading
                                                    }
                                                    className="w-full rounded-lg border border-gray-200 bg-white px-3 py-3 text-left text-sm text-gray-700 transition hover:border-blue-400 hover:bg-blue-50 disabled:cursor-not-allowed disabled:opacity-50"
                                                >
                                                    {question}
                                                </button>
                                            ))}
                                        </div>
                                    </div>
                                )}

                                {/* Conversation */}
                                {messages.map((message) => {
                                    const isUser = message.role === "user";

                                    return (
                                        <div
                                            key={message.id}
                                            className={`flex items-start gap-2 ${
                                                isUser
                                                    ? "justify-end"
                                                    : "justify-start"
                                            }`}
                                        >
                                            {!isUser && (
                                                <div
                                                    className="flex h-8 w-8 shrink-0 items-center justify-center rounded-full bg-purple-100 text-xs font-semibold text-purple-700"
                                                    title="AI Assistant"
                                                >
                                                    <span>AI</span>
                                                </div>
                                            )}

                                            <div
                                                className={`min-w-0 rounded-xl px-3 py-2 text-sm ${
                                                    isUser
                                                        ? "max-w-[85%] bg-blue-600 text-white"
                                                        : "w-full max-w-[95%] border border-gray-200 bg-white text-gray-800 shadow-sm"
                                                }`}
                                            >
                                                {isUser ? (
                                                    <p className="whitespace-pre-wrap">
                                                        {message.content}
                                                    </p>
                                                ) : (
                                                    <div className="w-full min-w-0">
                                                        <div className="prose prose-sm max-w-none prose-table:border-collapse prose-th:border prose-th:border-gray-300 prose-th:bg-gray-100 prose-th:p-2 prose-td:border prose-td:border-gray-300 prose-td:p-2">
                                                            <ReactMarkdown
                                                                remarkPlugins={[
                                                                    remarkGfm,
                                                                ]}
                                                            >
                                                                {message.content}
                                                            </ReactMarkdown>
                                                        </div>

                                                        {message.chart && (
                                                            <ChatChart
                                                                chart={message.chart}
                                                            />
                                                        )}
                                                    </div>
                                                )}
                                            </div>

                                            {isUser && (
                                                <div
                                                    className="flex h-8 w-8 shrink-0 items-center justify-center rounded-full bg-blue-100 text-xs font-semibold text-blue-700"
                                                    title="You"
                                                >
                                                    <span>You</span>
                                                </div>
                                            )}
                                        </div>
                                    );
                                })}

                                {/* Typing Indicator */}
                                {loading && (
                                    <div className="flex items-start justify-start gap-2">
                                        <div className="flex h-8 w-8 shrink-0 items-center justify-center rounded-full bg-purple-100 text-xs font-semibold text-purple-700">
                                            <span>AI</span>
                                        </div>

                                        <div className="flex items-center gap-1 rounded-xl border border-gray-200 bg-white px-4 py-3 shadow-sm">
                                            <span className="h-2 w-2 animate-bounce rounded-full bg-blue-500" />
                                            <span className="h-2 w-2 animate-bounce rounded-full bg-blue-500 [animation-delay:150ms]" />
                                            <span className="h-2 w-2 animate-bounce rounded-full bg-blue-500 [animation-delay:300ms]" />
                                        </div>
                                    </div>
                                )}

                                <div ref={messagesEndRef} />
                            </div>

                            {/* Message Input */}
                            <form
                                onSubmit={handleSendMessage}
                                className="flex shrink-0 items-center gap-2 border-t border-gray-200 bg-white p-3"
                            >
                                <input
                                    ref={inputRef}
                                    type="text"
                                    value={input}
                                    onChange={(e) => setInput(e.target.value)}
                                    placeholder="Ask something..."
                                    disabled={loading || historyLoading}
                                    aria-label="Message input"
                                    className="min-w-0 flex-1 rounded-lg border border-gray-300 px-3 py-2 text-sm focus:outline-none focus:ring-2 focus:ring-blue-500 disabled:bg-gray-100"
                                />

                                <button
                                    type="submit"
                                    aria-label="Send message"
                                    disabled={
                                        loading ||
                                        historyLoading ||
                                        !input.trim()
                                    }
                                    className="rounded-lg bg-blue-600 px-4 py-2 text-sm font-medium text-white transition hover:bg-blue-700 disabled:cursor-not-allowed disabled:opacity-50"
                                >
                                    <svg
                                        xmlns="http://www.w3.org/2000/svg"
                                        width="24"
                                        height="24"
                                        viewBox="0 0 24 24"
                                        fill="none"
                                        stroke="currentColor"
                                        strokeWidth="2"
                                        strokeLinecap="round"
                                        strokeLinejoin="round"
                                        aria-hidden="true"
                                    >
                                        <path d="M10.03 15.76a3 3 0 0 0-1.8-1.8l-5.71-2.08a1 1 0 0 1 .1-1.8l17-7a1 1 0 0 1 1.3 1.3l-7 17a1 1 0 0 1-1.86-.04z" />
                                        <path d="M20.7 3.3 9.34 14.66" />
                                    </svg>
                                </button>
                            </form>
                        </div>
                    </div>
                </div>
            )}
        </>
    );
}

export default Chatbot;