"use client";
import { useState, useRef, useEffect } from "react";
import { Copy, Check, Search } from "lucide-react";
import Link from "next/link";
export function Code({ children }) {
  const ref = useRef(null);
  const [status, set] = useState("");
  async function copy() {
    try {
      await navigator.clipboard.writeText(ref.current.innerText.trimEnd());
      set("Copied");
    } catch {
      set("Select text to copy");
    }
    setTimeout(() => set(""), 1800);
  }
  return (
    <div className="snippet">
      <pre ref={ref}>{children}</pre>
      <button aria-label="Copy command" onClick={copy}>
        {status === "Copied" ? (
          <Check size={16} />
        ) : (
          status || <Copy size={16} />
        )}
      </button>
    </div>
  );
}
export function Finder({ index }) {
  const ref = useRef(null);
  const [q, set] = useState("");
  useEffect(() => {
    function handle(e) {
      if ((e.ctrlKey || e.metaKey) && e.key === "k") {
        e.preventDefault();
        ref.current.showModal();
      }
    }
    document.addEventListener("keydown", handle);
    return () => document.removeEventListener("keydown", handle);
  }, []);
  const matches = index.filter((p) =>
    [p.name, p.title, p.body]
      .join(" ")
      .toLowerCase()
      .includes(q.toLowerCase().trim()),
  );
  return (
    <>
      <button className="finder" onClick={() => ref.current.showModal()}>
        <Search size={16} />
        Search <kbd>⌘ / Ctrl K</kbd>
      </button>
      <dialog aria-label="Search documentation" ref={ref}>
        <div>
          <input
            autoFocus
            placeholder="Search commands and guides…"
            value={q}
            onChange={(e) => set(e.target.value)}
          />
          <button onClick={() => ref.current.close()}>Esc</button>
        </div>
        {matches.map((p) => (
          <Link key={p.url} href={p.url} onClick={() => ref.current.close()}>
            {p.name} →
          </Link>
        ))}
        {!matches.length && <p>No matches. Try “window” or “monitor”.</p>}
      </dialog>
    </>
  );
}
