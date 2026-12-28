import { copyFileSync, mkdirSync } from "node:fs";
mkdirSync("public", { recursive: true });
for (const file of ["screenox.webp", "icon.png"])
  copyFileSync("../assets/" + file, "public/" + file);
export default {
  output: "export",
  basePath: "/ScreenOx",
  trailingSlash: true,
  devIndicators: false,
};
