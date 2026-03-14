export function formatChatTime(iso: string | null) {
  if (!iso) {
    return "";
  }

  const date = new Date(iso);
  const now = new Date();
  const sameDay =
    date.getDate() === now.getDate() &&
    date.getMonth() === now.getMonth() &&
    date.getFullYear() === now.getFullYear();

  if (sameDay) {
    return new Intl.DateTimeFormat("ru-RU", {
      hour: "2-digit",
      minute: "2-digit",
    }).format(date);
  }

  return new Intl.DateTimeFormat("ru-RU", {
    day: "2-digit",
    month: "2-digit",
  }).format(date);
}

export function formatLastSeen(iso: string | null | undefined, isOnline: boolean) {
  if (isOnline) {
    return "online";
  }
  if (!iso) {
    return "offline";
  }

  const date = new Date(iso);
  return `last seen ${new Intl.DateTimeFormat("en-US", {
    day: "2-digit",
    month: "short",
    hour: "2-digit",
    minute: "2-digit",
  }).format(date)}`;
}
