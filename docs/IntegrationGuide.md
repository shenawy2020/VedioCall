# MCC Video Call Module - Integration Guide

## 1. Architecture Overview

```
┌─────────────────────────────────────────────────────────────┐
│                    External Applications                      │
│  ┌──────────┐ ┌──────────┐ ┌──────────┐ ┌──────────────┐   │
│  │ Patient  │ │ Doctor   │ │ HIS      │ │ Appointment  │   │
│  │ Portal   │ │ Portal   │ │ Dashboard│ │ System       │   │
│  └────┬─────┘ └────┬─────┘ └────┬─────┘ └──────┬───────┘   │
│       │             │            │              │           │
│       └─────────────┴────────────┴──────────────┘           │
│                          │                                   │
│                    HTTPS + JWT Bearer Token                  │
│                          │                                   │
├──────────────────────────┴──────────────────────────────────┤
│                    Video Call API Layer                       │
│  ┌──────────────────────────────────────────────────────┐   │
│  │  POST /api/video-calls/create   (Create session)     │   │
│  │  POST /api/video-calls/join     (Join session)       │   │
│  │  POST /api/video-calls/end      (End session)        │   │
│  │  POST /api/video-calls/cancel   (Cancel session)     │   │
│  │  POST /api/video-calls/reject   (Reject session)     │   │
│  │  POST /api/video-calls/heartbeat (Heartbeat)         │   │
│  │  GET  /api/video-calls/{id}     (Get session)        │   │
│  │  GET  /api/video-calls/by-patient/{id}               │   │
│  │  GET  /api/video-calls/by-doctor/{id}                │   │
│  │  GET  /api/video-calls/history  (Search history)     │   │
│  └──────────────────────────────────────────────────────┘   │
│                          │                                   │
├──────────────────────────┴──────────────────────────────────┤
│                    Business Logic Layer                       │
│  ┌────────────┐ ┌───────────────┐ ┌─────────────────────┐   │
│  │ VideoCall  │ │ Token         │ │ External Validation │   │
│  │ Service    │ │ Service       │ │ (Doctor-Patient)    │   │
│  └─────┬──────┘ └───────┬───────┘ └──────────┬──────────┘   │
│        │                │                    │               │
├────────┴────────────────┴────────────────────┴──────────────┤
│                    Data Access Layer                          │
│  ┌──────────────────────────────────────────────────────┐   │
│  │              VideoCallRepository                      │   │
│  │              (Entity Framework Core)                  │   │
│  └──────────────────────────────────────────────────────┘   │
│                          │                                   │
├──────────────────────────┴──────────────────────────────────┤
│                    Database (SQL Server)                      │
│  ┌──────────────┐ ┌──────────────────┐ ┌────────────────┐   │
│  │VideoCall     │ │VideoCall         │ │VideoCall       │   │
│  │Sessions      │ │Participants      │ │Events          │   │
│  └──────────────┘ └──────────────────┘ └────────────────┘   │
│                                                              │
├──────────────────────────────────────────────────────────────┤
│                    Video Provider Layer                       │
│  ┌──────────┐ ┌──────────┐ ┌──────────┐ ┌──────────────┐   │
│  │ WebRTC   │ │ Twilio   │ │ Agora    │ │ Azure ACS    │   │
│  │ (Default)│ │ Provider │ │ Provider │ │ Provider     │   │
│  └──────────┘ └──────────┘ └──────────┘ └──────────────┘   │
│                                                              │
├──────────────────────────────────────────────────────────────┤
│                    Real-Time Communication                    │
│  ┌──────────────────────────────────────────────────────┐   │
│  │  SignalR Hub (/hubs/videocall)                        │   │
│  │  Events: CallStarted, ParticipantJoined,             │   │
│  │  ParticipantLeft, CallEnded, CallRejected,           │   │
│  │  CallExpired, ConnectionLost, PeerHeartbeat           │   │
│  └──────────────────────────────────────────────────────┘   │
└──────────────────────────────────────────────────────────────┘
```

## 2. Database Design (ERD)

```
┌─────────────────────────────┐
│      VideoCallSessions      │
├─────────────────────────────┤
│ PK  Id            BIGINT    │
│ UN  CallSessionId NVARCHAR  │──┐
│     RoomId        NVARCHAR  │  │
│ IDX PatientId     NVARCHAR  │  │
│ IDX DoctorId      NVARCHAR  │  │
│     HospitalId    NVARCHAR  │  │
│     AppointmentId NVARCHAR  │  │
│     SourceApp     NVARCHAR  │  │
│     Reason        NVARCHAR  │  │
│ IDX Status        NVARCHAR  │  │
│ IDX CreatedAt     DATETIME2 │  │
│     StartedAt     DATETIME2 │  │
│     EndedAt       DATETIME2 │  │
│ IDX ExpiresAt     DATETIME2 │  │
│     EndedBy       NVARCHAR  │  │
│     EndReason     NVARCHAR  │  │
│     DurationInSec INT       │  │
└────────────┬────────────────┘  │
             │ 1:N (CallSessionId)
             ▼                    │
┌─────────────────────────────┐  │
│    VideoCallParticipants    │  │
├─────────────────────────────┤  │
│ PK  Id            BIGINT    │  │
│ FK  CallSessionId NVARCHAR  │◄─┘
│ IDX ParticipantId NVARCHAR  │
│     ParticipantTy NVARCHAR  │
│     DisplayName   NVARCHAR  │
│ UN  JoinToken     NVARCHAR  │
│     JoinedAt      DATETIME2 │
│     LeftAt        DATETIME2 │
│     LastHeartbeat DATETIME2 │
│     IsOnline      BIT       │
└─────────────────────────────┘

             ┌─────────────────────────────┐
             │    VideoCallEvents          │
             ├─────────────────────────────┤
             │ PK  Id            BIGINT    │
             │ FK  CallSessionId NVARCHAR  │
             │ IDX EventType     NVARCHAR  │
             │     EventData     NVARCHAR  │
             │ IDX CreatedAt     DATETIME2 │
             └─────────────────────────────┘
```

## 3. API Reference

### 3.1 Create Video Call

```http
POST /api/video-calls/create
Authorization: Bearer {external_app_jwt}
Content-Type: application/json

{
  "patientId": "P12345",
  "doctorId": "D98765",
  "hospitalId": "H001",
  "sourceApp": "PatientPortal",
  "appointmentId": "APT456",
  "reason": "Follow-up consultation"
}
```

**Success Response (200):**
```json
{
  "success": true,
  "callSessionId": "VC-20260523-00001",
  "roomId": "room_9f8a7b6c",
  "doctorJoinToken": "encrypted_token_doctor",
  "patientJoinToken": "encrypted_token_patient",
  "doctorJoinUrl": "https://video.domain.com/join?token=encrypted_token_doctor",
  "patientJoinUrl": "https://video.domain.com/join?token=encrypted_token_patient",
  "status": "Created",
  "expiresAt": "2026-05-23T15:30:00Z"
}
```

**Error Response (400):**
```json
{
  "success": false,
  "message": "Doctor is not authorized to see this patient.",
  "errors": ["No valid doctor-patient relationship found."]
}
```

### 3.2 Join Video Call

```http
POST /api/video-calls/join
Content-Type: application/json

{
  "token": "encrypted_join_token_from_create_response"
}
```

**Success Response (200):**
```json
{
  "success": true,
  "callSessionId": "VC-20260523-00001",
  "roomId": "room_9f8a7b6c",
  "participantType": "Doctor",
  "participantId": "D98765",
  "displayName": "Dr. Ahmed",
  "videoProviderToken": "mock_rtc_token",
  "status": "InProgress"
}
```

### 3.3 End Video Call

```http
POST /api/video-calls/end
Authorization: Bearer {token}
Content-Type: application/json

{
  "callSessionId": "VC-20260523-00001",
  "endedBy": "Doctor",
  "endReason": "Consultation completed"
}
```

### 3.4 Cancel Video Call

```http
POST /api/video-calls/cancel
Authorization: Bearer {token}
Content-Type: application/json

{
  "callSessionId": "VC-20260523-00001",
  "cancelledBy": "Doctor",
  "reason": "Schedule conflict"
}
```

### 3.5 Reject Video Call

```http
POST /api/video-calls/reject
Authorization: Bearer {token}
Content-Type: application/json

{
  "callSessionId": "VC-20260523-00001",
  "rejectedBy": "Patient",
  "reason": "Not available"
}
```

### 3.6 Heartbeat

```http
POST /api/video-calls/heartbeat
Content-Type: application/json

{
  "callSessionId": "VC-20260523-00001",
  "participantId": "D98765",
  "participantType": "Doctor"
}
```

### 3.7 Get Session Details

```http
GET /api/video-calls/{callSessionId}
Authorization: Bearer {token}
```

### 3.8 Get Sessions by Patient

```http
GET /api/video-calls/by-patient/{patientId}?page=1&pageSize=20
Authorization: Bearer {token}
```

### 3.9 Get Sessions by Doctor

```http
GET /api/video-calls/by-doctor/{doctorId}?page=1&pageSize=20
Authorization: Bearer {token}
```

### 3.10 Get History

```http
GET /api/video-calls/history?patientId=P12345&doctorId=D98765&from=2026-05-01&to=2026-05-31&status=Completed&page=1&pageSize=20
Authorization: Bearer {token}
```

## 4. Call Status Flow

```
                [Created]
                    │
        ┌───────────┼───────────┐
        ▼           ▼           ▼
[WaitingDoctor] [WaitingPatient] [Cancelled/Rejected/Expired]
        │           │
        └─────┬─────┘
              ▼
        [InProgress]
              │
        ┌─────┴─────┐
        ▼           ▼
   [Completed] [Disconnected]
```

## 5. External Application Integration

### 5.1 Prerequisites

1. Obtain an API access token (JWT Bearer) from the Video Call module administrator.
2. Know the endpoint URL: `https://video-api.domain.com`
3. Patient ID, Doctor ID, and Hospital ID must match your HIS system identifiers.

### 5.2 Integration Flow

```
Step 1: Create Video Call
External App -> POST /api/video-calls/create
Response: doctorJoinUrl, patientJoinUrl

Step 2: Open Join URL
doctor/patient -> GET https://video.domain.com/join?token={joinToken}
Angular App loads and calls POST /api/video-calls/join

Step 3: SignalR Connection
Frontend connects to SignalR Hub at /hubs/videocall
Receives real-time events: ParticipantJoined, CallStarted, etc.

Step 4: WebRTC Connection
Frontend establishes WebRTC peer connection
Exchanges SDP offers/answers via SignalR's SendSignal

Step 5: End Call
Call ends -> POST /api/video-calls/end
Session status updates, duration recorded

Step 6: Retrieve History (Optional)
External App -> GET /api/video-calls/history
```

### 5.3 Example: Calling from Patient Portal

```javascript
// In any external application (Patient Portal, Doctor Portal, etc.)
async function startVideoCall(patientId, doctorId, hospitalId) {
  const response = await fetch('https://video-api.domain.com/api/video-calls/create', {
    method: 'POST',
    headers: {
      'Authorization': 'Bearer ' + EXTERNAL_APP_TOKEN,
      'Content-Type': 'application/json'
    },
    body: JSON.stringify({
      patientId: patientId,
      doctorId: doctorId,
      hospitalId: hospitalId,
      sourceApp: 'PatientPortal',
      appointmentId: currentAppointmentId,
      reason: 'Online consultation'
    })
  });

  const result = await response.json();
  
  if (result.success) {
    // Open video call in new window or iframe
    const joinUrl = result.patientJoinUrl;
    window.open(joinUrl, 'VideoCall', 'width=1024,height=768');
  } else {
    alert('Cannot start video call: ' + result.message);
  }
}
```

### 5.4 Example: Calling from HIS Dashboard

```csharp
// C# Example - Integration from any .NET application
using var httpClient = new HttpClient();
httpClient.DefaultRequestHeaders.Authorization = 
    new AuthenticationHeaderValue("Bearer", externalAppToken);

var request = new
{
    patientId = "160401",
    doctorId = "2140",
    hospitalId = "1882",
    sourceApp = "HISDashboard",
    appointmentId = "APT-1002",
    reason = "Online consultation from dashboard"
};

var content = new StringContent(
    JsonSerializer.Serialize(request), 
    Encoding.UTF8, 
    "application/json");

var response = await httpClient.PostAsync(
    "https://video-api.domain.com/api/video-calls/create", content);

var result = await response.Content.ReadAsStringAsync();
```

## 6. SignalR Events Reference

| Event Name | Payload | Description |
|------------|---------|-------------|
| `VideoCallCreated` | `{ callSessionId, patientId, doctorId }` | New session created |
| `ParticipantJoined` | `{ callSessionId, participantId, participantType }` | Doctor or patient joined |
| `ParticipantLeft` | `{ callSessionId, participantId, participantType }` | Doctor or patient left |
| `CallStarted` | `{ callSessionId }` | Both parties online |
| `CallEnded` | `{ callSessionId, reason }` | Call ended |
| `CallRejected` | `{ callSessionId, rejectedBy }` | Call rejected |
| `CallExpired` | `{ callSessionId }` | Session expired |
| `ConnectionLost` | `{ callSessionId, participantId }` | Connection lost detected |
| `PeerHeartbeat` | `{ callSessionId, participantId }` | Heartbeat from peer |
| `UserJoinedGroup` | `{ callSessionId, participantId }` | User joined SignalR group |
| `UserLeftGroup` | `{ callSessionId, participantId }` | User left SignalR group |

## 7. Video Provider Configuration

### 7.1 Using Mock Provider (Development)

```json
{
  "VideoCall": {
    "Provider": "mock"
  }
}
```

### 7.2 Using Twilio

```json
{
  "VideoCall": {
    "Provider": "twilio"
  },
  "VideoProviders": {
    "Twilio": {
      "AccountSid": "ACxxxxxx",
      "ApiKey": "SKxxxxxx",
      "ApiSecret": "xxxxxx"
    }
  }
}
```

### 7.3 Using Agora

```json
{
  "VideoCall": {
    "Provider": "agora"
  },
  "VideoProviders": {
    "Agora": {
      "AppId": "your_agora_app_id",
      "AppCertificate": "your_agora_certificate"
    }
  }
}
```

## 8. Security Design

### 8.1 Token Architecture

```
Create Call -> Generate AES-256 encrypted join tokens
              ├── Doctor Token: Encrypted { CallSessionId, DoctorId, "Doctor", ExpiresAt, Nonce }
              └── Patient Token: Encrypted { CallSessionId, PatientId, "Patient", ExpiresAt, Nonce }

Join Call -> Decrypt token -> Verify expiry -> Verify participant match -> Allow join
```

### 8.2 Security Rules

1. **HTTPS mandatory** - All API calls must use HTTPS.
2. **JWT Authentication** - External apps authenticate with JWT Bearer tokens.
3. **One Active Session** - Only one active call per doctor-patient pair.
4. **Token Expiry** - Join tokens expire after 30 minutes.
5. **No ID Leakage** - PatientId/DoctorId never appear in URLs directly.
6. **Encrypted Tokens** - Join tokens are AES-256 encrypted.
7. **Audit Trail** - Every action recorded in VideoCallEvents table.
8. **Rate Limiting** - 100 requests per minute per client.
9. **CORS** - Only allowed origins can access the API.
10. **Doctor-Patient Validation** - Only authorized relationships can establish calls.

## 9. Business Rules Summary

| Rule | Description |
|------|-------------|
| BR-01 | Doctor must exist in the system |
| BR-02 | Patient must exist in the system |
| BR-03 | Doctor must have permission to see the patient |
| BR-04 | No duplicate active sessions for same doctor+patient |
| BR-05 | Call can be linked to an Appointment |
| BR-06 | Call can be linked to a Patient Visit |
| BR-07 | Each call has an expiry time (30 min default) |
| BR-08 | Expired sessions auto-transition to "Expired" status |
| BR-09 | Status becomes "InProgress" when both join |
| BR-10 | Status becomes "Completed" or "Disconnected" when last leaves |
| BR-11 | Call duration must be recorded |
| BR-12 | Source application name must be recorded |

## 10. Deployment Notes

### 10.1 Docker (Optional)

```dockerfile
FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS base
WORKDIR /app
EXPOSE 80
EXPOSE 443

FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src
COPY src/MCCVideoCall.API/MCCVideoCall.API.csproj .
RUN dotnet restore
COPY . .
RUN dotnet build -c Release -o /app/build

FROM build AS publish
RUN dotnet publish -c Release -o /app/publish

FROM base AS final
WORKDIR /app
COPY --from=publish /app/publish .
ENTRYPOINT ["dotnet", "MCCVideoCall.API.dll"]
```

### 10.2 Production Settings

```json
{
  "Jwt": {
    "Key": "Production-JWT-Key-Must-Be-At-Least-32-Bytes-Long!!",
    "Issuer": "MCCVideoCall",
    "Audience": "MCCVideoCall"
  },
  "VideoCall": {
    "Provider": "twilio",
    "TokenEncryptionKey": "Prod-EncryptionKey-32BytesLong-Change!",
    "TokenExpiryMinutes": 15,
    "SessionExpiryMinutes": 15,
    "BaseUrl": "https://video.yourdomain.com"
  },
  "Cors": {
    "AllowedOrigins": "https://patientportal.domain.com,https://doctorportal.domain.com"
  }
}
```

### 10.3 Environment Variables

| Variable | Description | Default |
|----------|-------------|---------|
| `ConnectionStrings__DefaultConnection` | SQL Server connection string | InMemory |
| `Jwt__Key` | JWT signing key | Dev key |
| `VideoCall__Provider` | Video provider (mock/twilio/agora) | mock |
| `VideoCall__TokenEncryptionKey` | AES encryption key for join tokens | Dev key |
| `VIDEO_CALL_BASE_URL` | Base URL for join URLs | https://video.domain.com |

## 11. Full Example Flow

### Scenario: Doctor starts a call with a patient from the HIS Dashboard

```
1. Doctor clicks "Video Call" button next to patient record in HIS Dashboard
   
2. HIS Dashboard sends:
   POST https://video-api.domain.com/api/video-calls/create
   {
     "patientId": "160401",    // From current patient record
     "doctorId": "2140",       // Logged-in doctor ID
     "hospitalId": "1882",     // Current hospital context
     "sourceApp": "HISDashboard",
     "appointmentId": "APT-1002",
     "reason": "Follow-up on lab results"
   }

3. VideoCall API:
   a. Validates doctor "2140" has permission for patient "160401" ✓
   b. Checks no active session exists between them ✓
   c. Creates session "VC-20260523-00001"
   d. Generates encrypted tokens for both parties
   e. Creates room in video provider
   f. Returns join URLs

4. HIS Dashboard opens the patient join URL:
   window.open("https://video.domain.com/join?token=patient_encrypted_token")

5. Patient receives notification on Patient Portal / Mobile App

6. Angular app loads, calls POST /api/video-calls/join with token

7. SignalR events fire:
   - "VideoCallCreated" → doctor receives notification
   - Doctor clicks join link → "ParticipantJoined"

8. Both parties in call → "CallStarted"
   WebRTC establishes P2P connection
   Status: InProgress

9. Doctor clicks "End Call":
   POST /api/video-calls/end
   {
     "callSessionId": "VC-20260523-00001",
     "endedBy": "Doctor",
     "endReason": "Consultation completed"
   }

10. Response:
    {
      "success": true,
      "status": "Completed",
      "startedAt": "2026-05-23T15:00:00Z",
      "endedAt": "2026-05-23T15:18:00Z",
      "durationInMinutes": 18
    }

11. Call data saved to database:
    - VideoCallSessions: Status=Completed, DurationInSeconds=1080
    - VideoCallEvents: CallCreated, DoctorJoined, PatientJoined, 
                       CallStarted, DoctorLeft, PatientLeft, CallEnded
    - VideoCallParticipants: Join/Leave timestamps recorded
```

## 12. Project Structure

```
MCCVedioCall/
├── MCCVideoCall.sln
├── database/
│   └── VideoCallSchema.sql
├── docs/
│   └── IntegrationGuide.md
├── src/
│   └── MCCVideoCall.API/
│       ├── MCCVideoCall.API.csproj
│       ├── Program.cs
│       ├── appsettings.json
│       ├── Controllers/
│       │   └── VideoCallsController.cs
│       ├── Services/
│       │   ├── VideoCallService.cs
│       │   ├── VideoCallTokenService.cs
│       │   ├── VideoCallNotificationService.cs
│       │   └── ExternalSystemValidator.cs
│       ├── Providers/
│       │   ├── IVideoCallProvider.cs
│       │   ├── MockVideoCallProvider.cs
│       │   └── ExternalVideoProviders.cs
│       ├── Repositories/
│       │   └── VideoCallRepository.cs
│       ├── Models/
│       │   ├── VideoCallSession.cs
│       │   └── VideoCallParticipant.cs
│       ├── DTOs/
│       │   └── VideoCallDtos.cs
│       ├── Hubs/
│       │   └── VideoCallHub.cs
│       ├── Middleware/
│       │   └── ExceptionHandlingMiddleware.cs
│       ├── BackgroundServices/
│       │   └── SessionExpiryBackgroundService.cs
│       └── Data/
│           └── VideoCallDbContext.cs
└── frontend/
    ├── package.json
    ├── angular.json
    ├── tsconfig.json
    ├── tsconfig.app.json
    ├── proxy.conf.json
    └── src/
        ├── index.html
        ├── main.ts
        ├── styles.css
        └── app/
            ├── app.component.ts
            ├── app.component.html
            ├── app.component.css
            ├── app.module.ts
            ├── app-routing.module.ts
            ├── models/
            │   └── video-call.models.ts
            ├── services/
            │   ├── video-call-api.service.ts
            │   └── video-call-signalr.service.ts
            ├── components/
            │   ├── waiting-room/
            │   │   ├── waiting-room.component.ts
            │   │   ├── waiting-room.component.html
            │   │   └── waiting-room.component.css
            │   ├── video-call/
            │   │   ├── video-call.component.ts
            │   │   ├── video-call.component.html
            │   │   └── video-call.component.css
            │   └── call-end/
            │       ├── call-end.component.ts
            │       ├── call-end.component.html
            │       └── call-end.component.css
            └── guards/
```
