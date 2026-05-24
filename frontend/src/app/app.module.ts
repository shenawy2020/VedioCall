import { NgModule } from '@angular/core';
import { BrowserModule } from '@angular/platform-browser';
import { HttpClientModule } from '@angular/common/http';
import { FormsModule } from '@angular/forms';

import { AppRoutingModule } from './app-routing.module';
import { AppComponent } from './app.component';
import { WaitingRoomComponent } from './components/waiting-room/waiting-room.component';
import { VideoCallComponent } from './components/video-call/video-call.component';
import { CallEndComponent } from './components/call-end/call-end.component';
import { ChatPanelComponent } from './components/chat-panel/chat-panel.component';

@NgModule({
  declarations: [
    AppComponent,
    WaitingRoomComponent,
    VideoCallComponent,
    CallEndComponent,
    ChatPanelComponent
  ],
  imports: [
    BrowserModule,
    AppRoutingModule,
    HttpClientModule,
    FormsModule
  ],
  providers: [],
  bootstrap: [AppComponent]
})
export class AppModule { }
