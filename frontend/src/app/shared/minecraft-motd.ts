export interface MotdSegment {
  readonly text: string;
  readonly color: string | null;
}

const MINECRAFT_COLORS: Readonly<Record<string, string>> = {
  '0': '#000000',
  '1': '#0000aa',
  '2': '#00aa00',
  '3': '#00aaaa',
  '4': '#aa0000',
  '5': '#aa00aa',
  '6': '#ffaa00',
  '7': '#aaaaaa',
  '8': '#555555',
  '9': '#5555ff',
  a: '#55ff55',
  b: '#55ffff',
  c: '#ff5555',
  d: '#ff55ff',
  e: '#ffff55',
  f: '#ffffff',
};

const FORMATTING_CODE = /§([0-9a-fk-or])/gi;

export function parseMinecraftMotd(
  value: string | null | undefined,
  emptyText: string,
): readonly MotdSegment[] {
  const motd = value
    ?.replace(/\r\n?/g, '\n')
    .replace(/[^\S\n]+/g, ' ')
    .trim();

  if (!motd) {
    return [{ text: emptyText, color: null }];
  }

  const segments: MotdSegment[] = [];
  let color: string | null = null;
  let textStart = 0;

  for (const match of motd.matchAll(FORMATTING_CODE)) {
    if (match.index > textStart) {
      segments.push({ text: motd.slice(textStart, match.index), color });
    }

    const code = match[1].toLowerCase();

    if (code === 'r') {
      color = null;
    } else if (MINECRAFT_COLORS[code]) {
      color = MINECRAFT_COLORS[code];
    }

    textStart = match.index + match[0].length;
  }

  if (textStart < motd.length) {
    segments.push({ text: motd.slice(textStart), color });
  }

  return segments.length > 0 ? segments : [{ text: emptyText, color: null }];
}
