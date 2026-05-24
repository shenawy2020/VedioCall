export interface CreateVideoCallRequest {
  patientId: string;
  doctorId: string;
  hospitalId?: string;
  sourceApp: string;
  appointmentId?: string;
  reason?: string;
}

export interface CreateVideoCallResponse {
  success: boolean;
  callSessionId?: string;
  roomId?: string;
  doctorJoinToken?: string;
  patientJoinToken?: string;
  doctorJoinUrl?: string;
  patientJoinUrl?: string;
  status: string;
  expiresAt?: string;
  message?: string;
}

export interface JoinVideoCallRequest {
  token: string;
}

export interface JoinVideoCallResponse {
  success: boolean;
  callSessionId?: string;
  roomId?: string;
  participantType?: string;
  participantId?: string;
  displayName?: string;
  videoProviderToken?: string;
  status: string;
  message?: string;
}

export interface EndVideoCallRequest {
  callSessionId: string;
  endedBy: string;
  endReason?: string;
}

export interface EndVideoCallResponse {
  success: boolean;
  status: string;
  startedAt?: string;
  endedAt?: string;
  durationInMinutes?: number;
  message?: string;
}

export interface HeartbeatRequest {
  callSessionId: string;
  participantId: string;
  participantType: string;
}

export interface VideoCallSessionDto {
  callSessionId: string;
  roomId: string;
  patientId: string;
  doctorId: string;
  hospitalId?: string;
  appointmentId?: string;
  sourceApp?: string;
  reason?: string;
  status: string;
  createdAt: string;
  startedAt?: string;
  endedAt?: string;
  expiresAt?: string;
  endedBy?: string;
  endReason?: string;
  durationInSeconds?: number;
  participants: VideoCallParticipantDto[];
}

export interface VideoCallParticipantDto {
  participantId: string;
  participantType: string;
  displayName?: string;
  joinedAt?: string;
  leftAt?: string;
  isOnline: boolean;
}

export interface ApiResponse<T> {
  success: boolean;
  message?: string;
  data?: T;
  errors?: string[];
}

export enum CallStatus {
  Created = 'Created',
  WaitingForDoctor = 'WaitingForDoctor',
  WaitingForPatient = 'WaitingForPatient',
  InProgress = 'InProgress',
  Completed = 'Completed',
  Cancelled = 'Cancelled',
  Rejected = 'Rejected',
  Expired = 'Expired',
  Failed = 'Failed',
  Disconnected = 'Disconnected'
}

export enum ParticipantType {
  Doctor = 'Doctor',
  Patient = 'Patient'
}

export interface SignalREvent {
  callSessionId: string;
  timestamp: string;
  [key: string]: any;
}

export interface StartRecordingRequest {
  callSessionId: string;
  recordedBy: string;
  recordedByType: string;
  recordingType: string;
}

export interface StopRecordingRequest {
  recordingId: number;
}

export interface RecordingResponse {
  id: number;
  callSessionId: string;
  recordingType: string;
  recordedBy: string;
  recordedByType: string;
  filePath?: string;
  fileSizeBytes: number;
  fileFormat?: string;
  durationSeconds: number;
  startedAt: string;
  stoppedAt?: string;
  status: string;
  createdAt: string;
}

export interface SendChatMessageRequest {
  callSessionId: string;
  senderId: string;
  senderType: string;
  senderName?: string;
  message: string;
  messageType: string;
  attachmentUrl?: string;
  attachmentName?: string;
}

export interface ChatMessageResponse {
  id: number;
  callSessionId: string;
  senderId: string;
  senderType: string;
  senderName?: string;
  message: string;
  messageType: string;
  attachmentUrl?: string;
  attachmentName?: string;
  isRead: boolean;
  sentAt: string;
}

export enum RecordingType {
  Audio = 'Audio',
  Video = 'Video',
  Screen = 'Screen'
}

export enum RecordingStatus {
  Recording = 'Recording',
  Completed = 'Completed',
  Failed = 'Failed',
  Uploading = 'Uploading',
  Ready = 'Ready'
}

export enum ChatMessageType {
  Text = 'Text',
  Image = 'Image',
  File = 'File',
  System = 'System'
}

