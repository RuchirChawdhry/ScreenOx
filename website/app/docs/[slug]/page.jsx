import { DocsLayout } from "fumadocs-ui/layouts/glass";
import { DocsPage, DocsBody, DocsTitle } from "fumadocs-ui/layouts/glass/page";
import Markdown from "react-markdown";
import gfm from "remark-gfm";
import { notFound } from "next/navigation";
import { pages, tree, resolve, repo } from "../../content";
import { Code, Finder } from "../../widgets";
import { codeToHtml } from "shiki";

export const generateStaticParams = () => pages.map(({ slug }) => ({ slug }));
async function find(params) {
  const { slug } = await params;
  return pages.find((p) => p.slug === slug) ?? notFound();
}
export async function generateMetadata({ params }) {
  return { title: (await find(params)).name };
}
async function HighlightedCode({ code, language }) {
  const html = await codeToHtml(code, {
    lang: language,
    theme: "github-dark-default",
  });
  return <Code language={language} html={html} />;
}
const id = (s) =>
  String(s)
    .toLowerCase()
    .replace(/[^a-z0-9 -]/g, "")
    .replaceAll(" ", "-");
export default async function Guide({ params }) {
  const page = await find(params);
  const toc = Array.from(page.body.matchAll(/^## (.+)$/gm), ([, title]) => ({
    title,
    url: "#" + id(title),
    depth: 2,
  }));
  return (
    <DocsLayout
      tree={tree}
      nav={{
        title: (
          <>
            <img width="30" src="/ScreenOx/icon.png" alt="" /> ScreenOx
          </>
        ),
        url: "/",
      }}
      themeSwitch={{ enabled: false }}
      searchToggle={{ enabled: false }}
      links={[
        { type: "custom", children: <Finder index={pages} /> },
        { text: "GitHub", url: repo },
      ]}
    >
      <DocsPage toc={toc}>
        <DocsTitle>{page.title}</DocsTitle>
        <DocsBody>
          <Markdown
            remarkPlugins={[gfm]}
            components={{
              h2: ({ children }) => <h2 id={id(children)}>{children}</h2>,
              code: ({ children, className }) => {
                const match = /language-([\w+-]+)/.exec(className ?? "");
                if (!match)
                  return <code className={className}>{children}</code>;
                return (
                  <HighlightedCode
                    language={match[1]}
                    code={String(children).replace(/\n$/, "")}
                  />
                );
              },
              table: ({ children }) => (
                <div style={{ overflowX: "auto" }}>
                  <table>{children}</table>
                </div>
              ),
              a: ({ href, children }) => <a href={resolve(href)}>{children}</a>,
            }}
          >
            {page.body}
          </Markdown>
        </DocsBody>
      </DocsPage>
    </DocsLayout>
  );
}
