import { Component, OnInit } from '@angular/core';
import { CommonModule } from '@angular/common';
import { Observable } from 'rxjs';
import { MatProgressBarModule } from '@angular/material/progress-bar';
import { SpinnerService } from '../../services/spinner.service';

/** A thin progress bar at the top of the page while API calls are running. */
@Component({
  selector: 'app-spinner',
  standalone: true,
  imports: [CommonModule, MatProgressBarModule],
  templateUrl: './spinner.html',
  styleUrls: ['./spinner.css']
})
export class Spinner implements OnInit {
  loading$!: Observable<boolean>;

  constructor(private spinnerService: SpinnerService) {}

  ngOnInit(): void {
    this.loading$ = this.spinnerService.loading$;
  }
}
