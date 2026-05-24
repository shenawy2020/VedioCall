import { Component, EventEmitter, Input, Output } from '@angular/core';

@Component({
  selector: 'app-waiting-room',
  templateUrl: './waiting-room.component.html',
  styleUrls: ['./waiting-room.component.css']
})
export class WaitingRoomComponent {
  @Input() callSessionId: string = '';
  @Input() doctorName: string = '';
  @Input() patientName: string = '';
  @Input() status: string = '';
  @Input() participantType: string = '';
  @Input() reason: string = '';

  @Output() joinCall = new EventEmitter<void>();
  @Output() cancelCall = new EventEmitter<void>();

  waitingMessage: string = '';

  ngOnInit(): void {
    this.updateWaitingMessage();
  }

  ngOnChanges(): void {
    this.updateWaitingMessage();
  }

  private updateWaitingMessage(): void {
    if (this.status === 'WaitingForDoctor') {
      this.waitingMessage = 'Waiting for the doctor to join...';
    } else if (this.status === 'WaitingForPatient') {
      this.waitingMessage = 'Waiting for the patient to join...';
    } else if (this.status === 'Created') {
      this.waitingMessage = 'Call created. Waiting for participants...';
    } else {
      this.waitingMessage = 'Preparing your call...';
    }
  }

  canJoin(): boolean {
    return !['Completed', 'Cancelled', 'Rejected', 'Expired', 'Failed'].includes(this.status);
  }

  onJoinClick(): void {
    this.joinCall.emit();
  }

  onCancelClick(): void {
    this.cancelCall.emit();
  }
}
