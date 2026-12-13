// Move a window between komorebi workspaces by rewriting komorebi's state and
// pushing it back over its Unix socket (ApplyState). No focus change, so the
// visible workspace never switches. Usage: node komorebi-move-window.js <hwnd> <fromWs> <toWs>
"use strict";
const { execFileSync } = require("node:child_process");
const path = "C:\\Users\\Asus\\AppData\\Local\\komorebi\\komorebi.sock";
const fs = require("node:fs");
const os = require("node:os");
const komorebic = process.env.KOMOREBIC ||
  (fs.existsSync("C:\\Program Files\\komorebi\\bin\\komorebic.exe")
    ? "C:\\Program Files\\komorebi\\bin\\komorebic.exe"
    : "komorebic");

const hwnd = Number(process.argv[2]);
const fromWs = Number(process.argv[3]);
const toWs = Number(process.argv[4]);
if (!Number.isFinite(hwnd) || !Number.isInteger(fromWs) || !Number.isInteger(toWs)) {
  console.error("usage: komorebi-move-window.js <hwnd> <fromWs> <toWs>");
  process.exit(2);
}

const state = JSON.parse(execFileSync(komorebic, ["state"], { encoding: "utf8", maxBuffer: 64 * 1024 * 1024 }));
const mon = (state.monitors && state.monitors.elements) || [];
let moved = false;
for (const m of mon) {
  const wss = m.workspaces && m.workspaces.elements;
  if (!wss || !wss[fromWs] || !wss[toWs]) continue;
  const srcContainers = (wss[fromWs].containers && wss[fromWs].containers.elements) || [];
  for (let ci = 0; ci < srcContainers.length && !moved; ci++) {
    const cont = srcContainers[ci];
    const wins = (cont.windows && cont.windows.elements) || [];
    const wi = wins.findIndex((w) => w.hwnd === hwnd);
    if (wi < 0) continue;
    const [win] = wins.splice(wi, 1);
    const rest = wins.length - (cont.windows.focused > wi ? 1 : 0);
    cont.windows.focused = Math.max(0, Math.min(cont.windows.focused, rest - 1));
    if (wins.length === 0) {
      srcContainers.splice(ci, 1);
      if (wss[fromWs].containers && typeof wss[fromWs].containers.focused === "number") {
        const f = wss[fromWs].containers.focused;
        wss[fromWs].containers.focused = f > ci ? f - 1 : Math.max(0, Math.min(f, srcContainers.length - 1));
      }
    }
    const dst = wss[toWs];
    if (!dst.containers) dst.containers = { elements: [], focused: 0 };
    if (!dst.containers.elements) dst.containers.elements = [];
    dst.containers.elements.push({ ...cont, windows: { elements: [win], focused: 0 } });
    moved = true;
  }
}
if (!moved) {
  console.error(`window ${hwnd} not found on ws ${fromWs}`);
  process.exit(1);
}

const msg = JSON.stringify({ type: "ApplyState", content: state }) + "\n";
// Node's AF_UNIX on this Windows build fails with EACCES; .NET in pwsh
// connects fine, so the socket write is delegated to a one-shot pwsh.
const tmp = os.tmpdir() + "\\komorebi-apply-" + process.pid + ".json";
fs.writeFileSync(tmp, msg);
try {
  execFileSync("pwsh", ["-NoProfile", "-NonInteractive", "-Command",
    `$b=[IO.File]::ReadAllBytes('${tmp}');` +
    `$c=[Net.Sockets.Socket]::new([Net.Sockets.AddressFamily]::Unix,[Net.Sockets.SocketType]::Stream,[Net.Sockets.ProtocolType]::Unspecified);` +
    `$c.Connect([Net.Sockets.UnixDomainSocketEndPoint]::new('${path}'));` +
    `$c.Send($b);$c.Shutdown([Net.Sockets.SocketShutdown]::Both);$c.Dispose()`],
    { stdio: "inherit", timeout: 10000 });
} finally {
  try { fs.unlinkSync(tmp); } catch {}
}
console.log(`moved ${hwnd} ws ${fromWs} -> ${toWs}`);
