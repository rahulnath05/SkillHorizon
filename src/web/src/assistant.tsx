import { Fragment, useEffect, useLayoutEffect, useRef, useState, type CSSProperties, type FormEvent } from "react";
import { useNavigate } from "react-router-dom";
import {
  askAssistant,
  getConversation,
  type AssistantCard,
  type AssistantChip,
  type AssistantConversation,
  type AssistantMessage,
  type AssistantTimelineStrip,
} from "./api";
import { useTitle } from "./ui";

const SHOWN_AT_FIRST = 14;
const SOURCE_TICK_MS = 450;

// Plan 07. The employee home as a conversation built from the record (ADR-019, ADR-020).
// Layout follows the reference prototype: a stream of turns with an avatar gutter,
// and a dock at the bottom with suggestions and the question box that never scrolls away.
export function AssistantPage() {
  const navigate = useNavigate();
  const [conversation, setConversation] = useState<AssistantConversation | null>(null);
  const [problem, setProblem] = useState<string | null>(null);
  const [draft, setDraft] = useState("");
  const [pending, setPending] = useState(false);
  const [showAll, setShowAll] = useState(false);
  // This visit's briefing plays one message at a time, from the greeting down (like the prototype).
  const [intro, setIntro] = useState<{ first: number; end: number } | null>(null);
  const [revealed, setRevealed] = useState(0);
  const end = useRef<HTMLDivElement | null>(null);
  const stream = useRef<HTMLOListElement | null>(null);
  useTitle(conversation?.assistantName ?? "Conversation");

  const load = () => {
    setProblem(null);
    void getConversation()
      .then((next) => {
        const first = firstNewIndex(next);
        const quietMotion = window.matchMedia?.("(prefers-reduced-motion: reduce)").matches ?? false;
        setIntro(first >= 0 && !quietMotion ? { first, end: next.messages.length } : null);
        setRevealed(first >= 0 && !quietMotion ? 1 : 0);
        setConversation(next);
      })
      .catch((error: unknown) => setProblem(error instanceof Error ? error.message : "The conversation could not be loaded."));
  };

  useEffect(load, []);

  const playing = intro !== null && intro.first + revealed < intro.end;

  // Reveal the next briefing message after a pause that grows with the last one's length.
  useEffect(() => {
    if (!playing || !conversation || !intro) return;
    const last = conversation.messages[intro.first + revealed - 1];
    // A "What I read" card ticks its sources in one by one; wait for the last tick.
    const reading = last?.card?.kind === "sources" ? last.card.rows.length * SOURCE_TICK_MS : 0;
    const pause = 700 + Math.min(1600, (last?.text.length ?? 0) * 12) + (last?.card ? 500 : 0) + reading;
    const timer = window.setTimeout(() => setRevealed((count) => count + 1), pause);
    return () => window.clearTimeout(timer);
  }, [playing, revealed, conversation, intro]);

  // While the briefing plays, keep the newest message in view; the greeting starts at the top.
  useLayoutEffect(() => {
    if (!conversation || !intro) return;
    const index = intro.first + revealed - 1;
    const message = conversation.messages[index];
    if (!message) return;
    const frame = requestAnimationFrame(() => {
      const element = stream.current?.querySelector<HTMLElement>(`[data-message="${message.messageId}"]`);
      if (revealed === 1 && intro.first === 0) scrollToTop(end.current);
      else if (revealed === 1) element?.scrollIntoView({ block: "start" });
      else element?.scrollIntoView({ block: "nearest", behavior: "smooth" });
    });
    return () => cancelAnimationFrame(frame);
  }, [conversation, intro, revealed]);

  // With nothing new to play, open at the latest message; after a question, follow the answer.
  useLayoutEffect(() => {
    if (!conversation || playing || (intro && revealed === 0)) return;
    const frame = requestAnimationFrame(() => {
      const scroller = scrollerOf(end.current);
      if (scroller) scroller.scrollTop = scroller.scrollHeight;
      else window.scrollTo({ top: document.documentElement.scrollHeight });
    });
    return () => cancelAnimationFrame(frame);
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [conversation?.messages.length, pending, intro === null]);

  const skip = () => {
    if (intro) setRevealed(intro.end - intro.first);
  };

  const send = async (body: { text?: string; chipId?: string }) => {
    if (pending) return;
    skip();
    setIntro(null);
    setPending(true);
    setProblem(null);
    try {
      const added = await askAssistant(body);
      setConversation((current) => (current ? { ...current, messages: [...current.messages, ...added] } : current));
      if (body.text) setDraft("");
    } catch (error) {
      setProblem(error instanceof Error ? error.message : "That question was not accepted.");
    } finally {
      setPending(false);
    }
  };

  const choose = (chip: AssistantChip) => {
    if (chip.action === "open" && chip.target) navigate(chip.target);
    else if (chip.action === "ask") void send({ chipId: chip.id });
  };

  const submit = (event: FormEvent) => {
    event.preventDefault();
    const text = draft.trim();
    if (text) void send({ text });
  };

  const name = conversation?.assistantName ?? "HALO";
  const all = conversation?.messages ?? [];
  const visibleCount = intro ? Math.min(all.length, intro.first + revealed) : all.length;
  const messages = all.slice(0, playing ? visibleCount : all.length);
  const olderCount = intro ? intro.first : messages.length;
  const hidden = showAll ? 0 : Math.max(0, olderCount - SHOWN_AT_FIRST);
  const shown = messages.slice(hidden);

  return (
    <section data-screen="assistant" className="assistant">
      <header className="assistant-head">
        <Orb label={name} />
        <div>
          <h1>{name}</h1>
          <p>{conversation?.assistantMeaning ? conversation.assistantMeaning + " · " : ""}reads your record and says what changed. It suggests; the measurement decides.</p>
        </div>
      </header>

      {conversation?.timeline?.hasActiveRole ? <ReadinessStrip timeline={conversation.timeline} onNavigate={(path) => navigate(path)} /> : null}

      {!conversation && !problem ? <p className="assistant-wait">Reading your record…</p> : null}

      <ol className="assistant-stream" aria-live="polite" ref={stream}>
        {hidden > 0 ? (
          <li className="assistant-earlier">
            <button type="button" onClick={() => setShowAll(true)}>Show {hidden} earlier {hidden === 1 ? "message" : "messages"}</button>
          </li>
        ) : null}
        {shown.map((message, index) => {
          const previous = shown[index - 1];
          const newDay = !previous || dayOf(previous.at) !== dayOf(message.at);
          const continued = !newDay && previous?.sender === message.sender;
          const fresh = intro !== null && hidden + index >= intro.first;
          return (
            <Fragment key={message.messageId}>
              {newDay ? <li className="assistant-day"><span>{dayLabel(message.at)}</span></li> : null}
              <Turn message={message} name={name} continued={continued} fresh={fresh} onChip={choose} disabled={pending} />
            </Fragment>
          );
        })}
        {pending || playing ? (
          <li className="assistant-turn assistant-typing-turn">
            <div className="assistant-gut"><Orb label={name} busy /></div>
            <div className="assistant-body">
              {pending ? <p className="assistant-say soft">Checking your record…</p> : <span className="assistant-dots" aria-label={`${name} is writing`}><i /><i /><i /></span>}
            </div>
          </li>
        ) : null}
      </ol>
      <div ref={end} />

      {conversation ? (
        <div className="assistant-dock">
          {problem ? (
            <p className="assistant-problem" role="alert">
              {problem}
              <button type="button" onClick={load}>Try again</button>
            </p>
          ) : null}
          {playing ? (
            <div className="assistant-chips">
              <button type="button" className="assistant-chip" onClick={skip}>Show all now</button>
            </div>
          ) : (
            <div className="assistant-chips" aria-label="Suggestions">
              {conversation.chips.map((chip, index) => (
                <button
                  key={chip.id + chip.label}
                  type="button"
                  className={"assistant-chip" + (index === 0 && chip.action === "open" ? " primary" : "")}
                  disabled={pending}
                  onClick={() => choose(chip)}
                >
                  {chip.label}
                </button>
              ))}
            </div>
          )}
          <form className="assistant-ask" onSubmit={submit}>
            <label htmlFor="assistant-question" className="sr-only">Ask {name} about your record</label>
            <input
              id="assistant-question"
              value={draft}
              maxLength={500}
              disabled={pending}
              autoComplete="off"
              onChange={(event) => setDraft(event.target.value)}
              placeholder={conversation.freeQuestions ? `Ask ${name} about your record…` : "Free questions are not switched on yet. Use the suggestions above."}
            />
            <button type="submit" className="assistant-send" aria-label="Send" disabled={pending || !draft.trim()}>→</button>
          </form>
        </div>
      ) : problem ? (
        <p className="assistant-problem" role="alert">
          {problem}
          <button type="button" onClick={load}>Try again</button>
        </p>
      ) : null}
    </section>
  );
}

// Messages written for this visit (at or after BriefedAt) are new; -1 when nothing is.
function firstNewIndex(conversation: AssistantConversation): number {
  if (!conversation.briefedAt) return -1;
  const since = new Date(conversation.briefedAt).getTime() - 2;
  return conversation.messages.findIndex((message) => message.sender === "assistant" && new Date(message.at).getTime() >= since);
}

function scrollToTop(element: HTMLElement | null) {
  const scroller = scrollerOf(element);
  if (scroller) scroller.scrollTop = 0;
  else window.scrollTo({ top: 0 });
}

function Orb({ label, busy, me }: { label: string; busy?: boolean; me?: boolean }) {
  return (
    <span className={"assistant-orb" + (me ? " me" : "") + (busy ? " busy" : "")} aria-hidden="true">
      {me ? "You" : label.slice(0, 1)}
    </span>
  );
}

function Turn({ message, name, continued, fresh, onChip, disabled }: { message: AssistantMessage; name: string; continued: boolean; fresh?: boolean; onChip: (chip: AssistantChip) => void; disabled: boolean }) {
  const mine = message.sender === "person";
  if (mine) {
    return (
      <li className="assistant-turn me" data-message={message.messageId}>
        <div className="assistant-body"><p className="assistant-bubble">{message.text}</p></div>
        <div className="assistant-gut">{continued ? null : <Orb label="You" me />}</div>
      </li>
    );
  }

  return (
    <li className={"assistant-turn" + (continued ? " cont" : "") + (fresh ? " fresh" : "")} data-kind={message.kind} data-message={message.messageId}>
      <div className="assistant-gut">{continued ? null : <Orb label={name} />}</div>
      <div className="assistant-body">
        <p className="assistant-say">{message.text}</p>
        {message.card ? <MessageCard card={message.card} /> : null}
        {message.chips.length > 0 ? (
          <div className="assistant-actions">
            {message.chips.map((chip) => (
              <button key={chip.id + chip.label} type="button" className="assistant-link" disabled={disabled} onClick={() => onChip(chip)}>
                {chip.label} →
              </button>
            ))}
          </div>
        ) : null}
        {message.wordedBy !== "template" ? <span className="assistant-note">Worded by a model, checked against your record</span> : null}
      </div>
    </li>
  );
}

function ReadinessStrip({ timeline, onNavigate }: { timeline: AssistantTimelineStrip; onNavigate: (path: string) => void }) {
  const day = timeline.currentDay ?? 0;
  const window = timeline.windowDays ?? 60;
  const pct = Math.min(100, Math.max(0, Number(timeline.percentConsumed ?? 0)));
  const clearedGap = (timeline.expectedCleared ?? 0) - (timeline.clearedCount ?? 0);
  return (
    <div className="assistant-readiness" aria-label="Role readiness window">
      <div className="assistant-readiness-top">
        <span className="assistant-readiness-role">{timeline.roleName}</span>
        <span className="assistant-readiness-day">
          Day {day} of {window} ({pct.toFixed(0)}%)
        </span>
      </div>
      <div className="assistant-readiness-bar" aria-hidden="true">
        <span className="assistant-readiness-fill" style={{ width: `${pct}%` }} />
        {[25, 50, 75].map((tick) => (
          <span key={tick} className="assistant-readiness-tick" style={{ left: `${tick}%` }} />
        ))}
      </div>
      <div className="assistant-readiness-meta">
        <span className={`assistant-pill${clearedGap > 0 ? " warn" : ""}`}>
          {timeline.clearedCount ?? 0} / exp. {timeline.expectedCleared ?? 0} cleared
        </span>
        {(timeline.retakePendingCount ?? 0) > 0 ? (
          <span className="assistant-pill warn">{timeline.retakePendingCount} retake pending</span>
        ) : null}
        {timeline.isOverdue ? <span className="assistant-pill overdue">Overdue</span> : null}
        <button type="button" className="assistant-link" onClick={() => onNavigate("/workspace/home")}>
          Home
        </button>
        <button type="button" className="assistant-link" onClick={() => onNavigate("/workspace/learning-path")}>
          My learning path
        </button>
      </div>
    </div>
  );
}

function MessageCard({ card }: { card: AssistantCard }) {
  const navigate = useNavigate();
  const reviewTopics =
    card.kind === "retake_review"
      ? card.rows.find((row) => row.label === "Review")?.value.split("·").map((t) => t.trim()).filter(Boolean) ?? []
      : [];
  const windowRow = card.kind === "timeline_snapshot" ? card.rows.find((row) => row.label === "Window")?.value : null;
  const windowPct = windowRow?.match(/\(([\d.]+)%\)/)?.[1];

  return (
    <div className="assistant-card" data-card={card.kind}>
      <div className="assistant-card-head">
        <strong>{card.title}</strong>
        {card.link ? (
          <button type="button" className="assistant-link" onClick={() => navigate(card.link!)}>
            {card.linkLabel ?? "Open"} →
          </button>
        ) : null}
      </div>
      {card.kind === "timeline_snapshot" && windowPct ? (
        <div className="assistant-card-bar" aria-hidden="true">
          <span className="assistant-readiness-fill" style={{ width: `${Math.min(100, Number(windowPct))}%` }} />
        </div>
      ) : null}
      <ul>
        {card.rows.map((row, index) => (
          <li key={row.label + row.value} data-tone={row.tone ?? undefined} style={{ "--i": index, "--tick": `${SOURCE_TICK_MS}ms` } as CSSProperties}>
            <span>{row.label}</span>
            <b>{row.value}</b>
          </li>
        ))}
      </ul>
      {card.kind === "retake_review" && reviewTopics.length > 0 ? (
        <div className="assistant-topic-tags">
          {reviewTopics.map((topic) => (
            <span key={topic} className="assistant-topic-tag">
              {topic}
            </span>
          ))}
        </div>
      ) : null}
    </div>
  );
}

// The frame scrolls a different element at desktop and phone widths; find the one that scrolls.
function scrollerOf(element: HTMLElement | null): HTMLElement | null {
  for (let node = element?.parentElement ?? null; node; node = node.parentElement) {
    const overflow = getComputedStyle(node).overflowY;
    if ((overflow === "auto" || overflow === "scroll") && node.scrollHeight > node.clientHeight + 1) return node;
  }
  return null;
}

function dayOf(at: string): string {
  return new Date(at).toDateString();
}

function dayLabel(at: string): string {
  const date = new Date(at);
  const today = new Date();
  const yesterday = new Date();
  yesterday.setDate(today.getDate() - 1);
  if (date.toDateString() === today.toDateString()) return "Today";
  if (date.toDateString() === yesterday.toDateString()) return "Yesterday";
  return date.toLocaleDateString(undefined, { weekday: "long", day: "numeric", month: "long" });
}
