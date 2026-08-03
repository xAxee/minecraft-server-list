import { HttpClient, HttpErrorResponse } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { firstValueFrom, Observable } from 'rxjs';

import { environment } from '../../environments/environment';
import { getProblemMessage, isProblemDetails } from './problem-details';
import { Server, ServerCreate } from './server.model';

export class ServersApiError extends Error {
  constructor(
    message: string,
    readonly fieldErrors: Readonly<Record<string, readonly string[]>> = {},
  ) {
    super(message);
    this.name = 'ServersApiError';
  }
}

export function normalizeServersApiError(
  error: unknown,
  fallbackMessage = 'Wystąpił nieoczekiwany błąd. Spróbuj ponownie.',
): ServersApiError {
  if (error instanceof ServersApiError) {
    return error;
  }

  if (!(error instanceof HttpErrorResponse)) {
    return new ServersApiError(fallbackMessage);
  }

  if (error.status === 0) {
    return new ServersApiError(
      'Nie udało się połączyć z API. Sprawdź, czy backend jest uruchomiony.',
    );
  }

  if (isProblemDetails(error.error)) {
    return new ServersApiError(
      getProblemMessage(error.error, fallbackMessage),
      error.error.errors ?? {},
    );
  }

  return new ServersApiError(fallbackMessage);
}

@Injectable({ providedIn: 'root' })
export class ServersApiService {
  private readonly http = inject(HttpClient);
  private readonly endpoint = `${environment.apiBaseUrl}/servers`;

  getAllServers(): Promise<Server[]> {
    return this.request(
      this.http.get<Server[]>(this.endpoint),
      'Nie udało się pobrać listy serwerów. Spróbuj ponownie.',
    );
  }

  createServer(request: ServerCreate): Promise<Server> {
    return this.request(
      this.http.post<Server>(this.endpoint, request),
      'Nie udało się dodać serwera. Spróbuj ponownie.',
    );
  }

  private async request<T>(request: Observable<T>, fallbackMessage: string): Promise<T> {
    try {
      return await firstValueFrom(request);
    } catch (error: unknown) {
      throw normalizeServersApiError(error, fallbackMessage);
    }
  }
}
