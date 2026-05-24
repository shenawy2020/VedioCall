import { Component, EventEmitter, Input, Output } from '@angular/core';

@Component({
  selector: 'app-call-end',
  templateUrl: './call-end.component.html',
  styleUrls: ['./call-end.component.css']
})
export class CallEndComponent {
  @Input() durationInSeconds: number = 0;
  @Input() endReason: string = '';
  @Input() callSessionId: string = '';
  @Input() participantType: string = '';

  @Output() returnBack = new EventEmitter<void>();

  notes: string = '';

  get formattedDuration(): string {
    const mins = Math.floor(this.durationInSeconds / 60);
    const secs = this.durationInSeconds % 60;
    return `${mins} min ${secs} sec`;
  }

  onReturn(): void {
    this.returnBack.emit();
  }
}
