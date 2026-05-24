import { Component, OnInit, OnDestroy } from '@angular/core';
import { ActivatedRoute } from '@angular/router';
import { Subscription, firstValueFrom } from 'rxjs';
import { VideoCallApiService } from './services/video-call-api.service';
import { VideoCallSignalRService } from './services/video-call-signalr.service';
import {
  JoinVideoCallRequest, JoinVideoCallResponse, EndVideoCallRequest, CallStatus,
  ChatMessageResponse
} from './models/video-call.models';

@Component({
  selector: 'app-root',
  templateUrl: './app.component.html',
  styleUrls: ['./app.component.css']
})
export class AppComponent implements OnInit, OnDestroy {
  currentView: 'loading' | 'waiting' | 'call' | 'end' = 'loading';

  callSessionId: string = '';
  roomId: string = '';
  participantType: string = '';
  participantId: string = '';
  displayName: string = '';
  status: string = '';
  reason: string = '';
  doctorName: string = '';
  patientName: string = '';
  videoProviderToken: string = '';

  endReason: string = '';
  callDurationSeconds: number = 0;
  isChatOpen: boolean = false;
  chatMessages: ChatMessageResponse[] = [];
  currentRecordingId: number = 0;

  error: string = '';
  token: string = '';

  private subscriptions = new Subscription();

  constructor(
    private route: ActivatedRoute,
    private apiService: VideoCallApiService,
    private signalRService: VideoCallSignalRService
  ) {}

  ngOnInit(): void {
    this.token = this.route.snapshot.queryParamMap.get('token')
      || new URLSearchParams(window.location.search).get('token')
      || '';

    if (this.token) {
      this.joinCall(this.token);
    } else {
      this.error = 'No join token provided.';
      this.currentView = 'loading';
    }
  }

  async joinCall(token: string): Promise<void> {
    try {
      const request: JoinVideoCallRequest = { token };
      const response: JoinVideoCallResponse = await firstValueFrom(this.apiService.joinVideoCall(request));

      if (!response.success) {
        this.error = response.message || 'Failed to join';
        this.currentView = 'loading';
        return;
      }

      this.callSessionId = response.callSessionId!;
      this.roomId = response.roomId!;
      this.participantType = response.participantType!;
      this.participantId = response.participantId!;
      this.displayName = response.displayName!;
      this.status = response.status;
      this.videoProviderToken = response.videoProviderToken!;

      const signalRUrl = `${window.location.origin}/hubs/videocall?callSessionId=${this.callSessionId}`;
      await this.signalRService.connect(signalRUrl);
      await this.signalRService.joinCallGroup(this.callSessionId, this.participantId, this.participantType);

      this.listenToEvents();

      if (this.status === CallStatus.InProgress) {
        this.currentView = 'call';
      } else {
        this.currentView = 'waiting';
      }
    } catch (err: any) {
      this.error = err?.message || 'Connection error';
      this.currentView = 'loading';
    }
  }

  private listenToEvents(): void {
    this.subscriptions.add(
      this.signalRService.callStarted$.subscribe(() => {
        this.status = CallStatus.InProgress;
        this.currentView = 'call';
      })
    );

    this.subscriptions.add(
      this.signalRService.participantJoined$.subscribe((data) => {
        if (data.participantType === 'Doctor') {
          this.status = CallStatus.WaitingForPatient;
        } else {
          this.status = CallStatus.WaitingForDoctor;
        }
      })
    );

    this.subscriptions.add(
      this.signalRService.callEnded$.subscribe((data) => {
        this.endReason = data.reason || 'Call ended';
        this.status = CallStatus.Completed;
        this.currentView = 'end';
      })
    );

    this.subscriptions.add(
      this.signalRService.callRejected$.subscribe((data) => {
        this.endReason = `Rejected by ${data.rejectedBy}`;
        this.currentView = 'end';
      })
    );

    this.subscriptions.add(
      this.signalRService.callExpired$.subscribe(() => {
        this.endReason = 'Call expired';
        this.currentView = 'end';
      })
    );

    this.subscriptions.add(
      this.signalRService.chatMessageReceived$.subscribe((data) => {
        const msg: ChatMessageResponse = {
          id: data.id || Date.now(),
          callSessionId: data.callSessionId,
          senderId: data.senderId,
          senderType: data.senderType,
          senderName: data.senderName,
          message: data.message,
          messageType: data.messageType || 'Text',
          attachmentUrl: data.attachmentUrl,
          attachmentName: data.attachmentName,
          isRead: false,
          sentAt: data.sentAt || new Date().toISOString()
        };
        this.chatMessages.push(msg);
      })
    );

    this.subscriptions.add(
      this.signalRService.recordingStarted$.subscribe((data) => {
        console.log('Peer started recording:', data);
      })
    );

    this.subscriptions.add(
      this.signalRService.recordingStopped$.subscribe((data) => {
        console.log('Peer stopped recording:', data);
      })
    );
  }

  onJoinFromWaiting(): void {
    this.currentView = 'call';
  }

  async onCancelFromWaiting(): Promise<void> {
    try {
      await firstValueFrom(this.apiService.cancelVideoCall({
        callSessionId: this.callSessionId,
        cancelledBy: this.participantId,
        reason: 'Cancelled by user'
      }));
      this.endReason = 'Call cancelled';
      this.currentView = 'end';
    } catch {
      this.error = 'Failed to cancel call';
    }
  }

  async onEndCall(event: { reason: string }): Promise<void> {
    this.endReason = event.reason;
    this.currentView = 'end';

    try {
      const endRequest: EndVideoCallRequest = {
        callSessionId: this.callSessionId,
        endedBy: this.participantType,
        endReason: event.reason
      };
      await firstValueFrom(this.apiService.endVideoCall(endRequest));
    } catch (err) {
      console.error('Error ending call:', err);
    }
  }

  onCallDuration(durationSeconds: number): void {
    this.callDurationSeconds = durationSeconds;
  }

  onToggleChat(): void {
    this.isChatOpen = !this.isChatOpen;
  }

  async onSendChatMessage(message: string): Promise<void> {
    try {
      await firstValueFrom(this.apiService.sendChatMessage({
        callSessionId: this.callSessionId,
        senderId: this.participantId,
        senderType: this.participantType,
        senderName: this.displayName,
        message: message,
        messageType: 'Text'
      }));

      await this.signalRService.sendChatMessageViaSignalR(
        message, this.participantId, this.participantType, this.displayName
      );
    } catch (err) {
      console.error('Failed to send chat message:', err);
    }
  }

  async onStartRecording(recordingType: string): Promise<void> {
    try {
      const result = await firstValueFrom(this.apiService.startRecording({
        callSessionId: this.callSessionId,
        recordedBy: this.participantId,
        recordedByType: this.participantType,
        recordingType: recordingType
      }));

      if (result?.data?.id) {
        this.currentRecordingId = result.data.id;
      }

      await this.signalRService.notifyRecordingEvent('started', this.participantId);
    } catch (err) {
      console.error('Failed to start recording:', err);
    }
  }

  async onStopRecording(): Promise<void> {
    if (!this.currentRecordingId) return;
    try {
      await firstValueFrom(this.apiService.stopRecording({
        recordingId: this.currentRecordingId
      }));

      await this.signalRService.notifyRecordingEvent('stopped', this.participantId);
      this.currentRecordingId = 0;
    } catch (err) {
      console.error('Failed to stop recording:', err);
    }
  }

  get remoteDisplayName(): string {
    return this.participantType === 'Doctor' ? this.patientName : this.doctorName;
  }

  onReturnFromEnd(): void {
    this.signalRService.disconnect();
    window.close();
  }

  ngOnDestroy(): void {
    this.subscriptions.unsubscribe();
    this.signalRService.disconnect();
  }
}
