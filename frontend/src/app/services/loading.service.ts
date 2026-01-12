import { Injectable } from '@angular/core';
import { BehaviorSubject, Observable } from 'rxjs';

@Injectable({
  providedIn: 'root'
})
export class LoadingService {
  private loadingCount = 0;
  private isLoading$ = new BehaviorSubject<boolean>(false);

  getLoadingState(): Observable<boolean> {
    return this.isLoading$.asObservable();
  }

  show(): void {
    this.loadingCount++;
    if (this.loadingCount === 1) {
      this.isLoading$.next(true);
    }
  }

  hide(): void {
    this.loadingCount = Math.max(0, this.loadingCount - 1);
    if (this.loadingCount === 0) {
      this.isLoading$.next(false);
    }
  }

  reset(): void {
    this.loadingCount = 0;
    this.isLoading$.next(false);
  }
}
