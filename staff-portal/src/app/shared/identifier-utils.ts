export function compactIdentifier(value: string): string {
  return value.length > 20
    ? `${value.slice(0, 8)}…${value.slice(-4)}`
    : value;
}
