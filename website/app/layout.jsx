import { RootProvider } from "fumadocs-ui/provider/next";
import "./style.css";

export const metadata = {
  title: {
    default: "ScreenOx · Windows capture tools",
    template: "%s · ScreenOx",
  },
  description:
    "Capture Windows apps, individual controls and desktops from PowerShell or an MCP client.",
  icons: { icon: "/ScreenOx/icon.png" },
};
export default function Layout({ children }) {
  return (
    <html lang="en" className="dark" style={{ colorScheme: "dark" }}>
      <body>
        <RootProvider theme={{ enabled: false }} search={{ enabled: false }}>
          {children}
        </RootProvider>
      </body>
    </html>
  );
}
