"use client";
import { useState } from "react";
import { Code } from "./widgets";
export default function Studio() {
  const [mode, set] = useState(0);
  return (
    <section
      aria-label="Illustrated capture examples"
      className={"studio m" + mode}
    >
      <div className="choices">
        {["Window", "Controls", "Tree"].map((n, i) => (
          <button key={n} aria-pressed={mode === i} onClick={() => set(i)}>
            {n}
          </button>
        ))}
      </div>
      <div className="stage">
        {mode === 2 ? (
          <pre>
            {
              "Calculator\n ├─ Display     42\n ├─ Button      Seven\n ├─ Button      Eight\n └─ Button      Nine"
            }
          </pre>
        ) : (
          <div className="calc" aria-hidden="true">
            <div>
              Calculator <span>–　 □　 ×</span>
            </div>
            <strong>42</strong>
            <div className="keys">
              {Array.from("789÷456×123−±0.=").map((n) => (
                <i key={n}>{n}</i>
              ))}
            </div>
          </div>
        )}
        <label>{["window.png", "elements/", "UI tree"][mode]}</label>
      </div>
      <Code>
        {
          [
            "screenox capture window Calculator",
            "screenox capture elements Calculator",
            "screenox tree Calculator",
          ][mode]
        }
      </Code>
    </section>
  );
}
