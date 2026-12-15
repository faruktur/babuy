import { AfterViewInit, Component, effect, inject } from '@angular/core';
import { DatePipe, DecimalPipe } from '@angular/common';
import { TableModule } from 'primeng/table';
import { CardModule } from 'primeng/card';
import { TagModule } from 'primeng/tag';
import * as L from 'leaflet';
import { LiveFeed } from './live-feed';

@Component({
  selector: 'app-dashboard',
  imports: [TableModule, CardModule, TagModule, DatePipe, DecimalPipe],
  templateUrl: './dashboard.html',
  styleUrl: './dashboard.css',
})
export class Dashboard implements AfterViewInit {
  protected readonly feed = inject(LiveFeed);

  private map?: L.Map;
  // circleMarker, not marker: Leaflet's default icon resolves its PNG by a relative URL
  // that the bundler breaks, and a drawn circle needs no image at all.
  private readonly markers = new Map<string, L.CircleMarker>();

  constructor() {
    this.feed.connect();
    // Redraws whenever the position signal changes; the map exists from ngAfterViewInit on.
    effect(() => this.draw(this.feed.positions()));
  }

  ngAfterViewInit(): void {
    this.map = L.map('map').setView([41.015, 28.979], 11);
    L.tileLayer('https://{s}.tile.openstreetmap.org/{z}/{x}/{y}.png', {
      attribution: '&copy; OpenStreetMap',
    }).addTo(this.map);
    this.draw(this.feed.positions());
  }

  private draw(positions: { vehicleId: string; lat: number; lon: number; speed: number }[]): void {
    if (!this.map) return;

    for (const position of positions) {
      const marker = this.markers.get(position.vehicleId);

      if (marker) {
        marker.setLatLng([position.lat, position.lon]);
      } else {
        this.markers.set(
          position.vehicleId,
          L.circleMarker([position.lat, position.lon], { radius: 8 })
            .addTo(this.map)
            .bindTooltip(position.vehicleId),
        );
      }
    }
  }
}
