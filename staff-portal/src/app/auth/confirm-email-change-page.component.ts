import { Component, OnInit, inject, signal } from '@angular/core';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { AuthService } from './auth.service';

@Component({
  selector: 'app-confirm-email-change-page',
  imports: [RouterLink],
  template: `
    <main class="mx-auto grid min-h-screen max-w-lg content-center gap-4 px-5">
      <p class="m-0 text-xs font-semibold uppercase tracking-[.14em] text-primary">Account verification</p>
      <h1 class="m-0 text-3xl font-semibold">Confirm your email</h1>
      @if (message(); as status) {
        <p class="m-0 rounded-xl border border-border bg-surface px-4 py-3 text-sm" role="status">{{ status }}</p>
      } @else {
        <p class="m-0 text-sm text-muted">Verifying the email change…</p>
      }
      @if (complete()) {
        <a routerLink="/login" class="justify-self-start rounded-xl bg-primary px-4 py-2.5 text-sm font-semibold text-primary-foreground">Sign in</a>
      }
    </main>
  `,
})
export class ConfirmEmailChangePageComponent implements OnInit {
  private readonly route = inject(ActivatedRoute);
  private readonly auth = inject(AuthService);
  protected readonly message = signal<string | null>(null);
  protected readonly complete = signal(false);

  ngOnInit(): void {
    const query = this.route.snapshot.queryParamMap;
    const userId = query.get('userId');
    const email = query.get('email');
    const token = query.get('token');
    if (!userId || !email || !token) {
      this.message.set('This email verification link is incomplete or invalid.');
      return;
    }

    this.auth.confirmEmailChange(userId, email, token).subscribe({
      next: () => {
        this.auth.clearSession();
        this.complete.set(true);
        this.message.set('Your email address has been updated. Sign in with your new email address.');
      },
      error: () => {
        this.message.set('This email verification link is invalid or expired. Request a new email change from your profile.');
      },
    });
  }
}
