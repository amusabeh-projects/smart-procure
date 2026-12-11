/** Reads the emails the API sent, from Mailpit (http://localhost:8025 by default). */
const MAILPIT = process.env['MAILPIT_URL'] ?? 'http://localhost:8025';

interface MessageSummary {
  ID: string;
  Created: string;
}

/** Waits for an email to this address whose text contains `path` and returns that link (the outbox sends within seconds). */
export async function linkFromEmail(to: string, path: string, timeoutMs = 60_000): Promise<string> {
  const deadline = Date.now() + timeoutMs;
  while (Date.now() < deadline) {
    const search = await fetch(`${MAILPIT}/api/v1/search?query=${encodeURIComponent(`to:"${to}"`)}`);
    if (search.ok) {
      const { messages } = (await search.json()) as { messages: MessageSummary[] };
      const newestFirst = [...(messages ?? [])].sort((a, b) => b.Created.localeCompare(a.Created));
      for (const summary of newestFirst) {
        const message = (await (await fetch(`${MAILPIT}/api/v1/message/${summary.ID}`)).json()) as { Text: string };
        const match = message.Text.match(new RegExp(`(https?://\\S+/${path}\\?token=\\S+)`));
        if (match) return match[1];
      }
    }
    await new Promise((resolve) => setTimeout(resolve, 1_000));
  }
  throw new Error(`No email with a /${path} link reached ${to} within ${timeoutMs / 1000} s`);
}
