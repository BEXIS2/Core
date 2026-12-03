export function formatDateTime(isoString: string) {
  if (!isoString) return '';

  const date = new Date(isoString);

  // Check if date is valid
  if (isNaN(date.getTime())) return '';

  return new Intl.DateTimeFormat(undefined, {
    year: 'numeric',
    month: 'short',
    day: 'numeric',
    hour: 'numeric',
    minute: '2-digit',
    // hour12: false // Uncomment if you prefer a strict 24-hour format
  }).format(date);
}