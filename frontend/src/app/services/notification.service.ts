import { Injectable } from '@angular/core';
import { BehaviorSubject, Observable } from 'rxjs';

export interface Notification {
  id: string;
  type: 'success' | 'error' | 'warning' | 'info';
  message: string;
  duration?: number;
}

@Injectable({
  providedIn: 'root'
})
export class NotificationService {
  private notifications$ = new BehaviorSubject<Notification[]>([]);

  getNotifications(): Observable<Notification[]> {
    return this.notifications$.asObservable();
  }

  success(message: string, duration = 5000): void {
    this.show({ type: 'success', message, duration });
  }

  error(message: string, duration = 8000): void {
    this.show({ type: 'error', message, duration });
  }

  warning(message: string, duration = 6000): void {
    this.show({ type: 'warning', message, duration });
  }

  info(message: string, duration = 5000): void {
    this.show({ type: 'info', message, duration });
  }

  private show(notification: Omit<Notification, 'id'>): void {
    const id = this.generateId();
    const newNotification: Notification = { ...notification, id };
    
    const current = this.notifications$.value;
    this.notifications$.next([...current, newNotification]);

    if (notification.duration && notification.duration > 0) {
      setTimeout(() => this.dismiss(id), notification.duration);
    }
  }

  dismiss(id: string): void {
    const current = this.notifications$.value;
    this.notifications$.next(current.filter(n => n.id !== id));
  }

  clear(): void {
    this.notifications$.next([]);
  }

  private generateId(): string {
    return Math.random().toString(36).substring(2, 11);
  }
}
