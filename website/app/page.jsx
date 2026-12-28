import Link from "next/link";
import { ArrowUpRight, ArrowRight, Scan, Terminal, Boxes } from "lucide-react";
import { repo, pages } from "./content";
import { Code, Finder } from "./widgets";
import Studio from "./studio";

export default function Home() {
  return (
    <main className="landing">
      <nav>
        <Link href="/" className="brand">
          <img src="/ScreenOx/icon.png" width="42" alt="" />
          ScreenOx
        </Link>
        <Finder index={pages} />
        <Link href="/docs/home/">Docs</Link>
        <a href={repo}>
          GitHub <ArrowUpRight size={15} />
        </a>
      </nav>
      <section className="hero">
        <div>
          <small>WINDOWS &nbsp; / &nbsp; CLI + MCP</small>
          <h1>
            Capture Windows.
            <br />
            <em>Down to a button.</em>
          </h1>
          <p>
            Save a window, its controls and the UI tree in one pass. Keep your
            editor in front while ScreenOx captures the app behind it.
          </p>
          <div className="actions">
            <Link href="/docs/home/">
              Get started <ArrowRight size={17} />
            </Link>
            <Link href="/docs/cli-reference/">CLI reference</Link>
          </div>
          <Code>dotnet tool install --global ScreenOx</Code>
        </div>
        <Studio />
      </section>
      <section className="routes">
        {[
          [
            Scan,
            "UI controls",
            "Extract individual buttons and labels.",
            "controls",
          ],
          [
            Terminal,
            "PowerShell recipes",
            "Capture a batch and check each result.",
            "batch",
          ],
          [Boxes, "MCP setup", "Connect your agent to a Windows app.", "mcp"],
        ].map(([Icon, title, desc, slug]) => (
          <Link key={slug} href={"/docs/" + slug + "/"}>
            <Icon />
            <b>{title}</b>
            <ArrowUpRight size={17} />
            <span>{desc}</span>
          </Link>
        ))}
      </section>
      <footer>
        ScreenOx · MIT{" "}
        <a href="https://www.nuget.org/packages/ScreenOx">NuGet ↗</a>
        <a href={repo + "/wiki"}>Wiki ↗</a>
      </footer>
    </main>
  );
}
