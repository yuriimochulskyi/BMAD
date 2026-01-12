import { Injectable, OnDestroy } from '@angular/core';
import { HubConnection, HubConnectionBuilder, HubConnectionState, LogLevel } from '@microsoft/signalr';
import { BehaviorSubject, Observable, Subject } from 'rxjs';
import { Event } from '../models/event.model';
import { environment } from '../../environments/environment';

@Injectable({
  providedIn: 'root'
})
export class SignalRService implements OnDestroy {
  private hubConnection: HubConnection;
  private eventReceived$ = new Subject<Event>();
  private connectionState$ = new BehaviorSubject<HubConnectionState>(HubConnectionState.Disconnected);

  private readonly hubUrl = environment.hubUrl;

  constructor() {
    this.hubConnection = new HubConnectionBuilder()
      .withUrl(this.hubUrl)
      .withAutomaticReconnect([0, 2000, 5000, 10000, 30000])
      .configureLogging(LogLevel.Information)
      .build();

    // Register event handler
    this.hubConnection.on('ReceiveEvent', (event: Event) => {
      console.log('SignalR: Received event', event);
      this.eventReceived$.next(event);
    });

    // Track connection state changes
    this.hubConnection.onreconnecting(() => {
      console.log('SignalR: Reconnecting...');
      this.connectionState$.next(HubConnectionState.Reconnecting);
    });

    this.hubConnection.onreconnected(() => {
      console.log('SignalR: Reconnected');
      this.connectionState$.next(HubConnectionState.Connected);
    });

    this.hubConnection.onclose(() => {
      console.log('SignalR: Connection closed');
      this.connectionState$.next(HubConnectionState.Disconnected);
    });
  }

  /**
   * Start the SignalR connection.
   */
  async connect(): Promise<void> {
    if (this.hubConnection.state === HubConnectionState.Disconnected) {
      try {
        await this.hubConnection.start();
        console.log('SignalR: Connected successfully');
        this.connectionState$.next(HubConnectionState.Connected);
      } catch (error) {
        console.error('SignalR: Connection failed', error);
        this.connectionState$.next(HubConnectionState.Disconnected);
        // Retry connection after 5 seconds
        setTimeout(() => this.connect(), 5000);
      }
    }
  }

  /**
   * Stop the SignalR connection.
   */
  async disconnect(): Promise<void> {
    if (this.hubConnection.state === HubConnectionState.Connected) {
      await this.hubConnection.stop();
      this.connectionState$.next(HubConnectionState.Disconnected);
    }
  }

  /**
   * Observable stream of received events.
   */
  getEvents(): Observable<Event> {
    return this.eventReceived$.asObservable();
  }

  /**
   * Observable stream of connection state.
   */
  getConnectionState(): Observable<HubConnectionState> {
    return this.connectionState$.asObservable();
  }

  /**
   * Check if currently connected.
   */
  isConnected(): boolean {
    return this.hubConnection.state === HubConnectionState.Connected;
  }

  ngOnDestroy(): void {
    this.disconnect();
    this.eventReceived$.complete();
    this.connectionState$.complete();
  }
}
