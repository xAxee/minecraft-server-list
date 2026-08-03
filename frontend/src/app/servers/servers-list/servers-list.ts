import { ChangeDetectorRef, Component, inject, OnInit } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';

import { MotdSegment, parseMinecraftMotd } from '../../shared/minecraft-motd';
import { Server } from '../server.model';
import {
  normalizeServersApiError,
  ServersApiError,
  ServersApiService,
} from '../servers-api.service';

const EMPTY_MOTD = 'Ten serwer nie udostępnia teraz opisu.';

@Component({
  selector: 'app-servers-list',
  imports: [FormsModule, RouterLink],
  templateUrl: './servers-list.html',
  styleUrl: './servers-list.scss',
})
export class ServersList implements OnInit {
  private readonly serversApi = inject(ServersApiService);
  private readonly changeDetector = inject(ChangeDetectorRef);

  protected search = '';
  protected servers: readonly Server[] = [];
  protected isLoading = true;
  protected loadError: ServersApiError | null = null;

  ngOnInit(): void {
    void this.reload();
  }

  protected async reload(): Promise<void> {
    this.isLoading = true;
    this.loadError = null;

    try {
      this.servers = await this.serversApi.getAllServers();
    } catch (error: unknown) {
      this.loadError = normalizeServersApiError(error);
    } finally {
      this.isLoading = false;
      this.changeDetector.markForCheck();
    }
  }

  protected filteredServers(): readonly Server[] {
    const phrase = this.search.trim().toLocaleLowerCase('pl');

    if (!phrase) {
      return this.servers;
    }

    return this.servers.filter((server) => {
      const status = server.currentStatus;
      return [server.name, server.host, status?.motd, status?.versionName]
        .filter((value): value is string => Boolean(value))
        .some((value) => value.toLocaleLowerCase('pl').includes(phrase));
    });
  }

  protected faviconUrl(server: Server): string | null {
    const favicon = server.currentStatus?.favicon;

    if (!favicon) {
      return null;
    }

    return favicon.startsWith('data:') ? favicon : `data:image/png;base64,${favicon}`;
  }

  protected motd(server: Server): readonly MotdSegment[] {
    return parseMinecraftMotd(server.currentStatus?.motd, EMPTY_MOTD);
  }

  protected playersOnline(server: Server): number {
    return server.currentStatus?.playersOnline ?? 0;
  }

  protected playersMax(server: Server): string {
    return server.currentStatus?.playersMax?.toLocaleString('pl-PL') ?? '—';
  }
}
