import { Component, inject } from '@angular/core';
import { ActivatedRoute } from '@angular/router';

@Component({
  selector: 'app-placeholder-page',
  standalone: true,
  template: `
    <section class="page">
      <div class="welcome-banner">
        <div class="wb-glow1"></div>
        <div class="wb-text">
          <h2>{{ title }}</h2>
          <p>This route is wired and ready for backend-connected UI work.</p>
        </div>
      </div>

      <div class="g3">
        <article class="kpi">
          <div class="kpi-accent" style="background: var(--teal)"></div>
          <div class="kpi-label">Module Status</div>
          <div class="kpi-val">Ready</div>
          <div class="kpi-sub">Angular route compiled successfully</div>
        </article>

        <article class="kpi">
          <div class="kpi-accent" style="background: var(--gold)"></div>
          <div class="kpi-label">API Base</div>
          <div class="kpi-val">5000</div>
          <div class="kpi-sub">Gateway target for service calls</div>
        </article>

        <article class="kpi">
          <div class="kpi-accent" style="background: var(--info)"></div>
          <div class="kpi-label">Next Step</div>
          <div class="kpi-val">Build</div>
          <div class="kpi-sub">Replace placeholders with feature screens</div>
        </article>
      </div>

      <article class="card">
        <div class="card-hd">
          <h3>{{ title }} Surface</h3>
        </div>
        <div class="card-body">
          <p>
            The original route map referenced a full set of feature components, but
            those files were not present in this project copy. This placeholder keeps
            navigation working while the real module UI is added.
          </p>
        </div>
      </article>
    </section>
  `,
  styles: [`
    .page {
      display: block;
    }

    .card-body p {
      margin: 0;
      color: var(--text2);
    }
  `],
})
export class PlaceholderPageComponent {
  private route = inject(ActivatedRoute);
  readonly title = this.route.snapshot.data['title'] ?? 'EduFlow';
}
