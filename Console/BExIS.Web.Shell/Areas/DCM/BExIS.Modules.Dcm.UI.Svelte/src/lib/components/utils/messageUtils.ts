export const maxMessageLines = 10;

// Cut a message after a given number of lines.
// Used for very long messages (e.g. error messages returned during upload/import).
export function cutMessage(message: string, maxLines: number = maxMessageLines): string {
	if (message == null || message === '') return '';

	const text = String(message);
	const lines = text.split(/\r?\n/);

	if (lines.length <= maxLines) return text;

	return lines.slice(0, maxLines).join('\n') + `\n... (${lines.length - maxLines} more lines)`;
}
