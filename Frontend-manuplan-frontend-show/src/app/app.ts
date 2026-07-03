import { Component, signal } from '@angular/core';
import { RouterOutlet } from '@angular/router';

// Root shell component — RouterOutlet renders the active route's component here
@Component({
  selector: 'app-root',
  imports: [RouterOutlet],
  templateUrl: './app.html',
  styleUrl: './app.scss'
})
export class App {
  protected readonly title = signal('manuplan-front'); // reactive app title signal
}
