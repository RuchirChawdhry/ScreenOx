import fs from "node:fs";
export const repo = "https://github.com/RuchirChawdhry/ScreenOx";
const sections = {
  "Get started": ["wiki/Home", "docs/cli-reference", "docs/mcp"],
  Recipes: [
    "wiki/Windows",
    "wiki/Controls",
    "wiki/Displays",
    "wiki/Manifests",
    "wiki/Batch",
    "wiki/Agents",
    "docs/examples",
  ],
  "Under the hood": [
    "docs/output",
    "docs/architecture",
    "docs/troubleshooting",
  ],
};
const labels = [
  "Quick start",
  "CLI reference",
  "MCP setup",
  "Windows",
  "UI controls",
  "Displays & taskbars",
  "Manifest to CSV",
  "Batch capture",
  "Agent workflows",
  "PowerShell snippets",
  "Output settings",
  "Capture internals",
  "Troubleshooting",
];
export const pages = Object.values(sections)
  .flat()
  .map((file, i) => {
    const slug = file.split("/")[1].toLowerCase();
    const text = fs.readFileSync("../" + file + ".md", "utf8");
    return {
      file,
      slug,
      name: labels[i],
      url: "/docs/" + slug + "/",
      title: text.match(/^# (.+)/m)[1],
      body: text.replace(/^[\s\S]*?^# .+$/m, ""),
    };
  });
export const tree = {
  name: "ScreenOx",
  children: Object.entries(sections).flatMap(([name, files]) => [
    { type: "separator", name },
    ...pages
      .filter((p) => files.includes(p.file))
      .map(({ name, url }) => ({ type: "page", name, url })),
  ]),
};
export function resolve(href) {
  const [path, hash] = href.split("#");
  if (!path) return href;
  const page = pages.find(
    (p) =>
      path === repo + "/wiki/" + p.file.split("/")[1] ||
      path === repo + "/blob/main/" + p.file + ".md" ||
      path === p.slug + ".md",
  );
  if (page) return "/ScreenOx" + page.url + (hash ? "#" + hash : "");
  return path.startsWith("../")
    ? repo + "/blob/main/" + href.slice(3)
    : path.startsWith("http")
      ? href
      : repo + "/blob/main/docs/" + href;
}
