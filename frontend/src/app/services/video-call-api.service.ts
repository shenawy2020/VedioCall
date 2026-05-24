import { Injectable } from '@angular/core';
import { HttpClient, HttpParams } from '@angular/common/http';
import { Observable } from 'rxjs';
import {
  CreateVideoCallRequest,
  CreateVideoCallResponse,
  JoinVideoCallRequest,
  JoinVideoCallResponse,
  EndVideoCallRequest,
  EndVideoCallResponse,
  HeartbeatRequest,
  VideoCallSessionDto,
  ApiResponse,
  StartRecordingRequest,
  StopRecordingRequest,
  RecordingResponse,
  SendChatMessageRequest,
  ChatMessageResponse
} from '../models/video-call.models';

@Injectable({
  providedIn: 'root'
})
export class VideoCallApiService {
  private readonly baseUrl = '/api/video-calls';

  constructor(private http: HttpClient) {}

  createVideoCall(request: CreateVideoCallRequest): Observable<CreateVideoCallResponse> {
    return this.http.post<CreateVideoCallResponse>(`${this.baseUrl}/create`, request);
  }

  joinVideoCall(request: JoinVideoCallRequest): Observable<JoinVideoCallResponse> {
    return this.http.post<JoinVideoCallResponse>(`${this.baseUrl}/join`, request);
  }

  endVideoCall(request: EndVideoCallRequest): Observable<EndVideoCallResponse> {
    return this.http.post<EndVideoCallResponse>(`${this.baseUrl}/end`, request);
  }

  cancelVideoCall(request: { callSessionId: string; cancelledBy: string; reason?: string }): Observable<ApiResponse<any>> {
    return this.http.post<ApiResponse<any>>(`${this.baseUrl}/cancel`, request);
  }

  rejectVideoCall(request: { callSessionId: string; rejectedBy: string; reason?: string }): Observable<ApiResponse<any>> {
    return this.http.post<ApiResponse<any>>(`${this.baseUrl}/reject`, request);
  }

  sendHeartbeat(request: HeartbeatRequest): Observable<ApiResponse<any>> {
    return this.http.post<ApiResponse<any>>(`${this.baseUrl}/heartbeat`, request);
  }

  getCallSession(callSessionId: string): Observable<ApiResponse<VideoCallSessionDto>> {
    return this.http.get<ApiResponse<VideoCallSessionDto>>(`${this.baseUrl}/${callSessionId}`);
  }

  getSessionsByPatient(patientId: string, page = 1, pageSize = 20): Observable<ApiResponse<VideoCallSessionDto[]>> {
    const params = new HttpParams().set('page', page).set('pageSize', pageSize);
    return this.http.get<ApiResponse<VideoCallSessionDto[]>>(`${this.baseUrl}/by-patient/${patientId}`, { params });
  }

  getSessionsByDoctor(doctorId: string, page = 1, pageSize = 20): Observable<ApiResponse<VideoCallSessionDto[]>> {
    const params = new HttpParams().set('page', page).set('pageSize', pageSize);
    return this.http.get<ApiResponse<VideoCallSessionDto[]>>(`${this.baseUrl}/by-doctor/${doctorId}`, { params });
  }

  getHistory(filter: {
    patientId?: string;
    doctorId?: string;
    from?: string;
    to?: string;
    status?: string;
    page?: number;
    pageSize?: number;
  }): Observable<ApiResponse<VideoCallSessionDto[]>> {
    let params = new HttpParams();
    if (filter.patientId) params = params.set('patientId', filter.patientId);
    if (filter.doctorId) params = params.set('doctorId', filter.doctorId);
    if (filter.from) params = params.set('from', filter.from);
    if (filter.to) params = params.set('to', filter.to);
    if (filter.status) params = params.set('status', filter.status);
    if (filter.page) params = params.set('page', filter.page);
    if (filter.pageSize) params = params.set('pageSize', filter.pageSize);
    return this.http.get<ApiResponse<VideoCallSessionDto[]>>(`${this.baseUrl}/history`, { params });
  }

  startRecording(request: StartRecordingRequest): Observable<ApiResponse<RecordingResponse>> {
    return this.http.post<ApiResponse<RecordingResponse>>(`${this.baseUrl}/recording/start`, request);
  }

  stopRecording(request: StopRecordingRequest): Observable<ApiResponse<RecordingResponse>> {
    return this.http.post<ApiResponse<RecordingResponse>>(`${this.baseUrl}/recording/stop`, request);
  }

  getSessionRecordings(callSessionId: string): Observable<ApiResponse<RecordingResponse[]>> {
    return this.http.get<ApiResponse<RecordingResponse[]>>(`${this.baseUrl}/${callSessionId}/recordings`);
  }

  sendChatMessage(request: SendChatMessageRequest): Observable<ApiResponse<ChatMessageResponse>> {
    return this.http.post<ApiResponse<ChatMessageResponse>>(`${this.baseUrl}/chat/send`, request);
  }

  getChatMessages(callSessionId: string, page = 1, pageSize = 50): Observable<ApiResponse<ChatMessageResponse[]>> {
    const params = new HttpParams().set('page', page).set('pageSize', pageSize);
    return this.http.get<ApiResponse<ChatMessageResponse[]>>(`${this.baseUrl}/${callSessionId}/chat/messages`, { params });
  }
}
