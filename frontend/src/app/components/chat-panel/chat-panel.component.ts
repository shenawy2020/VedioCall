import { Component, EventEmitter, Input, Output, OnChanges, SimpleChanges, ElementRef, ViewChild, AfterViewChecked } from '@angular/core';
import { ChatMessageResponse } from '../../models/video-call.models';

@Component({
  selector: 'app-chat-panel',
  templateUrl: './chat-panel.component.html',
  styleUrls: ['./chat-panel.component.css']
})
export class ChatPanelComponent implements OnChanges, AfterViewChecked {
  @Input() callSessionId: string = '';
  @Input() participantId: string = '';
  @Input() participantType: string = '';
  @Input() displayName: string = '';
  @Input() messages: ChatMessageResponse[] = [];
  @Input() isOpen: boolean = false;

  @Output() sendMessage = new EventEmitter<string>();
  @Output() togglePanel = new EventEmitter<void>();

  @ViewChild('messageList') private messageList!: ElementRef;
  @ViewChild('messageInput') private messageInput!: ElementRef;

  newMessage: string = '';
  private shouldScrollToBottom = false;

  ngOnChanges(changes: SimpleChanges): void {
    if (changes['messages']) {
      this.shouldScrollToBottom = true;
    }
  }

  ngAfterViewChecked(): void {
    if (this.shouldScrollToBottom && this.messageList) {
      this.scrollToBottom();
      this.shouldScrollToBottom = false;
    }
  }

  private scrollToBottom(): void {
    setTimeout(() => {
      const el = this.messageList.nativeElement;
      if (el) el.scrollTop = el.scrollHeight;
    });
  }

  onSend(): void {
    const msg = this.newMessage.trim();
    if (!msg) return;
    this.sendMessage.emit(msg);
    this.newMessage = '';
    setTimeout(() => this.messageInput?.nativeElement?.focus());
  }

  onKeyPress(event: KeyboardEvent): void {
    if (event.key === 'Enter' && !event.shiftKey) {
      event.preventDefault();
      this.onSend();
    }
  }

  isMyMessage(msg: ChatMessageResponse): boolean {
    return msg.senderId === this.participantId;
  }

  getUnreadCount(): number {
    return this.messages.filter(m => !m.isRead && !this.isMyMessage(m)).length;
  }

  trackById(index: number, msg: ChatMessageResponse): number {
    return msg.id;
  }
}
