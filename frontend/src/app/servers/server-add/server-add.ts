import { ChangeDetectorRef, Component, inject } from '@angular/core';
import { FormControl, FormGroup, ReactiveFormsModule, Validators } from '@angular/forms';
import { Router, RouterLink } from '@angular/router';

import { normalizeServersApiError, ServersApiService } from '../servers-api.service';

@Component({
  selector: 'app-server-add',
  imports: [ReactiveFormsModule, RouterLink],
  templateUrl: './server-add.html',
  styleUrl: './server-add.scss',
})
export class ServerAdd {
  private readonly serversApi = inject(ServersApiService);
  private readonly router = inject(Router);
  private readonly changeDetector = inject(ChangeDetectorRef);

  protected isSubmitting = false;
  protected submitError: string | null = null;
  protected readonly form = new FormGroup({
    host: new FormControl('', {
      nonNullable: true,
      validators: [Validators.required, Validators.maxLength(255)],
    }),
    port: new FormControl(25565, {
      nonNullable: true,
      validators: [Validators.required, Validators.min(1), Validators.max(65535)],
    }),
  });

  protected async submit(): Promise<void> {
    if (this.isSubmitting) {
      return;
    }

    this.submitError = null;

    if (this.form.invalid) {
      this.form.markAllAsTouched();
      return;
    }

    this.isSubmitting = true;

    try {
      await this.serversApi.createServer(this.form.getRawValue());
    } catch (error: unknown) {
      const apiError = normalizeServersApiError(error);
      this.submitError = apiError.message;
      this.applyFieldErrors(apiError.fieldErrors);
      return;
    } finally {
      this.isSubmitting = false;
      this.changeDetector.markForCheck();
    }

    await this.router.navigate(['/servers']);
  }

  protected hostError(): string | null {
    const control = this.form.controls.host;
    const apiError = control.getError('api');

    if (typeof apiError === 'string') {
      return apiError;
    }

    if (!control.touched) {
      return null;
    }

    if (control.hasError('required')) {
      return 'Podaj adres serwera.';
    }

    if (control.hasError('maxlength')) {
      return 'Adres może mieć maksymalnie 255 znaków.';
    }

    return null;
  }

  protected portError(): string | null {
    const control = this.form.controls.port;
    const apiError = control.getError('api');

    if (typeof apiError === 'string') {
      return apiError;
    }

    if (!control.touched) {
      return null;
    }

    if (control.hasError('required')) {
      return 'Podaj port serwera.';
    }

    if (control.hasError('min') || control.hasError('max')) {
      return 'Port musi być liczbą od 1 do 65535.';
    }

    return null;
  }

  private applyFieldErrors(fieldErrors: Readonly<Record<string, readonly string[]>>): void {
    for (const [field, messages] of Object.entries(fieldErrors)) {
      const control = this.form.get(field.toLowerCase());
      const message = messages[0];

      if (control && message) {
        control.setErrors({ ...control.errors, api: message });
        control.markAsTouched();
      }
    }
  }
}
