export async function retryLeadAdmission(
  send: () => Promise<Response>,
  onWait: (seconds: number) => void,
  pause = (milliseconds: number) => new Promise<void>(resolve => setTimeout(resolve, milliseconds)),
  random = Math.random,
): Promise<Response> {
  for (let attempt = 0; ; attempt++) {
    const response = await send();
    if (response.status !== 503 || attempt >= 2) return response;

    const guidance = response.headers.get("Retry-After");
    const seconds = guidance !== null && /^\d+$/.test(guidance)
      ? Number(guidance) : guidance ? (Date.parse(guidance) - Date.now()) / 1000 : 0;
    const delay = Math.max(Number.isFinite(seconds) ? seconds * 1000 : 0, 1000 * 2 ** attempt)
      + Math.floor(random() * 400);
    if (delay > 10000) return response;
    await response.body?.cancel();
    onWait(Math.ceil(delay / 1000));
    await pause(delay);
  }
}
