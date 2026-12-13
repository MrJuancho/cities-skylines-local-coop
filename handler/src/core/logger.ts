import type { PlayerRole } from "./types";

export interface StructuredLogEntry {
  readonly timestamp: string;
  readonly component: "NucleusHandler" | "CoopBridge";
  readonly instance: "P1" | "P2";
  readonly role: PlayerRole;
  readonly session: string;
  readonly port: number;
  readonly state: string;
  readonly event: string;
  readonly errorCode?: string;
  readonly detail?: string;
}

function escapeQuotedValue(value: string): string {
  return value.replace(/\\/g, "\\\\").replace(/"/g, '\\"');
}

export function formatStructuredLog(entry: StructuredLogEntry): string {
  const parts: string[] = [
    `[${entry.timestamp}]`,
    `[${entry.component}]`,
    `instance=${entry.instance}`,
    `role=${entry.role}`,
    `session=${entry.session}`,
    `port=${entry.port}`,
    `state=${entry.state}`,
    `event=${entry.event}`,
  ];

  if (entry.errorCode !== undefined && entry.errorCode.length > 0) {
    parts.push(`errorCode=${entry.errorCode}`);
  }

  if (entry.detail !== undefined && entry.detail.length > 0) {
    parts.push(`detail="${escapeQuotedValue(entry.detail)}"`);
  }

  return parts.join(" ");
}
