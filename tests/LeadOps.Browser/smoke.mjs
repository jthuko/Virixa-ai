import { spawn } from "node:child_process";
import { mkdir, mkdtemp, realpath, rm, writeFile } from "node:fs/promises";
import { tmpdir } from "node:os";
import { basename, dirname, join } from "node:path";
import { setTimeout as delay } from "node:timers/promises";

const input = [];
for await (const chunk of process.stdin) input.push(chunk);
const { browser, origin, email, password, captureDirectory } = JSON.parse(Buffer.concat(input).toString("utf8"));
const profile = await mkdtemp(join(tmpdir(), "virixa-browser-"));
const chrome = spawn(browser, [
  "--headless=new", "--remote-debugging-port=0", "--no-first-run",
  "--disable-sync", "--no-default-browser-check", "--user-data-dir=" + profile, "about:blank",
], { windowsHide: true, stdio: ["ignore", "ignore", "pipe"] });

async function waitFor(predicate, label) {
  const deadline = Date.now() + 30000;
  while (Date.now() < deadline) {
    const result = await predicate();
    if (result) return result;
    await delay(160);
  }
  throw new Error(label + " timed out");
}

const opened = new Promise((resolve, reject) => {
  let log = "";
  chrome.stderr.setEncoding("utf8").on("data", (data) => {
    log += data;
    const match = log.match(/DevTools listening on ws:\/\/127\.0\.0\.1:(\d+)/);
    if (match) resolve(Number(match[1]));
  });
  chrome.once("error", reject);
  chrome.once("exit", (code) => reject(new Error("Browser exited with status " + code)));
});

async function verify(port, width, mobile) {
  const target = await fetch("http://127.0.0.1:" + port + "/json/new?about:blank", { method: "PUT" }).then(response => response.json());
  const socket = new WebSocket(target.webSocketDebuggerUrl);
  await new Promise((resolve, reject) => {
    socket.addEventListener("open", resolve, { once: true });
    socket.addEventListener("error", reject, { once: true });
  });
  let id = 0;
  const pending = new Map();
  socket.addEventListener("message", ({ data }) => {
    const response = JSON.parse(data);
    const command = pending.get(response.id);
    if (!command) return;
    pending.delete(response.id);
    if (response.error) command.reject(new Error(response.error.message));
    else command.resolve(response.result);
  });
  function call(method, params = {}) {
    return new Promise((resolve, reject) => {
      const current = ++id;
      pending.set(current, { resolve, reject });
      socket.send(JSON.stringify({ id: current, method, params }));
    });
  }
  async function evaluate(expression) {
    const result = await call("Runtime.evaluate", { expression, returnByValue: true, awaitPromise: true });
    if (result.exceptionDetails) throw new Error("Browser evaluation failed");
    return result.result.value;
  }
  try {
    await call("Network.enable");
    await call("Network.clearBrowserCookies");
    await call("Emulation.setDeviceMetricsOverride", { width, height: mobile ? 844 : 1000, mobile, deviceScaleFactor: 1 });
    await call("Page.navigate", { url: origin + "/" });
    await waitFor(() => evaluate("document.body.innerText.includes('Automate your business.')"), "Public landing page");
    if (!await evaluate("document.documentElement.scrollWidth <= window.innerWidth + 1")) throw new Error("Public page exceeds viewport");
    await call("Page.navigate", { url: origin + "/login" });
    await waitFor(() => evaluate("!!document.querySelector('input[type=password]')"), "Sign-in form");
    await evaluate("(" + ((user, pass) => {
      const assign = (selector, value) => {
        const input = document.querySelector(selector);
        Object.getOwnPropertyDescriptor(HTMLInputElement.prototype, "value").set.call(input, value);
        input.dispatchEvent(new Event("input", { bubbles: true }));
      };
      assign("input[type=email]", user);
      assign("input[type=password]", pass);
      document.querySelector("input[type=password]").form.requestSubmit();
      return true;
    }).toString() + ")(" + JSON.stringify(email) + "," + JSON.stringify(password) + ")");
    await waitFor(() => evaluate("document.body.innerText.includes('Sign out') && document.body.innerText.includes('Summit Business Solutions')"), "Authenticated Summit workspace");

    for (const [route, content] of [
      ["/dashboard", "Active workflows"], ["/onboarding", "Choose an objective"], ["/workflows", "UAT / Human approval"], ["/leads", "Synthetic inquiry"],
      ["/executions", "manual"], ["/approvals", "Pending"], ["/usage", "AI credits available"], ["/schedules", "New daily schedule"],
      ["/integrations", "Private n8n"], ["/notifications", "unread"], ["/billing", "Billing period ends"], ["/settings", "Save settings"],
    ]) {
      await evaluate("document.querySelector('nav a[href=" + JSON.stringify(route) + "]').click()");
      await waitFor(() => evaluate("location.pathname === " + JSON.stringify(route) + " && document.body.innerText.includes(" + JSON.stringify(content) + ")"), route);
      const fits = await evaluate("document.documentElement.scrollWidth <= window.innerWidth + 1");
      if (!fits) throw new Error(route + " exceeds the " + width + "px viewport");
      if (captureDirectory && route === "/dashboard") {
        await mkdir(captureDirectory, { recursive: true });
        const capture = await call("Page.captureScreenshot", { format: "png", captureBeyondViewport: false });
        await writeFile(join(captureDirectory, "phase-7-overview-" + width + ".png"), Buffer.from(capture.data, "base64"));
      }
    }
    await call("Input.dispatchKeyEvent", { type: "keyDown", key: "Tab", code: "Tab", windowsVirtualKeyCode: 9 });
    await call("Input.dispatchKeyEvent", { type: "keyUp", key: "Tab", code: "Tab", windowsVirtualKeyCode: 9 });
    if (!await evaluate("document.activeElement?.matches(':focus-visible') && getComputedStyle(document.activeElement).outlineStyle !== 'none'"))
      throw new Error("Keyboard focus indicator was not visible");
    await evaluate("Array.from(document.querySelectorAll('button')).find(b => b.textContent.trim() === 'Sign out').click()");
    await waitFor(() => evaluate("location.pathname === '/login'"), "Sign out");
    console.log("Authenticated Chrome journey passed at " + width + "px");
  } finally {
    socket.close();
  }
}

try {
  const port = await Promise.race([opened, delay(15000, 0, { ref: false })]);
  if (!port) throw new Error("Chrome debugging endpoint did not start");
  await verify(port, 1440, false);
  await verify(port, 390, true);
} finally {
  const exited = new Promise(resolve => chrome.once("exit", resolve));
  if (chrome.exitCode === null && chrome.kill()) await Promise.race([exited, delay(5000)]);
  const resolvedProfile = await realpath(profile);
  const resolvedTemp = await realpath(tmpdir());
  if (dirname(resolvedProfile).toLowerCase() !== resolvedTemp.toLowerCase() || !basename(resolvedProfile).startsWith("virixa-browser-")) {
    throw new Error("Unexpected temporary Chrome profile path");
  }
  await rm(resolvedProfile, { recursive: true, force: true, maxRetries: 6, retryDelay: 200 });
}

