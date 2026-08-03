export interface Server {
  id: string;
  name: string;
  slug: string;
  host: string;
  port: number;
  isActive: boolean;
  createdAt: string;
  nextCheckAt: string;
  currentStatus: ServerCurrentStatus | null;
}

export interface ServerCurrentStatus {
  isOnline: boolean;
  playersOnline: number | null;
  playersMax: number | null;
  latencyMs: number | null;
  versionName: string | null;
  protocolVersion: number | null;
  motd: string | null;
  favicon: string | null;
  lastCheckedAt: string;
  lastSuccessfulCheckAt: string | null;
  consecutiveFailures: number;
}

export interface ServerCreate {
  host: string;
  port: number;
}
