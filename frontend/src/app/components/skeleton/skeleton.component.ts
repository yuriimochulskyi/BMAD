import { Component, Input, ChangeDetectionStrategy } from '@angular/core';
import { CommonModule } from '@angular/common';

@Component({
  selector: 'app-skeleton',
  standalone: true,
  imports: [CommonModule],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <div class="skeleton-container">
      @for (row of rows; track $index) {
        <div class="skeleton-row" [style.animation-delay]="($index * 0.1) + 's'">
          @for (col of columns; track $index) {
            <div 
              class="skeleton-cell" 
              [style.width]="col.width"
              [class.skeleton-badge]="col.type === 'badge'"
              [class.skeleton-text]="col.type === 'text'"
              [class.skeleton-date]="col.type === 'date'">
            </div>
          }
        </div>
      }
    </div>
  `,
  styles: [`
    .skeleton-container {
      padding: 0;
    }

    .skeleton-row {
      display: grid;
      grid-template-columns: 1fr 100px 2fr 150px;
      gap: 16px;
      padding: 12px 16px;
      border-bottom: 1px solid #eee;
      animation: fadeIn 0.3s ease-out forwards;
      opacity: 0;
    }

    .skeleton-cell {
      height: 20px;
      background: linear-gradient(90deg, #f0f0f0 25%, #e0e0e0 50%, #f0f0f0 75%);
      background-size: 200% 100%;
      animation: shimmer 1.5s infinite;
      border-radius: 4px;
    }

    .skeleton-badge {
      height: 24px;
      width: 70px !important;
      border-radius: 12px;
    }

    .skeleton-text {
      width: 100%;
    }

    .skeleton-date {
      width: 130px;
    }

    @keyframes shimmer {
      0% { background-position: 200% 0; }
      100% { background-position: -200% 0; }
    }

    @keyframes fadeIn {
      from { opacity: 0; transform: translateY(10px); }
      to { opacity: 1; transform: translateY(0); }
    }

    @media (max-width: 768px) {
      .skeleton-row {
        grid-template-columns: 1fr;
        gap: 8px;
      }
    }
  `]
})
export class SkeletonComponent {
  @Input() rowCount = 5;
  
  columns = [
    { width: '100%', type: 'text' },
    { width: '70px', type: 'badge' },
    { width: '100%', type: 'text' },
    { width: '130px', type: 'date' }
  ];

  get rows(): number[] {
    return Array(this.rowCount).fill(0);
  }
}
