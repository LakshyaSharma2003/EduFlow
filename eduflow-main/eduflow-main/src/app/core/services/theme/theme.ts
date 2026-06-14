import { Injectable, signal } from '@angular/core';

@Injectable({ providedIn: 'root' })
export class ThemeService {
  private readonly KEY = 'eduflow_theme';
  isDark = signal<boolean>(this.getSaved());

  toggle(): void {
    const next = !this.isDark();
    this.isDark.set(next);
    localStorage.setItem(this.KEY, next ? 'dark' : 'light');
    document.documentElement.setAttribute('data-theme', next ? 'dark' : 'light');
  }

  init(): void {
    if (this.isDark()) {
      document.documentElement.setAttribute('data-theme', 'dark');
    }
  }

  private getSaved(): boolean {
    return localStorage.getItem(this.KEY) === 'dark';
  }
}