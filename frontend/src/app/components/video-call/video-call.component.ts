import { Component, EventEmitter, Input, OnDestroy, OnInit, Output, ElementRef, ViewChild } from '@angular/core';
import { VideoCallSignalRService } from '../../services/video-call-signalr.service';
import { Subscription, interval } from 'rxjs';

@Component({
  selector: 'app-video-call',
  templateUrl: './video-call.component.html',
  styleUrls: ['./video-call.component.css']
})
export class VideoCallComponent implements OnInit, OnDestroy {
  @Input() callSessionId: string = '';
  @Input() roomId: string = '';
  @Input() participantType: string = '';
  @Input() participantId: string = '';
  @Input() displayName: string = '';
  @Input() remoteDisplayName: string = '';
  @Input() videoProviderToken: string = '';

  @Output() endCall = new EventEmitter<{ reason: string }>();
  @Output() callDuration = new EventEmitter<number>();
  @Output() startRecording = new EventEmitter<string>();
  @Output() stopRecordingEvent = new EventEmitter<void>();

  isMuted = false;
  isCameraOff = false;
  isScreenSharing = false;
  isRecording = false;
  isRecordingAudio = false;
  isRecordingVideo = false;
  callDurationSeconds = 0;
  connectionQuality: 'good' | 'fair' | 'poor' = 'good';

  localStream: MediaStream | null = null;
  remoteStream: MediaStream | null = null;

  @ViewChild('remoteVideo') remoteVideoEl!: ElementRef<HTMLVideoElement>;
  @ViewChild('localVideo') localVideoEl!: ElementRef<HTMLVideoElement>;

  private subscriptions = new Subscription();
  private durationTimer?: Subscription;
  private peerConnection!: RTCPeerConnection;
  private mediaRecorder: MediaRecorder | null = null;
  private recordedChunks: Blob[] = [];
  private recordingStream: MediaStream | null = null;

  constructor(private signalRService: VideoCallSignalRService) {}

  ngOnInit(): void {
    this.initWebRTC();
    this.startDurationTimer();
    this.listenToSignalREvents();
  }

  private async initWebRTC(): Promise<void> {
    try {
      this.localStream = await navigator.mediaDevices.getUserMedia({
        video: { width: 640, height: 480, facingMode: 'user' },
        audio: true
      });

      setTimeout(() => {
        if (this.localVideoEl?.nativeElement && this.localStream) {
          this.localVideoEl.nativeElement.srcObject = this.localStream;
        }
      }, 200);

      this.setupPeerConnection();
    } catch (e) {
      console.error('Camera/mic error:', e);
    }
  }

  private setupPeerConnection(): void {
    this.peerConnection = new RTCPeerConnection({
      iceServers: [
        { urls: 'stun:stun.l.google.com:19302' },
        { urls: 'stun:stun1.l.google.com:19302' }
      ]
    });

    if (this.localStream) {
      this.localStream.getTracks().forEach((track: MediaStreamTrack) => {
        this.peerConnection.addTrack(track, this.localStream!);
      });
    }

    this.peerConnection.ontrack = (event: RTCTrackEvent) => {
      console.log('Remote track received:', event.track.kind);
      if (event.streams[0]) {
        this.remoteStream = event.streams[0];
        setTimeout(() => {
          if (this.remoteVideoEl?.nativeElement && this.remoteStream) {
            this.remoteVideoEl.nativeElement.srcObject = this.remoteStream;
          }
        }, 100);
      }
    };

    this.peerConnection.onicecandidate = (event: RTCPeerConnectionIceEvent) => {
      if (event.candidate) {
        this.signalRService.sendSignal('', JSON.stringify({ candidate: event.candidate }));
      }
    };

    this.peerConnection.oniceconnectionstatechange = () => {
      console.log('ICE state:', this.peerConnection.iceConnectionState);
      if (this.peerConnection.iceConnectionState === 'connected' ||
          this.peerConnection.iceConnectionState === 'completed') {
        this.connectionQuality = 'good';
      }
    };

    this.peerConnection.onconnectionstatechange = () => {
      console.log('Connection state:', this.peerConnection.connectionState);
      if (this.peerConnection.connectionState === 'failed' ||
          this.peerConnection.connectionState === 'disconnected') {
        this.connectionQuality = 'poor';
      }
    };
  }

  private async createOffer(): Promise<void> {
    if (!this.peerConnection || this.peerConnection.signalingState !== 'stable') return;
    try {
      const offer = await this.peerConnection.createOffer();
      await this.peerConnection.setLocalDescription(offer);
      this.signalRService.sendSignal('', JSON.stringify({ sdp: offer }));
      console.log('OFFER SENT');
    } catch (e) {
      console.error('Offer error:', e);
    }
  }

  private startDurationTimer(): void {
    this.durationTimer = interval(1000).subscribe(() => {
      this.callDurationSeconds++;
    });
  }

  private listenToSignalREvents(): void {
    this.subscriptions.add(
      this.signalRService.signalReceived$.subscribe(async (data: any) => {
        const signal = JSON.parse(data.signalData);
        if (signal.candidate) {
          try {
            await this.peerConnection.addIceCandidate(new RTCIceCandidate(signal.candidate));
            console.log('ICE candidate added');
          } catch (e) {
            console.error('ICE candidate error:', e);
          }
        } else if (signal.sdp) {
          console.log('SDP received:', signal.sdp.type);
          try {
            await this.peerConnection.setRemoteDescription(new RTCSessionDescription(signal.sdp));
            if (signal.sdp.type === 'offer') {
              const answer = await this.peerConnection.createAnswer();
              await this.peerConnection.setLocalDescription(answer);
              this.signalRService.sendSignal('', JSON.stringify({ sdp: answer }));
              console.log('ANSWER SENT');
            }
          } catch (e) {
            console.error('SDP error:', e);
          }
        }
      })
    );

    this.subscriptions.add(
      this.signalRService.callEnded$.subscribe((data: any) => {
        if (data.callSessionId === this.callSessionId) {
          this.handleCallEnded(data.reason || 'Call ended by peer');
        }
      })
    );

    this.subscriptions.add(
      this.signalRService.participantLeft$.subscribe((data: any) => {
        if (data.callSessionId === this.callSessionId) {
          this.connectionQuality = 'poor';
        }
      })
    );

    this.subscriptions.add(
      this.signalRService.callStarted$.subscribe((data: any) => {
        if (data.callSessionId === this.callSessionId) {
          setTimeout(() => this.createOffer(), 500 + Math.random() * 1500);
        }
      })
    );

    this.subscriptions.add(
      this.signalRService.userJoinedGroup$.subscribe((data: any) => {
        if (data.callSessionId === this.callSessionId && data.participantId !== this.participantId) {
          setTimeout(() => this.createOffer(), 500);
        }
      })
    );
  }

  async toggleMute(): Promise<void> {
    this.isMuted = !this.isMuted;
    if (this.localStream) {
      this.localStream.getAudioTracks().forEach((track: MediaStreamTrack) => {
        track.enabled = !this.isMuted;
      });
    }
  }

  toggleCamera(): void {
    this.isCameraOff = !this.isCameraOff;
    if (this.localStream) {
      this.localStream.getVideoTracks().forEach((track: MediaStreamTrack) => {
        track.enabled = !this.isCameraOff;
      });
    }
  }

  async toggleScreenShare(): Promise<void> {
    try {
      this.isScreenSharing = !this.isScreenSharing;
      if (this.isScreenSharing) {
        const screenStream: any = await (navigator.mediaDevices as any).getDisplayMedia({ video: true });
        const screenTrack: MediaStreamTrack = screenStream.getVideoTracks()[0];
        const sender = this.peerConnection.getSenders().find((s: RTCRtpSender) => s.track?.kind === 'video');
        if (sender && screenTrack) {
          await sender.replaceTrack(screenTrack);
          screenTrack.onended = () => { this.stopScreenShare(); };
        }
      } else {
        this.stopScreenShare();
      }
    } catch (error) {
      console.error('Screen share error:', error);
      this.isScreenSharing = false;
    }
  }

  private async stopScreenShare(): Promise<void> {
    if (this.localStream) {
      const videoTrack = this.localStream.getVideoTracks()[0];
      const sender = this.peerConnection.getSenders().find((s: RTCRtpSender) => s.track?.kind === 'video');
      if (sender && videoTrack) {
        await sender.replaceTrack(videoTrack);
      }
    }
    this.isScreenSharing = false;
  }

  async toggleRecording(recordingType: string = 'Video'): Promise<void> {
    if (this.isRecording) {
      this.stopRecordingInternal();
    } else {
      await this.startRecordingMedia(recordingType);
    }
  }

  private async startRecordingMedia(type: string): Promise<void> {
    try {
      this.recordedChunks = [];
      this.recordingStream = null;

      if (type === 'Audio') {
        this.recordingStream = new MediaStream(this.localStream?.getAudioTracks() || []);
      } else {
        this.recordingStream = this.localStream ? new MediaStream(this.localStream.getTracks()) : null;
      }

      if (!this.recordingStream) {
        console.error('No stream available for recording');
        return;
      }

      const mimeType = this.getSupportedMimeType();
      this.mediaRecorder = new MediaRecorder(this.recordingStream, { mimeType });

      this.mediaRecorder.ondataavailable = (event: BlobEvent) => {
        if (event.data && event.data.size > 0) {
          this.recordedChunks.push(event.data);
        }
      };

      this.mediaRecorder.onstop = async () => {
        const blob = new Blob(this.recordedChunks, { type: mimeType });
        this.recordingStream?.getTracks().forEach((t: MediaStreamTrack) => t.stop());
        this.recordingStream = null;
      };

      this.mediaRecorder.start(1000);
      this.isRecording = true;
      if (type === 'Audio') { this.isRecordingAudio = true; }
      if (type === 'Video') { this.isRecordingVideo = true; }

      this.startRecording.emit(type);
      console.log('Recording started:', type);
    } catch (error) {
      console.error('Recording error:', error);
      this.isRecording = false;
      this.isRecordingAudio = false;
      this.isRecordingVideo = false;
    }
  }

  private stopRecordingInternal(): void {
    if (this.mediaRecorder && this.mediaRecorder.state !== 'inactive') {
      this.mediaRecorder.stop();
    }
    this.isRecording = false;
    this.isRecordingAudio = false;
    this.isRecordingVideo = false;
    this.stopRecordingEvent.emit();
  }

  private getSupportedMimeType(): string {
    const types = ['video/webm;codecs=vp9,opus', 'video/webm;codecs=vp8,opus', 'video/webm', 'video/mp4'];
    for (const t of types) {
      if (MediaRecorder.isTypeSupported(t)) { return t; }
    }
    return 'video/webm';
  }

  onEndCall(): void {
    const reason = 'Hang up';
    this.handleCallEnded(reason);
  }

  private handleCallEnded(reason: string): void {
    if (this.durationTimer) { this.durationTimer.unsubscribe(); }
    this.callDuration.emit(this.callDurationSeconds);
    this.endCall.emit({ reason });
    this.cleanupStreams();
  }

  private cleanupStreams(): void {
    if (this.localStream) {
      this.localStream.getTracks().forEach((track: MediaStreamTrack) => track.stop());
    }
    if (this.peerConnection) {
      this.peerConnection.close();
    }
  }

  get formattedDuration(): string {
    const mins = Math.floor(this.callDurationSeconds / 60);
    const secs = this.callDurationSeconds % 60;
    return `${mins.toString().padStart(2, '0')}:${secs.toString().padStart(2, '0')}`;
  }

  get hasRemoteStream(): boolean {
    return this.remoteStream !== null;
  }

  ngOnDestroy(): void {
    this.subscriptions.unsubscribe();
    if (this.durationTimer) { this.durationTimer.unsubscribe(); }
    this.cleanupStreams();
  }
}
