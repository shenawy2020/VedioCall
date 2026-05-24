import { Injectable, OnDestroy } from '@angular/core';
import * as signalR from '@microsoft/signalr';
import { Subject, Observable, timer, Subscription } from 'rxjs';

@Injectable({
  providedIn: 'root'
})
export class VideoCallSignalRService implements OnDestroy {
  private hubConnection!: signalR.HubConnection;
  private heartbeatSubscription?: Subscription;

  private videoCallCreatedSource = new Subject<any>();
  private participantJoinedSource = new Subject<any>();
  private participantLeftSource = new Subject<any>();
  private callStartedSource = new Subject<any>();
  private callEndedSource = new Subject<any>();
  private callRejectedSource = new Subject<any>();
  private callExpiredSource = new Subject<any>();
  private connectionLostSource = new Subject<any>();
  private signalReceivedSource = new Subject<any>();
  private peerHeartbeatSource = new Subject<any>();
  private chatMessageReceivedSource = new Subject<any>();
  private userTypingSource = new Subject<any>();
  private recordingStartedSource = new Subject<any>();
  private recordingStoppedSource = new Subject<any>();
  private recordingEventSource = new Subject<any>();
  private userJoinedGroupSource = new Subject<any>();
  private userLeftGroupSource = new Subject<any>();

  videoCallCreated$ = this.videoCallCreatedSource.asObservable();
  participantJoined$ = this.participantJoinedSource.asObservable();
  participantLeft$ = this.participantLeftSource.asObservable();
  callStarted$ = this.callStartedSource.asObservable();
  callEnded$ = this.callEndedSource.asObservable();
  callRejected$ = this.callRejectedSource.asObservable();
  callExpired$ = this.callExpiredSource.asObservable();
  connectionLost$ = this.connectionLostSource.asObservable();
  signalReceived$ = this.signalReceivedSource.asObservable();
  peerHeartbeat$ = this.peerHeartbeatSource.asObservable();
  chatMessageReceived$ = this.chatMessageReceivedSource.asObservable();
  userTyping$ = this.userTypingSource.asObservable();
  recordingStarted$ = this.recordingStartedSource.asObservable();
  recordingStopped$ = this.recordingStoppedSource.asObservable();
  recordingEvent$ = this.recordingEventSource.asObservable();
  userJoinedGroup$ = this.userJoinedGroupSource.asObservable();
  userLeftGroup$ = this.userLeftGroupSource.asObservable();

  private participantId: string = '';
  private participantType: string = '';
  private callSessionId: string = '';

  async connect(serverUrl: string, accessToken?: string): Promise<void> {
    this.hubConnection = new signalR.HubConnectionBuilder()
      .withUrl(serverUrl, {
        accessTokenFactory: () => accessToken || ''
      })
      .withAutomaticReconnect([0, 2000, 5000, 10000, 30000])
      .configureLogging(signalR.LogLevel.Information)
      .build();

    this.registerEvents();

    await this.hubConnection.start();
    console.log('[SignalR] Connected:', this.hubConnection.connectionId);
  }

  async joinCallGroup(
    callSessionId: string,
    participantId: string,
    participantType: string
  ): Promise<void> {
    this.callSessionId = callSessionId;
    this.participantId = participantId;
    this.participantType = participantType;

    await this.hubConnection.invoke('JoinCallGroup', callSessionId, participantId, participantType);
    console.log(`[SignalR] Joined group: ${callSessionId}`);

    this.startHeartbeat();
  }

  async leaveCallGroup(): Promise<void> {
    this.stopHeartbeat();
    if (this.hubConnection && this.hubConnection.state === signalR.HubConnectionState.Connected) {
      await this.hubConnection.invoke('LeaveCallGroup', this.callSessionId, this.participantId, this.participantType);
    }
  }

  async sendSignal(targetParticipantId: string, signalData: string): Promise<void> {
    if (this.hubConnection && this.hubConnection.state === signalR.HubConnectionState.Connected) {
      await this.hubConnection.invoke('SendSignal', this.callSessionId, targetParticipantId, signalData);
    }
  }

  private startHeartbeat(): void {
    this.stopHeartbeat();
    this.heartbeatSubscription = timer(0, 10000).subscribe(() => {
      if (this.hubConnection && this.hubConnection.state === signalR.HubConnectionState.Connected) {
        this.hubConnection
          .invoke('SendHeartbeat', this.callSessionId, this.participantId, this.participantType)
          .catch(() => {});
      }
    });
  }

  private stopHeartbeat(): void {
    this.heartbeatSubscription?.unsubscribe();
    this.heartbeatSubscription = undefined;
  }

  private registerEvents(): void {
    this.hubConnection.on('VideoCallCreated', (data: any) => {
      this.videoCallCreatedSource.next(data);
    });
    this.hubConnection.on('ParticipantJoined', (data: any) => {
      this.participantJoinedSource.next(data);
    });
    this.hubConnection.on('ParticipantLeft', (data: any) => {
      this.participantLeftSource.next(data);
    });
    this.hubConnection.on('CallStarted', (data: any) => {
      this.callStartedSource.next(data);
    });
    this.hubConnection.on('CallEnded', (data: any) => {
      this.callEndedSource.next(data);
    });
    this.hubConnection.on('CallRejected', (data: any) => {
      this.callRejectedSource.next(data);
    });
    this.hubConnection.on('CallExpired', (data: any) => {
      this.callExpiredSource.next(data);
    });
    this.hubConnection.on('ConnectionLost', (data: any) => {
      this.connectionLostSource.next(data);
    });
    this.hubConnection.on('ReceiveSignal', (data: any) => {
      this.signalReceivedSource.next(data);
    });
    this.hubConnection.on('PeerHeartbeat', (data: any) => {
      this.peerHeartbeatSource.next(data);
    });
    this.hubConnection.on('ChatMessageReceived', (data: any) => {
      this.chatMessageReceivedSource.next(data);
    });
    this.hubConnection.on('UserTyping', (data: any) => {
      this.userTypingSource.next(data);
    });
    this.hubConnection.on('RecordingStarted', (data: any) => {
      this.recordingStartedSource.next(data);
    });
    this.hubConnection.on('RecordingStopped', (data: any) => {
      this.recordingStoppedSource.next(data);
    });
    this.hubConnection.on('RecordingEvent', (data: any) => {
      this.recordingEventSource.next(data);
    });
    this.hubConnection.on('UserJoinedGroup', (data: any) => {
      this.userJoinedGroupSource.next(data);
    });
    this.hubConnection.on('UserLeftGroup', (data: any) => {
      this.userLeftGroupSource.next(data);
    });
  }

  async sendChatMessageViaSignalR(message: string, senderId: string, senderType: string, senderName?: string): Promise<void> {
    if (this.hubConnection?.state === signalR.HubConnectionState.Connected) {
      await this.hubConnection.invoke('SendChatMessage', this.callSessionId, message, senderId, senderType, senderName || '');
    }
  }

  async notifyTyping(isTyping: boolean): Promise<void> {
    if (this.hubConnection?.state === signalR.HubConnectionState.Connected) {
      await this.hubConnection.invoke('NotifyTyping', this.callSessionId, this.participantId, this.participantType, isTyping);
    }
  }

  async notifyRecordingEvent(eventType: string, recordedBy: string): Promise<void> {
    if (this.hubConnection?.state === signalR.HubConnectionState.Connected) {
      await this.hubConnection.invoke('NotifyRecordingEvent', this.callSessionId, eventType, recordedBy);
    }
  }

  getConnectionId(): string | null {
    return this.hubConnection?.connectionId ?? null;
  }

  getConnectionState(): signalR.HubConnectionState {
    return this.hubConnection?.state ?? signalR.HubConnectionState.Disconnected;
  }

  async disconnect(): Promise<void> {
    this.stopHeartbeat();
    if (this.hubConnection) {
      await this.hubConnection.stop();
      console.log('[SignalR] Disconnected');
    }
  }

  ngOnDestroy(): void {
    this.disconnect();
  }
}
